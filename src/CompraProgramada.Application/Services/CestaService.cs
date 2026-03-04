using CompraProgramada.Application.DTOs;
using CompraProgramada.Domain.Entities;
using CompraProgramada.Domain.Interfaces;

namespace CompraProgramada.Application.Services;

public class CestaService
{
    private readonly ICestaRepository _cestaRepo;
    private readonly ICotahistParser _cotahistParser;
    private readonly RebalanceamentoService? _rebalanceamentoService;
    private readonly string _pastaCotacoes;

    public CestaService(
        ICestaRepository cestaRepo,
        ICotahistParser cotahistParser,
        RebalanceamentoService? rebalanceamentoService = null,
        string pastaCotacoes = "cotacoes")
    {
        _cestaRepo = cestaRepo;
        _cotahistParser = cotahistParser;
        _rebalanceamentoService = rebalanceamentoService;
        _pastaCotacoes = pastaCotacoes;
    }

    /// <summary>
    /// Cadastrar ou alterar cesta Top Five. RN-014 a RN-019.
    /// </summary>
    public async Task<CestaResponse> CadastrarOuAlterarAsync(CestaRequest request)
    {
        // Criar nova cesta
        var novaCesta = new CestaRecomendacao
        {
            Nome = request.Nome,
            Ativa = true,
            DataCriacao = DateTime.UtcNow,
            Itens = request.Itens.Select(i => new ItemCesta
            {
                Ticker = i.Ticker.ToUpper(),
                Percentual = i.Percentual
            }).ToList()
        };

        // RN-014 a RN-016: Validar
        novaCesta.Validar();

        // RN-017/018: Desativar cesta anterior se existir
        var cestaAnterior = await _cestaRepo.GetAtivaAsync();
        CestaDesativadaDto? cestaDesativadaDto = null;
        var rebalanceamentoDisparado = false;
        List<string>? ativosRemovidos = null;
        List<string>? ativosAdicionados = null;

        if (cestaAnterior != null)
        {
            cestaAnterior.Desativar();
            await _cestaRepo.UpdateAsync(cestaAnterior);

            cestaDesativadaDto = new CestaDesativadaDto(
                cestaAnterior.Id, cestaAnterior.Nome, cestaAnterior.DataDesativacao);

            // Identificar mudanças para rebalanceamento
            var tickersAnteriores = cestaAnterior.Itens.Select(i => i.Ticker).ToHashSet();
            var tickersNovos = novaCesta.Itens.Select(i => i.Ticker).ToHashSet();

            ativosRemovidos = tickersAnteriores.Except(tickersNovos).ToList();
            ativosAdicionados = tickersNovos.Except(tickersAnteriores).ToList();

            // RN-019: Disparar rebalanceamento se há mudanças
            if (ativosRemovidos.Any() || ativosAdicionados.Any() ||
                cestaAnterior.Itens.Any(i =>
                {
                    var novoItem = novaCesta.Itens.FirstOrDefault(n => n.Ticker == i.Ticker);
                    return novoItem != null && novoItem.Percentual != i.Percentual;
                }))
            {
                rebalanceamentoDisparado = true;
            }
        }

        await _cestaRepo.AddAsync(novaCesta);

        // Executar rebalanceamento em background se necessário
        if (rebalanceamentoDisparado && _rebalanceamentoService != null)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await _rebalanceamentoService.RebalancearPorMudancaCestaAsync(
                        cestaAnterior!, novaCesta);
                }
                catch (Exception)
                {
                    // Log error - em produção usaríamos ILogger
                }
            });
        }

        var mensagem = cestaAnterior == null
            ? "Primeira cesta cadastrada com sucesso."
            : $"Cesta atualizada. Rebalanceamento disparado para clientes ativos.";

        return new CestaResponse(
            novaCesta.Id, novaCesta.Nome, novaCesta.Ativa, novaCesta.DataCriacao,
            novaCesta.Itens.Select(i => new ItemCestaDto(i.Ticker, i.Percentual)).ToList(),
            rebalanceamentoDisparado, cestaDesativadaDto,
            ativosRemovidos, ativosAdicionados, mensagem);
    }

    /// <summary>
    /// Obter cesta ativa com cotações atuais.
    /// </summary>
    public async Task<CestaAtualResponse> ObterAtualAsync()
    {
        var cesta = await _cestaRepo.GetAtivaAsync();
        if (cesta == null)
            throw new KeyNotFoundException("CESTA_NAO_ENCONTRADA|Nenhuma cesta ativa encontrada.");

        var tickers = cesta.Itens.Select(i => i.Ticker).ToList();
        var cotacoes = _cotahistParser.ObterCotacoesFechamento(_pastaCotacoes, tickers);

        var itens = cesta.Itens.Select(i => new ItemCestaComCotacaoDto(
            i.Ticker, i.Percentual,
            cotacoes.GetValueOrDefault(i.Ticker))).ToList();

        return new CestaAtualResponse(
            cesta.Id, cesta.Nome, cesta.Ativa, cesta.DataCriacao, itens);
    }

    /// <summary>
    /// Obter histórico de cestas.
    /// </summary>
    public async Task<HistoricoCestasResponse> ObterHistoricoAsync()
    {
        var cestas = await _cestaRepo.GetHistoricoAsync();

        var resultado = cestas.Select(c => new CestaHistoricoDto(
            c.Id, c.Nome, c.Ativa, c.DataCriacao, c.DataDesativacao,
            c.Itens.Select(i => new ItemCestaDto(i.Ticker, i.Percentual)).ToList()))
            .ToList();

        return new HistoricoCestasResponse(resultado);
    }
}
