using CompraProgramada.Application.DTOs;
using CompraProgramada.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CompraProgramada.API.Controllers;

[ApiController]
[Route("api/clientes")]
[Produces("application/json")]
public class ClientesController : ControllerBase
{
    private readonly ClienteService _clienteService;

    public ClientesController(ClienteService clienteService)
    {
        _clienteService = clienteService;
    }

    /// <summary>
    /// Adesão ao produto de Compra Programada.
    /// </summary>
    [HttpPost("adesao")]
    [ProducesResponseType(typeof(AdesaoResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Aderir([FromBody] AdesaoRequest request)
    {
        try
        {
            var response = await _clienteService.AderirAsync(request);
            return Created($"/api/clientes/{response.ClienteId}/carteira", response);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("CLIENTE_CPF_DUPLICADO"))
        {
            return BadRequest(new ErroResponse("CPF já cadastrado no sistema.", "CLIENTE_CPF_DUPLICADO"));
        }
        catch (ArgumentException ex) when (ex.Message.Contains("VALOR_MENSAL_INVALIDO"))
        {
            return BadRequest(new ErroResponse("O valor mensal mínimo é de R$ 100,00.", "VALOR_MENSAL_INVALIDO"));
        }
    }

    /// <summary>
    /// Saída do produto. Mantém posição existente na custódia.
    /// </summary>
    [HttpPost("{clienteId}/saida")]
    [ProducesResponseType(typeof(SaidaResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Sair(int clienteId)
    {
        try
        {
            var response = await _clienteService.SairAsync(clienteId);
            return Ok(response);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ErroResponse("Cliente não encontrado.", "CLIENTE_NAO_ENCONTRADO"));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("CLIENTE_JA_INATIVO"))
        {
            return BadRequest(new ErroResponse("Cliente já havia saído do produto.", "CLIENTE_JA_INATIVO"));
        }
    }

    /// <summary>
    /// Alterar o valor mensal de aporte do cliente.
    /// </summary>
    [HttpPut("{clienteId}/valor-mensal")]
    [ProducesResponseType(typeof(AlterarValorResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> AlterarValorMensal(int clienteId, [FromBody] AlterarValorRequest request)
    {
        try
        {
            var response = await _clienteService.AlterarValorMensalAsync(clienteId, request);
            return Ok(response);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ErroResponse("Cliente não encontrado.", "CLIENTE_NAO_ENCONTRADO"));
        }
        catch (ArgumentException)
        {
            return BadRequest(new ErroResponse("O valor mensal mínimo é de R$ 100,00.", "VALOR_MENSAL_INVALIDO"));
        }
    }

    /// <summary>
    /// Consultar a carteira (custódia) do cliente com P/L e composição.
    /// </summary>
    [HttpGet("{clienteId}/carteira")]
    [ProducesResponseType(typeof(CarteiraResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConsultarCarteira(int clienteId)
    {
        try
        {
            var response = await _clienteService.ConsultarCarteiraAsync(clienteId);
            return Ok(response);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ErroResponse("Cliente não encontrado.", "CLIENTE_NAO_ENCONTRADO"));
        }
    }

    /// <summary>
    /// Consultar a rentabilidade detalhada da carteira do cliente.
    /// </summary>
    [HttpGet("{clienteId}/rentabilidade")]
    [ProducesResponseType(typeof(RentabilidadeResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ConsultarRentabilidade(int clienteId)
    {
        try
        {
            var response = await _clienteService.ConsultarRentabilidadeAsync(clienteId);
            return Ok(response);
        }
        catch (KeyNotFoundException)
        {
            return NotFound(new ErroResponse("Cliente não encontrado.", "CLIENTE_NAO_ENCONTRADO"));
        }
    }
}
