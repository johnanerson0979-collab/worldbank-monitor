using Microsoft.AspNetCore.Mvc;
using WorldBankMonitor.Core.Datos;

namespace WorldBankMonitor.Api.Controllers;

[ApiController]
[Route("api/reglas")]
public class ReglasController : ControllerBase
{
    private readonly RepositorioReglas _reglas;

    public ReglasController(RepositorioReglas reglas)
    {
        _reglas = reglas;
    }

    // GET /api/reglas
    [HttpGet]
    public async Task<IActionResult> Listar() => Ok(await _reglas.ObtenerActivasAsync());
}
