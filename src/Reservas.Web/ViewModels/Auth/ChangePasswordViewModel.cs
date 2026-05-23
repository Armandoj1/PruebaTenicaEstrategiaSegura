using System.ComponentModel.DataAnnotations;

namespace Reservas.Web.ViewModels.Auth;

public class ChangePasswordViewModel
{
    [Required(ErrorMessage = "La identificacion es obligatoria.")]
    [Display(Name = "Identificacion")]
    public string NumeroDocumento { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contrasena actual es obligatoria.")]
    [DataType(DataType.Password)]
    [Display(Name = "Contrasena actual")]
    public string CurrentPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "La nueva contrasena es obligatoria.")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contrasena")]
    public string NewPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la nueva contrasena.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirmar nueva contrasena")]
    [Compare(nameof(NewPassword), ErrorMessage = "Las contrasenas no coinciden.")]
    public string ConfirmPassword { get; set; } = string.Empty;
}
