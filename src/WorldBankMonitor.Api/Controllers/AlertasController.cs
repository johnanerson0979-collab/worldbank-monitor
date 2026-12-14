using Microsoft.AspNetCore.Mvc;
using WorldBankMonitor.Core.Datos;

namespace WorldBankMonitor.Api.Controllers;

[ApiController]
[Route("api/alertas")]
public class AlertasController : ControllerBase
{
    private readonly RepositorioAlertas _alertas;

    public AlertasController(RepositorioAlertas alertas)
    {
        _alertas = alertas;
    }

    // GET /api/alertas?soloActivas=true&cantidad=50
    [HttpGet]
    public async Task<IActionResult> Listar(
        [FromQuery] bool soloActivas = true,
        [FromQuery] int cantidad = 50)
        => Ok(await _alertas.ObtenerAsync(soloActivas, Math.Clamp(cantidad, 1, 200)));
}
