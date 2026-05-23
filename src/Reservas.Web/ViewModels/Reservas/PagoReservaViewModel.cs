using System.ComponentModel.DataAnnotations;

namespace Reservas.Web.ViewModels.Reservas;

public class PagoReservaViewModel
{
    public int ReservaId { get; set; }

    public string Sitio { get; set; } = string.Empty;

    public DateOnly FechaIngreso { get; set; }

    public DateOnly FechaSalida { get; set; }

    public int NumeroPersonas { get; set; }

    public int NumeroHabitaciones { get; set; }

    public decimal ValorTotal { get; set; }

    public string EstadoPago { get; set; } = "Pendiente";

    [Required(ErrorMessage = "Selecciona un metodo de pago.")]
    public string MetodoPago { get; set; } = "PSE";

    public string Operacion { get; set; } = "Aprobar";

    [Display(Name = "Acepto continuar con el pago simulado")]
    public bool ConfirmarPago { get; set; }

    public bool UsaPasarelaExterna { get; set; }

    public string NombrePasarela { get; set; } = string.Empty;

    public string MensajePasarela { get; set; } = string.Empty;

    public string ReferenciaPago { get; set; } = string.Empty;

    public string ObservacionPago { get; set; } = string.Empty;

    [Display(Name = "Numero de transaccion Wompi")]
    public string TransaccionWompiId { get; set; } = string.Empty;
}
