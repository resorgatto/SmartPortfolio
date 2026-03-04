using CompraProgramada.Application.DTOs;
using CompraProgramada.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace CompraProgramada.API.Controllers;

[ApiController]
[Route("api/motor")]
[Produces("application/json")]
public class MotorController : ControllerBase
{
    private readonly MotorCompraService _motorService;

    public MotorController(MotorCompraService motorService)
    {
        _motorService = motorService;
    }

    /// <summary>
    /// Executar compra programada manualmente para uma data de referência.
    /// </summary>
    [HttpPost("executar-compra")]
    [ProducesResponseType(typeof(ExecutarCompraResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ErroResponse), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ExecutarCompra([FromBody] ExecutarCompraRequest request)
    {
        try
        {
            if (!DateTime.TryParse(request.DataReferencia, out var dataRef))
                return BadRequest(new ErroResponse("Data inválida. Use formato YYYY-MM-DD.", "DATA_INVALIDA"));

            var response = await _motorService.ExecutarCompraAsync(dataRef);
            return Ok(response);
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("COMPRA_JA_EXECUTADA"))
        {
            return Conflict(new ErroResponse("Compra já foi executada para esta data.", "COMPRA_JA_EXECUTADA"));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("CESTA_NAO_ENCONTRADA"))
        {
            return NotFound(new ErroResponse("Nenhuma cesta ativa encontrada.", "CESTA_NAO_ENCONTRADA"));
        }
        catch (InvalidOperationException ex) when (ex.Message.Contains("COTACAO_NAO_ENCONTRADA"))
        {
            return NotFound(new ErroResponse(ex.Message.Split('|').Last(), "COTACAO_NAO_ENCONTRADA"));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new ErroResponse(ex.Message, "ERRO_MOTOR"));
        }
    }
}
