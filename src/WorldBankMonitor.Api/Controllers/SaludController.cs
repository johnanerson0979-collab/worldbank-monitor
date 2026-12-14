using Microsoft.AspNetCore.Mvc;
using WorldBankMonitor.Core.Datos;

namespace WorldBankMonitor.Api.Controllers;

[ApiController]
[Route("api/salud")]
public class SaludController : ControllerBase
{
    private readonly ConsultasMonitor _consultas;

    public SaludController(ConsultasMonitor consultas)
    {
        _consultas = consultas;
    }

    // GET /api/salud/resumen
    [HttpGet("resumen")]
    public async Task<IActionResult> Resumen()
        => Ok(await _consultas.ObtenerResumenAsync());

    // GET /api/salud/corridas?cantidad=20
    [HttpGet("corridas")]
    public async Task<IActionResult> Corridas([FromQuery] int cantidad = 20)
        => Ok(await _consultas.ObtenerCorridasAsync(Math.Clamp(cantidad, 1, 100)));
}
