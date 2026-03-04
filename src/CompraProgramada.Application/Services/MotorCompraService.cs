using CompraProgramada.Application.DTOs;
using CompraProgramada.Domain.Entities;
using CompraProgramada.Domain.Enums;
using CompraProgramada.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace CompraProgramada.Application.Services;

/// <summary>
/// Motor de Compra Programada — coração do sistema.
/// Executa nos dias úteis iguais ou subsequentes aos dias 5, 15 e 25 de cada mês.
/// RN-020 a RN-040, RN-053 a RN-056.
/// </summary>
public class MotorCompraService
{
    private readonly IClienteRepository _clienteRepo;
    private readonly ICestaRepository _cestaRepo;
    private readonly IContaGraficaRepository _contaGraficaRepo;
    private readonly ICustodiaRepository _custodiaRepo;
    private readonly IOrdemCompraRepository _ordemRepo;
    private readonly IDistribuicaoRepository _distribuicaoRepo;
    private readonly IHistoricoAporteRepository _historicoRepo;
    private readonly ICotahistParser _cotahistParser;
    private readonly IKafkaProducer _kafkaProducer;
    private readonly ILogger<MotorCompraService> _logger;
    private readonly string _pastaCotacoes;

    public MotorCompraService(
        IClienteRepository clienteRepo,
        ICestaRepository cestaRepo,
        IContaGraficaRepository contaGraficaRepo,
        ICustodiaRepository custodiaRepo,
        IOrdemCompraRepository ordemRepo,
        IDistribuicaoRepository distribuicaoRepo,
        IHistoricoAporteRepository historicoRepo,
        ICotahistParser cotahistParser,
        IKafkaProducer kafkaProducer,
        ILogger<MotorCompraService> logger,
        string pastaCotacoes = "cotacoes")
    {
        _clienteRepo = clienteRepo;
        _cestaRepo = cestaRepo;
        _contaGraficaRepo = contaGraficaRepo;
        _custodiaRepo = custodiaRepo;
        _ordemRepo = ordemRepo;
        _distribuicaoRepo = distribuicaoRepo;
        _historicoRepo = historicoRepo;
        _cotahistParser = cotahistParser;
        _kafkaProducer = kafkaProducer;
        _logger = logger;
        _pastaCotacoes = pastaCotacoes;
    }

    /// <summary>
    /// Executa o fluxo completo de compra programada para uma data de referência.
    /// </summary>
    public async Task<ExecutarCompraResponse> ExecutarCompraAsync(DateTime dataReferencia)
    {
        _logger.LogInformation("Iniciando motor de compra para data {Data}", dataReferencia);

        // Validar se a data é uma data de compra válida (RN-020 a RN-022)
        var dataExecucao = ObterProximaDataCompra(dataReferencia);
        _logger.LogInformation("Data de execução calculada: {Data}", dataExecucao);

        // Verificar se já foi executada (RN: idempotência)
        var ordemExistente = await _ordemRepo.GetByDataExecucaoAsync(dataExecucao);
        if (ordemExistente != null)
            throw new InvalidOperationException("COMPRA_JA_EXECUTADA|Compra já foi executada para esta data.");

        // Determinar qual parcela (1/3, 2/3, 3/3)
        var parcela = DeterminarParcela(dataReferencia);

        // === ETAPA 1: Agrupamento de pedidos (RN-024 a RN-026) ===
        var clientesAtivos = await _clienteRepo.GetAtivosAsync();
        if (!clientesAtivos.Any())
        {
            _logger.LogWarning("Nenhum cliente ativo encontrado.");
            throw new InvalidOperationException("Nenhum cliente ativo encontrado.");
        }

        // Calcular 1/3 do valor mensal de cada cliente
        var aportesPorCliente = clientesAtivos.ToDictionary(
            c => c,
            c => c.CalcularValorParcela());

        var totalConsolidado = aportesPorCliente.Values.Sum();
        _logger.LogInformation("Total consolidado: R$ {Total}. Clientes: {Count}",
            totalConsolidado, clientesAtivos.Count);

        // === ETAPA 2: Buscar cesta Top Five vigente ===
        var cesta = await _cestaRepo.GetAtivaAsync();
        if (cesta == null)
            throw new InvalidOperationException("CESTA_NAO_ENCONTRADA|Nenhuma cesta ativa encontrada.");

        // === ETAPA 3: Obter cotações de fechamento do COTAHIST (RN-027) ===
        var tickers = cesta.Itens.Select(i => i.Ticker).ToList();
        var cotacoes = _cotahistParser.ObterCotacoesFechamento(_pastaCotacoes, tickers);

        if (cotacoes.Count < tickers.Count)
        {
            var faltando = tickers.Where(t => !cotacoes.ContainsKey(t)).ToList();
            throw new InvalidOperationException(
                $"COTACAO_NAO_ENCONTRADA|Cotação não encontrada para: {string.Join(", ", faltando)}");
        }

        // === ETAPA 4: Calcular quantidade a comprar por ativo (RN-028) ===
        var contaMaster = await _contaGraficaRepo.GetMasterAsync();
        if (contaMaster == null)
            throw new InvalidOperationException("Conta master não encontrada.");

        var saldoMaster = contaMaster.Custodia.ToDictionary(
            c => c.Ticker, c => c.Quantidade,
            StringComparer.OrdinalIgnoreCase);

        var itensOrdem = new List<ItemOrdemCompra>();

        foreach (var item in cesta.Itens)
        {
            var valorAtivo = totalConsolidado * (item.Percentual / 100m);
            var cotacao = cotacoes[item.Ticker];

            // RN-028: TRUNCAR(valor / cotação)
            var qtdNecessaria = (int)Math.Truncate(valorAtivo / cotacao);

            // RN-029/030: Descontar saldo da custódia master
            var saldoExistente = saldoMaster.GetValueOrDefault(item.Ticker, 0);
            var qtdComprar = Math.Max(0, qtdNecessaria - saldoExistente);

            // RN-031 a RN-033: Separar lote padrão vs fracionário
            var (lotes, fracionario) = ItemOrdemCompra.SepararLoteFracionario(qtdComprar);

            itensOrdem.Add(new ItemOrdemCompra
            {
                Ticker = item.Ticker,
                QtdLotePadrao = lotes,
                QtdFracionario = fracionario,
                PrecoUnitario = cotacao,
                ValorTotal = qtdComprar * cotacao
            });

            _logger.LogInformation(
                "{Ticker}: necessário={Necessario}, saldoMaster={Saldo}, comprar={Comprar} " +
                "(lotes={Lotes}, frac={Frac}), preço=R${Preco}",
                item.Ticker, qtdNecessaria, saldoExistente, qtdComprar,
                lotes, fracionario, cotacao);
        }

        // === ETAPA 5: Registrar ordem de compra ===
        var ordem = new OrdemCompra
        {
            DataExecucao = dataExecucao,
            TotalConsolidado = totalConsolidado,
            Status = StatusOrdem.EXECUTADA,
            TotalClientes = clientesAtivos.Count,
            Itens = itensOrdem
        };
        await _ordemRepo.AddAsync(ordem);

        // === ETAPA 6: Atualizar custódia master (adicionar compras) ===
        foreach (var itemOrdem in itensOrdem)
        {
            var qtdComprada = (itemOrdem.QtdLotePadrao * 100) + itemOrdem.QtdFracionario;
            if (qtdComprada > 0)
            {
                var custodiaItem = await _custodiaRepo.GetByContaETickerAsync(
                    contaMaster.Id, itemOrdem.Ticker);

                if (custodiaItem == null)
                {
                    custodiaItem = new CustodiaItem
                    {
                        ContaGraficaId = contaMaster.Id,
                        Ticker = itemOrdem.Ticker,
                        Quantidade = 0,
                        PrecoMedio = 0
                    };
                    await _custodiaRepo.AddAsync(custodiaItem);
                }

                custodiaItem.AdicionarQuantidade(qtdComprada, itemOrdem.PrecoUnitario);
                await _custodiaRepo.UpdateAsync(custodiaItem);
            }
        }

        // === ETAPA 7: Distribuição para custódias filhotes (RN-034 a RN-038) ===
        var distribuicoes = new List<DistribuicaoDto>();
        var residuos = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        var eventosIR = 0;

        // Calcular quantidade total disponível por ativo
        var qtdDisponivel = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var itemOrdem in itensOrdem)
        {
            var qtdComprada = (itemOrdem.QtdLotePadrao * 100) + itemOrdem.QtdFracionario;
            var saldoAnterior = saldoMaster.GetValueOrDefault(itemOrdem.Ticker, 0);
            qtdDisponivel[itemOrdem.Ticker] = qtdComprada + saldoAnterior; // RN-037
        }

        foreach (var (cliente, aporte) in aportesPorCliente)
        {
            var proporcao = aporte / totalConsolidado; // RN-035
            var contaFilhote = cliente.ContaGrafica;
            if (contaFilhote == null) continue;

            var distribuicao = new Distribuicao
            {
                OrdemCompraId = ordem.Id,
                ClienteId = cliente.Id,
                DataDistribuicao = dataExecucao,
                Itens = new List<ItemDistribuicao>()
            };

            var ativosDistribuidos = new List<AtivoDistribuicaoDto>();

            foreach (var itemOrdem in itensOrdem)
            {
                var totalDisponivel = qtdDisponivel[itemOrdem.Ticker];

                // RN-036: TRUNCAR(proporção × quantidade total disponível)
                var qtdCliente = (int)Math.Truncate(proporcao * totalDisponivel);

                if (qtdCliente <= 0) continue;

                var valorOperacao = qtdCliente * itemOrdem.PrecoUnitario;
                var irDedoDuro = ItemDistribuicao.CalcularIRDedoDuro(valorOperacao); // RN-053

                distribuicao.Itens.Add(new ItemDistribuicao
                {
                    Ticker = itemOrdem.Ticker,
                    Quantidade = qtdCliente,
                    PrecoUnitario = itemOrdem.PrecoUnitario,
                    ValorOperacao = valorOperacao,
                    ValorIRDedoDuro = irDedoDuro
                });

                // RN-038: Atualizar preço médio da custódia filhote
                var custodiaFilhote = await _custodiaRepo.GetByContaETickerAsync(
                    contaFilhote.Id, itemOrdem.Ticker);

                if (custodiaFilhote == null)
                {
                    custodiaFilhote = new CustodiaItem
                    {
                        ContaGraficaId = contaFilhote.Id,
                        Ticker = itemOrdem.Ticker,
                        Quantidade = 0,
                        PrecoMedio = 0
                    };
                    await _custodiaRepo.AddAsync(custodiaFilhote);
                }

                custodiaFilhote.AdicionarQuantidade(qtdCliente, itemOrdem.PrecoUnitario);
                await _custodiaRepo.UpdateAsync(custodiaFilhote);

                ativosDistribuidos.Add(new AtivoDistribuicaoDto(itemOrdem.Ticker, qtdCliente));

                // RN-055/056: Publicar IR dedo-duro no Kafka
                await _kafkaProducer.PublicarIRDedoDuroAsync(new
                {
                    tipo = "IR_DEDO_DURO",
                    clienteId = cliente.Id,
                    cpf = cliente.Cpf,
                    ticker = itemOrdem.Ticker,
                    tipoOperacao = "COMPRA",
                    quantidade = qtdCliente,
                    precoUnitario = itemOrdem.PrecoUnitario,
                    valorOperacao = valorOperacao,
                    aliquota = 0.00005m,
                    valorIR = irDedoDuro,
                    dataOperacao = dataExecucao
                });
                eventosIR++;
            }

            await _distribuicaoRepo.AddAsync(distribuicao);

            // Registrar histórico de aporte
            await _historicoRepo.AddAsync(new HistoricoAporte
            {
                ClienteId = cliente.Id,
                Data = dataExecucao,
                Valor = aporte,
                Parcela = parcela
            });

            distribuicoes.Add(new DistribuicaoDto(
                cliente.Id, cliente.Nome, aporte, ativosDistribuidos));
        }

        // === ETAPA 8: Calcular resíduos e atualizar custódia master (RN-039/040) ===
        var residuosList = new List<ResiduoDto>();
        foreach (var itemOrdem in itensOrdem)
        {
            var totalDistribuido = distribuicoes
                .SelectMany(d => d.Ativos)
                .Where(a => a.Ticker == itemOrdem.Ticker)
                .Sum(a => a.Quantidade);

            var totalDisponivel = qtdDisponivel[itemOrdem.Ticker];
            var residuo = totalDisponivel - totalDistribuido;

            // Atualizar custódia master com o resíduo
            var custodiaItem = await _custodiaRepo.GetByContaETickerAsync(
                contaMaster.Id, itemOrdem.Ticker);

            if (custodiaItem != null)
            {
                custodiaItem.Quantidade = residuo;
                if (residuo == 0) custodiaItem.PrecoMedio = 0;
                await _custodiaRepo.UpdateAsync(custodiaItem);
            }

            if (residuo > 0)
            {
                residuosList.Add(new ResiduoDto(itemOrdem.Ticker, residuo));
            }
        }

        // Atualizar status da ordem
        ordem.Status = StatusOrdem.DISTRIBUIDA;
        await _ordemRepo.UpdateAsync(ordem);

        _logger.LogInformation(
            "Compra programada concluída. Clientes: {Clientes}, Total: R$ {Total}, Eventos IR: {IR}",
            clientesAtivos.Count, totalConsolidado, eventosIR);

        return new ExecutarCompraResponse(
            dataExecucao, clientesAtivos.Count, totalConsolidado,
            itensOrdem.Select(i => new OrdemCompraDto(
                i.Ticker, (i.QtdLotePadrao * 100) + i.QtdFracionario,
                BuildDetalhesOrdem(i), i.PrecoUnitario, i.ValorTotal)).ToList(),
            distribuicoes, residuosList, eventosIR,
            $"Compra programada executada com sucesso para {clientesAtivos.Count} clientes.");
    }

    /// <summary>
    /// Determina a próxima data de compra válida (RN-020 a RN-022).
    /// Se dia 5/15/25 cair em sábado/domingo, move para segunda-feira.
    /// </summary>
    public static DateTime ObterProximaDataCompra(DateTime dataReferencia)
    {
        var diasCompra = new[] { 5, 15, 25 };
        var dia = dataReferencia.Day;

        // Encontrar o dia de compra mais próximo (igual ou posterior)
        int diaCompra;
        if (dia <= 5) diaCompra = 5;
        else if (dia <= 15) diaCompra = 15;
        else if (dia <= 25) diaCompra = 25;
        else
        {
            // Após dia 25, próxima compra é dia 5 do mês seguinte
            var proximoMes = dataReferencia.AddMonths(1);
            return ObterProximaDataCompra(new DateTime(proximoMes.Year, proximoMes.Month, 5));
        }

        var dataCompra = new DateTime(dataReferencia.Year, dataReferencia.Month, diaCompra);

        // Se cair em sábado/domingo, mover para segunda-feira (RN-021)
        if (dataCompra.DayOfWeek == DayOfWeek.Saturday)
            dataCompra = dataCompra.AddDays(2);
        else if (dataCompra.DayOfWeek == DayOfWeek.Sunday)
            dataCompra = dataCompra.AddDays(1);

        return dataCompra;
    }

    private static string DeterminarParcela(DateTime data)
    {
        var dia = data.Day;
        if (dia <= 5 || (dia <= 7 && new DateTime(data.Year, data.Month, 5).DayOfWeek >= DayOfWeek.Saturday))
            return "1/3";
        if (dia <= 15 || (dia <= 17 && new DateTime(data.Year, data.Month, 15).DayOfWeek >= DayOfWeek.Saturday))
            return "2/3";
        return "3/3";
    }

    private static List<DetalheOrdemDto> BuildDetalhesOrdem(ItemOrdemCompra item)
    {
        var detalhes = new List<DetalheOrdemDto>();

        if (item.QtdLotePadrao > 0)
            detalhes.Add(new DetalheOrdemDto("LOTE_PADRAO", item.Ticker, item.QtdLotePadrao * 100));

        if (item.QtdFracionario > 0)
            detalhes.Add(new DetalheOrdemDto("FRACIONARIO", item.TickerFracionario, item.QtdFracionario));

        return detalhes;
    }
}
