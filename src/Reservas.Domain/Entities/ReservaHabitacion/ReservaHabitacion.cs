namespace Reservas.Domain.Entities;

public class ReservaHabitacion
{
    public int ReservaHabitacionId { get; set; }
    public int ReservaId { get; set; }
    public int HabitacionId { get; set; }
    public decimal ValorNoche { get; set; }
}
