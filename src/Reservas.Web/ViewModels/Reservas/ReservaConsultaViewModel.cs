using System.ComponentModel.DataAnnotations;

namespace Reservas.Web.ViewModels.Reservas;

public class ReservaConsultaViewModel : IValidatableObject
{
    [Required]
    [DataType(DataType.Date)]
    public DateOnly FechaIngreso { get; set; } = DateOnly.FromDateTime(DateTime.Today);

    [Required]
    [DataType(DataType.Date)]
    public DateOnly FechaSalida { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [Range(1, 46, ErrorMessage = "El numero de personas debe estar entre 1 y 46.")]
    public int NumeroPersonas { get; set; } = 1;

    [Range(1, 20)]
    public int NumeroHabitaciones { get; set; } = 1;

    [Range(1, int.MaxValue)]
    public int SitioId { get; set; }

    [Range(1, int.MaxValue)]
    public int TemporadaId { get; set; }

    [Range(1, int.MaxValue)]
    public int TipoAlojamientoId { get; set; }

    public bool IncluyeLavanderia { get; set; }

    [Range(0, 10)]
    public int AcompanantesVisitaDia { get; set; }

    public List<int> HabitacionesSeleccionadasIds { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (FechaSalida <= FechaIngreso)
        {
            yield return new ValidationResult(
                "La fecha de salida debe ser posterior a la fecha de llegada.",
                [nameof(FechaSalida)]);
        }
    }
}
