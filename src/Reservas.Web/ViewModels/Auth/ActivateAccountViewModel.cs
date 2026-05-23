using System.ComponentModel.DataAnnotations;

namespace Reservas.Web.ViewModels.Auth;

public class ActivateAccountViewModel
{
    [Required(ErrorMessage = "La identificacion es obligatoria.")]
    [Display(Name = "Identificacion")]
    public string NumeroDocumento { get; set; } = string.Empty;

    [Required(ErrorMessage = "El codigo de activacion es obligatorio.")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "El codigo debe contener 6 digitos.")]
    [Display(Name = "Codigo de activacion")]
    public string CodigoActivacion { get; set; } = string.Empty;
}
