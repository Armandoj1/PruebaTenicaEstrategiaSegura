using System.ComponentModel.DataAnnotations;
using Reservas.Web.ViewModels.Reservas;

namespace Reservas.Web.ViewModels.Perfil;

public class PerfilViewModel
{
    [Required(ErrorMessage = "La identificacion es obligatoria.")]
    [RegularExpression(@"^\d{1,12}$", ErrorMessage = "La identificacion solo debe contener numeros (maximo 12).")]
    public string NumeroDocumento { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    [StringLength(120, ErrorMessage = "El nombre completo no puede superar 120 caracteres.")]
    public string NombreCompleto { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "El correo no es valido.")]
    public string? Email { get; set; }

    [RegularExpression(@"^\d{10}$", ErrorMessage = "El celular debe tener 10 digitos.")]
    public string? Celular { get; set; }

    public int TotalReservas { get; set; }
    public DateTime? UltimaReserva { get; set; }
    public decimal TotalGastado { get; set; }
    public IReadOnlyList<MisReservaItemViewModel> Reservas { get; set; } = Array.Empty<MisReservaItemViewModel>();
}
