namespace WorldBankMonitor.Core.Modelos;

// Regla configurable que el Motor evalúa contra las corridas
public class ReglaMonitor
{
    public int Id { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string? Descripcion { get; set; }
    public string Tipo { get; set; } = "";
    public decimal Umbral { get; set; }
    public bool Activa { get; set; } = true;
}
