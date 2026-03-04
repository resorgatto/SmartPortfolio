using CompraProgramada.Application.DTOs;
using CompraProgramada.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CompraProgramada.API.Controllers;

[ApiController]
[Route("api/admin")]
[Produces("application/json")]
public class AdminController : ControllerBase
{
    private readonly CestaService _cestaService;
    private readonly ClienteService _clienteService;

    public AdminController(CestaService cestaService, ClienteService clienteService)
    {
        _cestaService = cestaService;
        _clienteService = clienteService;
    }

    /// <summary>
    /// Cadastrar ou alterar a cesta Top Five. Dispara rebalanceamento se houver mudanças.
    /// </summary>
    [HttpPost("cesta")]
    [ProducesResponseType(typeof(CestaResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CadastrarCesta([FromBody] CestaRequest request)
    {
        try
        {
            var response = await _cestaService.CadastrarOuAlterarAsync(request);
            return Created($"/api/admin/cesta/atual", response);
        }
        catch (ArgumentException ex)
        {
            var codigo = ex.Message.Contains("5 ativos") ? "QUANTIDADE_ATIVOS_INVALIDA" : "PERCENTUAIS_INVALIDOS";
            return BadRequest(new ErroResponse(ex.Message, codigo));
        }
    }

    /// <summary>
    /// Consultar a cesta ativa com cotações atuais.
    /// </summary>
    [HttpGet("cesta/atual")]
    [ProducesResponseType(typeof(CestaAtualResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObterCestaAtual()
    {
        try
        {
            var response = await _cestaService.ObterAtualAsync();
            return Ok(response);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ErroResponse("Nenhuma cesta ativa encontrada.", "CESTA_NAO_ENCONTRADA"));
        }
    }

    /// <summary>
    /// Consultar histórico de todas as cestas.
    /// </summary>
    [HttpGet("cesta/historico")]
    [ProducesResponseType(typeof(HistoricoCestasResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ObterHistorico()
    {
        var response = await _cestaService.ObterHistoricoAsync();
        return Ok(response);
    }

    /// <summary>
    /// Consultar custódia master (resíduos).
    /// </summary>
    [HttpGet("conta-master/custodia")]
    [ProducesResponseType(typeof(CustodiaMasterResponse), StatusCodes.Status200OK)]
    public async Task<IActionResult> ConsultarCustodiaMaster(
        [FromServices] Domain.Interfaces.IContaGraficaRepository contaRepo,
        [FromServices] Domain.Interfaces.ICotahistParser parser)
    {
        var contaMaster = await contaRepo.GetMasterAsync();
        if (contaMaster == null)
            return NotFound(new ErroResponse("Conta master não encontrada.", "CONTA_MASTER_NAO_ENCONTRADA"));

        var custodia = contaMaster.Custodia.Where(c => c.Quantidade > 0).ToList();
        var tickers = custodia.Select(c => c.Ticker).ToList();
        var cotacoes = parser.ObterCotacoesFechamento("cotacoes", tickers);

        var itens = custodia.Select(c => new CustodiaMasterItemDto(
            c.Ticker, c.Quantidade, c.PrecoMedio,
            cotacoes.GetValueOrDefault(c.Ticker),
            $"Resíduo distribuição")).ToList();

        var valorTotal = itens.Sum(i => i.ValorAtual ?? 0);

        return Ok(new CustodiaMasterResponse(
            new ContaMasterDto(contaMaster.Id, contaMaster.NumeroConta, "MASTER"),
            itens, valorTotal));
    }
}
