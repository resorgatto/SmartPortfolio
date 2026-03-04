using CompraProgramada.Application.DTOs;
using CompraProgramada.Domain.Entities;
using CompraProgramada.Domain.Interfaces;

namespace CompraProgramada.Application.Services;

public class ClienteService
{
    private readonly IClienteRepository _clienteRepo;
    private readonly IContaGraficaRepository _contaGraficaRepo;
    private readonly ICustodiaRepository _custodiaRepo;
    private readonly IHistoricoAporteRepository _historicoRepo;
    private readonly ICotahistParser _cotahistParser;
    private readonly string _pastaCotacoes;

    public ClienteService(
        IClienteRepository clienteRepo,
        IContaGraficaRepository contaGraficaRepo,
        ICustodiaRepository custodiaRepo,
        IHistoricoAporteRepository historicoRepo,
        ICotahistParser cotahistParser,
        string pastaCotacoes = "cotacoes")
    {
        _clienteRepo = clienteRepo;
        _contaGraficaRepo = contaGraficaRepo;
        _custodiaRepo = custodiaRepo;
        _historicoRepo = historicoRepo;
        _cotahistParser = cotahistParser;
        _pastaCotacoes = pastaCotacoes;
    }

    /// <summary>
    /// Adesão ao produto. RN-001 a RN-006.
    /// </summary>
    public async Task<AdesaoResponse> AderirAsync(AdesaoRequest request)
    {
        // RN-002: CPF único
        var existente = await _clienteRepo.GetByCpfAsync(request.Cpf);
        if (existente != null)
            throw new InvalidOperationException("CLIENTE_CPF_DUPLICADO|CPF já cadastrado no sistema.");

        // RN-003: Valor mínimo
        if (request.ValorMensal < 100m)
            throw new ArgumentException("VALOR_MENSAL_INVALIDO|O valor mensal mínimo é de R$ 100,00.");

        // RN-001/005/006: Criar cliente
        var cliente = new Cliente
        {
            Nome = request.Nome,
            Cpf = request.Cpf,
            Email = request.Email,
            ValorMensal = request.ValorMensal,
            Ativo = true,
            DataAdesao = DateTime.UtcNow
        };

        await _clienteRepo.AddAsync(cliente);

        // RN-004: Criar conta gráfica filhote + custódia
        var sequencial = await _contaGraficaRepo.GetProximoSequencialAsync();
        var contaGrafica = ContaGrafica.CriarFilhote(cliente.Id, sequencial);
        await _contaGraficaRepo.AddAsync(contaGrafica);

        return new AdesaoResponse(
            cliente.Id, cliente.Nome, cliente.Cpf, cliente.Email,
            cliente.ValorMensal, cliente.Ativo, cliente.DataAdesao,
            new ContaGraficaDto(contaGrafica.Id, contaGrafica.NumeroConta,
                contaGrafica.Tipo.ToString(), contaGrafica.DataCriacao));
    }

    /// <summary>
    /// Saída do produto. RN-007 a RN-010.
    /// </summary>
    public async Task<SaidaResponse> SairAsync(int clienteId)
    {
        var cliente = await _clienteRepo.GetByIdAsync(clienteId);
        if (cliente == null)
            throw new KeyNotFoundException("CLIENTE_NAO_ENCONTRADO|Cliente não encontrado.");

        if (!cliente.Ativo)
            throw new InvalidOperationException("CLIENTE_JA_INATIVO|Cliente já havia saído do produto.");

        cliente.Desativar();
        await _clienteRepo.UpdateAsync(cliente);

        return new SaidaResponse(
            cliente.Id, cliente.Nome, cliente.Ativo, cliente.DataSaida,
            "Adesão encerrada. Sua posição em custódia foi mantida.");
    }

    /// <summary>
    /// Alterar valor mensal. RN-011 a RN-013.
    /// </summary>
    public async Task<AlterarValorResponse> AlterarValorMensalAsync(int clienteId, AlterarValorRequest request)
    {
        var cliente = await _clienteRepo.GetByIdAsync(clienteId);
        if (cliente == null)
            throw new KeyNotFoundException("CLIENTE_NAO_ENCONTRADO|Cliente não encontrado.");

        var valorAnterior = cliente.ValorMensal;
        cliente.AlterarValorMensal(request.NovoValorMensal);
        await _clienteRepo.UpdateAsync(cliente);

        // RN-013: Manter histórico
        await _historicoRepo.AddAsync(new HistoricoAporte
        {
            ClienteId = clienteId,
            Data = DateTime.UtcNow,
            Valor = valorAnterior,
            Parcela = "ALTERACAO"
        });

        return new AlterarValorResponse(
            cliente.Id, valorAnterior, cliente.ValorMensal, DateTime.UtcNow,
            "Valor mensal atualizado. O novo valor será considerado a partir da próxima data de compra.");
    }

    /// <summary>
    /// Consultar carteira. RN-063 a RN-070.
    /// </summary>
    public async Task<CarteiraResponse> ConsultarCarteiraAsync(int clienteId)
    {
        var cliente = await _clienteRepo.GetByIdWithCustodiaAsync(clienteId);
        if (cliente == null)
            throw new KeyNotFoundException("CLIENTE_NAO_ENCONTRADO|Cliente não encontrado.");

        var contaGrafica = cliente.ContaGrafica;
        if (contaGrafica == null)
            throw new InvalidOperationException("Conta gráfica não encontrada.");

        var custodia = contaGrafica.Custodia.Where(c => c.Quantidade > 0).ToList();

        // Obter cotações atuais
        var tickers = custodia.Select(c => c.Ticker).ToList();
        var cotacoes = _cotahistParser.ObterCotacoesFechamento(_pastaCotacoes, tickers);

        // Calcular histórico de aportes para valor investido total
        var historicoAportes = await _historicoRepo.GetByClienteIdAsync(clienteId);
        var valorTotalInvestido = historicoAportes
            .Where(h => h.Parcela != "ALTERACAO")
            .Sum(h => h.Valor);

        var ativos = new List<AtivoCarteiraDto>();
        decimal valorAtualTotal = 0;

        foreach (var item in custodia)
        {
            var cotacaoAtual = cotacoes.GetValueOrDefault(item.Ticker, item.PrecoMedio);
            var valorAtual = item.CalcularValorAtual(cotacaoAtual);
            var pl = item.CalcularPL(cotacaoAtual);
            var plPercentual = item.PrecoMedio > 0
                ? Math.Round((cotacaoAtual - item.PrecoMedio) / item.PrecoMedio * 100, 2)
                : 0;

            valorAtualTotal += valorAtual;

            ativos.Add(new AtivoCarteiraDto(
                item.Ticker, item.Quantidade, item.PrecoMedio,
                cotacaoAtual, valorAtual, pl, plPercentual, 0));
        }

        // Calcular composição percentual
        var ativosComComposicao = ativos.Select(a =>
            a with { ComposicaoCarteira = valorAtualTotal > 0
                ? Math.Round(a.ValorAtual / valorAtualTotal * 100, 2)
                : 0 })
            .ToList();

        var plTotal = valorAtualTotal - valorTotalInvestido;
        var rentabilidade = valorTotalInvestido > 0
            ? Math.Round((valorAtualTotal - valorTotalInvestido) / valorTotalInvestido * 100, 2)
            : 0;

        return new CarteiraResponse(
            cliente.Id, cliente.Nome, contaGrafica.NumeroConta, DateTime.UtcNow,
            new ResumoCarteiraDto(valorTotalInvestido, valorAtualTotal, plTotal, rentabilidade),
            ativosComComposicao);
    }

    /// <summary>
    /// Consultar rentabilidade detalhada.
    /// </summary>
    public async Task<RentabilidadeResponse> ConsultarRentabilidadeAsync(int clienteId)
    {
        var carteira = await ConsultarCarteiraAsync(clienteId);
        var cliente = await _clienteRepo.GetByIdAsync(clienteId);
        var historicoAportes = await _historicoRepo.GetByClienteIdAsync(clienteId);

        var aportes = historicoAportes
            .Where(h => h.Parcela != "ALTERACAO")
            .Select(h => new HistoricoAporteDto(h.Data, h.Valor, h.Parcela))
            .ToList();

        // Evolução simplificada: baseada nos aportes
        var evolucao = new List<EvolucaoCarteiraDto>();
        decimal acumulado = 0;
        foreach (var aporte in aportes)
        {
            acumulado += aporte.Valor;
            evolucao.Add(new EvolucaoCarteiraDto(
                aporte.Data, acumulado, acumulado, 0));
        }

        // Último ponto com valor atual
        if (evolucao.Count > 0)
        {
            var ultimo = evolucao[^1];
            evolucao[^1] = ultimo with
            {
                ValorCarteira = carteira.Resumo.ValorAtualCarteira,
                Rentabilidade = carteira.Resumo.RentabilidadePercentual
            };
        }

        return new RentabilidadeResponse(
            carteira.ClienteId, carteira.Nome, DateTime.UtcNow,
            carteira.Resumo, aportes, evolucao);
    }
}
