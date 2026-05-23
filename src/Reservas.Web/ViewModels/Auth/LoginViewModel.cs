using System.ComponentModel.DataAnnotations;

namespace Reservas.Web.ViewModels.Auth;

public class LoginViewModel
{
    [Required(ErrorMessage = "La identificacion es obligatoria.")]
    [Display(Name = "Identificacion")]
    public string NumeroDocumento { get; set; } = string.Empty;

    [Required(ErrorMessage = "La clave es obligatoria.")]
    [DataType(DataType.Password)]
    [Display(Name = "Clave")]
    public string Password { get; set; } = string.Empty;

    public bool RememberMe { get; set; }
}
