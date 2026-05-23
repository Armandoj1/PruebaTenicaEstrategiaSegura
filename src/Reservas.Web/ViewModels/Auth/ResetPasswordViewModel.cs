using System.ComponentModel.DataAnnotations;

namespace Reservas.Web.ViewModels.Auth;

public class ResetPasswordViewModel
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public string Token { get; set; } = string.Empty;

    [Required(ErrorMessage = "La identificacion es obligatoria.")]
    [Display(Name = "Identificacion")]
    public string NumeroDocumento { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contrasena es obligatoria.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contrasena")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la nueva contrasena.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar contrasena")]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contrasenas no coinciden.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
