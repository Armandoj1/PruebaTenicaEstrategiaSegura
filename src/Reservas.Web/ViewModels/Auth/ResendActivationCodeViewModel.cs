using System.ComponentModel.DataAnnotations;

namespace Reservas.Web.ViewModels.Auth;

public class ResendActivationCodeViewModel
{
    [Required(ErrorMessage = "La identificacion es obligatoria.")]
    [Display(Name = "Identificacion")]
    public string NumeroDocumento { get; set; } = string.Empty;
}
