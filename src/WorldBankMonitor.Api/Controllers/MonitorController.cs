using Microsoft.AspNetCore.Mvc;
using WorldBankMonitor.Core.Reglas;

namespace WorldBankMonitor.Api.Controllers;

[ApiController]
[Route("api/monitor")]
public class MonitorController : ControllerBase
{
    private readonly MotorReglas _motor;

    public MonitorController(MotorReglas motor)
    {
        _motor = motor;
    }

    // POST /api/monitor/evaluar
    // Dispara una evaluación del Motor de reglas bajo demanda.
    // Lo usa GitHub Actions (cron) para la evaluación periódica en producción.
    [HttpPost("evaluar")]
    public async Task<IActionResult> Evaluar(CancellationToken ct)
    {
        await _motor.EvaluarTodoAsync(ct);
        return Ok(new { mensaje = "Evaluación ejecutada" });
    }
}
