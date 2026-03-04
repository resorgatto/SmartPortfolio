using CompraProgramada.Domain.Entities;
using CompraProgramada.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace CompraProgramada.Application.Services;

/// <summary>
/// Motor de Rebalanceamento.
/// A) Por mudança na composição da cesta Top Five (RN-045 a RN-049).
/// B) Por desvio de proporção (RN-050 a RN-052).
/// Regras fiscais: RN-057 a RN-062.
/// </summary>
public class RebalanceamentoService
{
    private readonly IClienteRepository _clienteRepo;
    private readonly ICustodiaRepository _custodiaRepo;
    private readonly IContaGraficaRepository _contaGraficaRepo;
    private readonly ICotahistParser _cotahistParser;
    private readonly IKafkaProducer _kafkaProducer;
    private readonly ILogger<RebalanceamentoService> _logger;
    private readonly string _pastaCotacoes;

    private const decimal LIMIAR_DESVIO = 5.0m; // 5 pontos percentuais
    private const decimal LIMITE_ISENCAO_IR = 20000m;
    private const decimal ALIQUOTA_IR_VENDA = 0.20m;

    public RebalanceamentoService(
        IClienteRepository clienteRepo,
        ICustodiaRepository custodiaRepo,
        IContaGraficaRepository contaGraficaRepo,
        ICotahistParser cotahistParser,
        IKafkaProducer kafkaProducer,
        ILogger<RebalanceamentoService> logger,
        string pastaCotacoes = "cotacoes")
    {
        _clienteRepo = clienteRepo;
        _custodiaRepo = custodiaRepo;
        _contaGraficaRepo = contaGraficaRepo;
        _cotahistParser = cotahistParser;
        _kafkaProducer = kafkaProducer;
        _logger = logger;
        _pastaCotacoes = pastaCotacoes;
    }

    /// <summary>
    /// Rebalanceamento por mudança de cesta (RN-045 a RN-049).
    /// </summary>
    public async Task RebalancearPorMudancaCestaAsync(
        CestaRecomendacao cestaAnterior, CestaRecomendacao cestaNova)
    {
        _logger.LogInformation("Iniciando rebalanceamento por mudança de cesta");

        var clientesAtivos = await _clienteRepo.GetAtivosAsync();
        var tickersAnterior = cestaAnterior.Itens.Select(i => i.Ticker).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var tickersNova = cestaNova.Itens.Select(i => i.Ticker).ToHashSet(StringComparer.OrdinalIgnoreCase);

        var ativosSairam = tickersAnterior.Except(tickersNova, StringComparer.OrdinalIgnoreCase).ToList();
        var ativosEntraram = tickersNova.Except(tickersAnterior, StringComparer.OrdinalIgnoreCase).ToList();

        // Obter cotações de todos os tickers envolvidos
        var todosTickers = tickersAnterior.Union(tickersNova).ToList();
        var cotacoes = _cotahistParser.ObterCotacoesFechamento(_pastaCotacoes, todosTickers);

        foreach (var cliente in clientesAtivos)
        {
            try
            {
                await RebalancearClienteAsync(
                    cliente, cestaAnterior, cestaNova,
                    ativosSairam, ativosEntraram, cotacoes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao rebalancear cliente {ClienteId}", cliente.Id);
            }
        }

        _logger.LogInformation("Rebalanceamento concluído para {Count} clientes", clientesAtivos.Count);
    }

    private async Task RebalancearClienteAsync(
        Cliente cliente,
        CestaRecomendacao cestaAnterior,
        CestaRecomendacao cestaNova,
        List<string> ativosSairam,
        List<string> ativosEntraram,
        Dictionary<string, decimal> cotacoes)
    {
        var contaFilhote = cliente.ContaGrafica;
        if (contaFilhote == null) return;

        decimal totalVendasMes = 0;
        decimal lucroTotalMes = 0;

        // RN-046/047: Vender ativos que saíram da cesta
        decimal valorObtidoVendas = 0;

        foreach (var ticker in ativosSairam)
        {
            var custodia = await _custodiaRepo.GetByContaETickerAsync(contaFilhote.Id, ticker);
            if (custodia == null || custodia.Quantidade == 0) continue;

            if (!cotacoes.TryGetValue(ticker, out var cotacao)) continue;

            var valorVenda = custodia.Quantidade * cotacao;
            var lucro = custodia.RemoverQuantidade(custodia.Quantidade, cotacao);

            valorObtidoVendas += valorVenda;
            totalVendasMes += valorVenda;
            lucroTotalMes += lucro;

            await _custodiaRepo.UpdateAsync(custodia);

            _logger.LogInformation("Cliente {Id}: Vendeu {Qtd} {Ticker} por R$ {Valor}",
                cliente.Id, custodia.Quantidade, ticker, valorVenda);
        }

        // RN-049: Rebalancear ativos que mudaram de percentual
        var valorTotalCarteira = 0m;
        var custodiaAtual = await _custodiaRepo.GetByContaGraficaIdAsync(contaFilhote.Id);

        foreach (var item in custodiaAtual.Where(c => c.Quantidade > 0))
        {
            if (cotacoes.TryGetValue(item.Ticker, out var cot))
                valorTotalCarteira += item.Quantidade * cot;
        }

        valorTotalCarteira += valorObtidoVendas; // Incluir caixa obtido das vendas

        foreach (var itemNovo in cestaNova.Itens)
        {
            var custodia = custodiaAtual.FirstOrDefault(c =>
                c.Ticker.Equals(itemNovo.Ticker, StringComparison.OrdinalIgnoreCase));

            if (!cotacoes.TryGetValue(itemNovo.Ticker, out var cotacao)) continue;

            var valorAlvo = valorTotalCarteira * (itemNovo.Percentual / 100m);
            var qtdAlvo = (int)Math.Truncate(valorAlvo / cotacao);

            if (ativosEntraram.Contains(itemNovo.Ticker, StringComparer.OrdinalIgnoreCase))
            {
                // RN-048: Comprar novos ativos com valor obtido das vendas
                if (qtdAlvo <= 0) continue;

                // Proporcionar o valor de venda entre os novos ativos
                var percentualNovos = cestaNova.Itens
                    .Where(i => ativosEntraram.Contains(i.Ticker, StringComparer.OrdinalIgnoreCase))
                    .Sum(i => i.Percentual);

                var proporcao = percentualNovos > 0 ? itemNovo.Percentual / percentualNovos : 0;
                var valorCompra = valorObtidoVendas * proporcao;
                var qtdCompra = (int)Math.Truncate(valorCompra / cotacao);

                if (qtdCompra <= 0) continue;

                if (custodia == null)
                {
                    custodia = new CustodiaItem
                    {
                        ContaGraficaId = contaFilhote.Id,
                        Ticker = itemNovo.Ticker,
                        Quantidade = 0,
                        PrecoMedio = 0
                    };
                    await _custodiaRepo.AddAsync(custodia);
                }

                custodia.AdicionarQuantidade(qtdCompra, cotacao);
                await _custodiaRepo.UpdateAsync(custodia);

                _logger.LogInformation("Cliente {Id}: Comprou {Qtd} {Ticker} por R$ {Valor}",
                    cliente.Id, qtdCompra, itemNovo.Ticker, qtdCompra * cotacao);
            }
            else if (custodia != null && custodia.Quantidade > 0)
            {
                // Ativo existente que mudou de percentual
                var qtdAtual = custodia.Quantidade;
                if (qtdAtual > qtdAlvo)
                {
                    // Vender excesso
                    var qtdVenda = qtdAtual - qtdAlvo;
                    var valorVenda = qtdVenda * cotacao;
                    var lucro = custodia.RemoverQuantidade(qtdVenda, cotacao);

                    totalVendasMes += valorVenda;
                    lucroTotalMes += lucro;

                    await _custodiaRepo.UpdateAsync(custodia);
                }
                else if (qtdAtual < qtdAlvo)
                {
                    // Comprar déficit (usando dinheiro das vendas)
                    var qtdCompra = qtdAlvo - qtdAtual;
                    custodia.AdicionarQuantidade(qtdCompra, cotacao);
                    await _custodiaRepo.UpdateAsync(custodia);
                }
            }
        }

        // RN-057 a RN-062: Calcular IR sobre vendas
        await CalcularEPublicarIRVendasAsync(cliente, totalVendasMes, lucroTotalMes);
    }

    /// <summary>
    /// Rebalanceamento por desvio de proporção (RN-050 a RN-052).
    /// </summary>
    public async Task RebalancearPorDesvioProporcaoAsync(CestaRecomendacao cestaAtiva)
    {
        _logger.LogInformation("Verificando desvio de proporção para rebalanceamento");

        var clientesAtivos = await _clienteRepo.GetAtivosAsync();
        var tickers = cestaAtiva.Itens.Select(i => i.Ticker).ToList();
        var cotacoes = _cotahistParser.ObterCotacoesFechamento(_pastaCotacoes, tickers);

        foreach (var cliente in clientesAtivos)
        {
            try
            {
                await VerificarERebalancearDesvioAsync(cliente, cestaAtiva, cotacoes);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao verificar desvio do cliente {ClienteId}", cliente.Id);
            }
        }
    }

    private async Task VerificarERebalancearDesvioAsync(
        Cliente cliente, CestaRecomendacao cesta, Dictionary<string, decimal> cotacoes)
    {
        var contaFilhote = cliente.ContaGrafica;
        if (contaFilhote == null) return;

        var custodia = await _custodiaRepo.GetByContaGraficaIdAsync(contaFilhote.Id);
        if (!custodia.Any()) return;

        // Calcular valor total da carteira
        decimal valorTotal = 0;
        var valoresPorTicker = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        foreach (var item in custodia.Where(c => c.Quantidade > 0))
        {
            if (cotacoes.TryGetValue(item.Ticker, out var cotacao))
            {
                var valor = item.Quantidade * cotacao;
                valoresPorTicker[item.Ticker] = valor;
                valorTotal += valor;
            }
        }

        if (valorTotal <= 0) return;

        // RN-050/051: Verificar desvio
        bool precisaRebalancear = false;
        foreach (var itemCesta in cesta.Itens)
        {
            var valorAtual = valoresPorTicker.GetValueOrDefault(itemCesta.Ticker, 0);
            var proporcaoAtual = (valorAtual / valorTotal) * 100m;
            var desvio = Math.Abs(proporcaoAtual - itemCesta.Percentual);

            if (desvio > LIMIAR_DESVIO)
            {
                precisaRebalancear = true;
                _logger.LogInformation(
                    "Cliente {Id}: {Ticker} com desvio de {Desvio}pp (atual={Atual}%, alvo={Alvo}%)",
                    cliente.Id, itemCesta.Ticker, desvio, proporcaoAtual, itemCesta.Percentual);
                break;
            }
        }

        if (!precisaRebalancear) return;

        // RN-052: Executar rebalanceamento
        decimal totalVendasMes = 0;
        decimal lucroTotalMes = 0;

        foreach (var itemCesta in cesta.Itens)
        {
            var custodiaTicker = custodia.FirstOrDefault(c =>
                c.Ticker.Equals(itemCesta.Ticker, StringComparison.OrdinalIgnoreCase));

            if (!cotacoes.TryGetValue(itemCesta.Ticker, out var cotacao)) continue;

            var valorAlvo = valorTotal * (itemCesta.Percentual / 100m);
            var qtdAlvo = (int)Math.Truncate(valorAlvo / cotacao);

            if (custodiaTicker == null)
            {
                // Comprar ativo que não existe na carteira
                if (qtdAlvo > 0)
                {
                    var novaCustodia = new CustodiaItem
                    {
                        ContaGraficaId = contaFilhote!.Id,
                        Ticker = itemCesta.Ticker,
                        Quantidade = 0,
                        PrecoMedio = 0
                    };
                    await _custodiaRepo.AddAsync(novaCustodia);
                    novaCustodia.AdicionarQuantidade(qtdAlvo, cotacao);
                    await _custodiaRepo.UpdateAsync(novaCustodia);
                }
            }
            else if (custodiaTicker.Quantidade > qtdAlvo)
            {
                // Vender excesso
                var qtdVenda = custodiaTicker.Quantidade - qtdAlvo;
                var valorVenda = qtdVenda * cotacao;
                var lucro = custodiaTicker.RemoverQuantidade(qtdVenda, cotacao);

                totalVendasMes += valorVenda;
                lucroTotalMes += lucro;
                await _custodiaRepo.UpdateAsync(custodiaTicker);
            }
            else if (custodiaTicker.Quantidade < qtdAlvo)
            {
                // Comprar déficit
                var qtdCompra = qtdAlvo - custodiaTicker.Quantidade;
                custodiaTicker.AdicionarQuantidade(qtdCompra, cotacao);
                await _custodiaRepo.UpdateAsync(custodiaTicker);
            }
        }

        await CalcularEPublicarIRVendasAsync(cliente, totalVendasMes, lucroTotalMes);
    }

    /// <summary>
    /// Calcula e publica IR sobre vendas no Kafka (RN-057 a RN-062).
    /// </summary>
    private async Task CalcularEPublicarIRVendasAsync(
        Cliente cliente, decimal totalVendasMes, decimal lucroTotalMes)
    {
        if (totalVendasMes <= 0) return;

        decimal valorIR = 0;

        // RN-058: Se total vendas <= R$20k, isento
        if (totalVendasMes > LIMITE_ISENCAO_IR)
        {
            // RN-059: 20% sobre lucro líquido
            if (lucroTotalMes > 0)
            {
                valorIR = Math.Round(lucroTotalMes * ALIQUOTA_IR_VENDA, 2);
            }
            // RN-061: Se prejuízo, IR = R$0
        }

        // RN-062: Publicar no Kafka
        await _kafkaProducer.PublicarIRVendaAsync(new
        {
            tipo = "IR_VENDA",
            clienteId = cliente.Id,
            cpf = cliente.Cpf,
            mesReferencia = DateTime.UtcNow.ToString("yyyy-MM"),
            totalVendasMes = totalVendasMes,
            lucroLiquido = lucroTotalMes,
            aliquota = totalVendasMes > LIMITE_ISENCAO_IR && lucroTotalMes > 0 ? ALIQUOTA_IR_VENDA : 0m,
            valorIR = valorIR,
            dataCalculo = DateTime.UtcNow
        });

        _logger.LogInformation(
            "IR Venda - Cliente {Id}: total vendas={VendasTotal}, lucro={Lucro}, IR={IR}",
            cliente.Id, totalVendasMes, lucroTotalMes, valorIR);
    }
}
