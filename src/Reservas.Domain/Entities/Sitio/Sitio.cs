namespace Reservas.Domain.Entities;

public class Sitio
{
    public int SitioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Ciudad { get; set; } = string.Empty;
    public string TipoSitio { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}
