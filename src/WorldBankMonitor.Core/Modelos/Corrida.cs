namespace WorldBankMonitor.Core.Modelos;

// Espejo de la tabla corridas_auditoria del P1. Solo lectura.
public class Corrida
{
    public long Id { get; set; }
    public DateTime FechaInicio { get; set; }
    public DateTime? FechaFin { get; set; }
    public string Estado { get; set; } = "";
    public int FilasExtraidas { get; set; }
    public int FilasCargadas { get; set; }
    public int FilasConNulos { get; set; }
    public decimal? DuracionSegundos { get; set; }
    public string? MensajeError { get; set; }
}
