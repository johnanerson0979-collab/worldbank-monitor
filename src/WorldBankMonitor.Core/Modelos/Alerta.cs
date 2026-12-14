namespace WorldBankMonitor.Core.Modelos;

// Alerta generada por el Motor al evaluar una regla
public class Alerta
{
    public long Id { get; set; }
    public int ReglaId { get; set; }
    public long? CorridaId { get; set; }
    public string Nivel { get; set; } = "WARN";   // INFO, WARN, CRITICA
    public string Mensaje { get; set; } = "";
    public bool Resuelta { get; set; }
    public DateTime CreadaEn { get; set; }
    public DateTime? ResueltaEn { get; set; }

    // Datos de la regla (JOIN para mostrar en el dashboard)
    public string? ReglaCodigo { get; set; }
    public string? ReglaNombre { get; set; }
}
