using System.ComponentModel.DataAnnotations;

namespace Reservas.Web.ViewModels.Auth;

public class RegisterViewModel
{
    [Required(ErrorMessage = "Selecciona el canal de registro.")]
    public string CanalRegistro { get; set; } = string.Empty;

    [EmailAddress(ErrorMessage = "El correo no es valido.")]
    public string? Email { get; set; }

    [RegularExpression(@"^\d{10}$", ErrorMessage = "El celular debe tener 10 digitos.")]
    public string? Celular { get; set; }

    [Required(ErrorMessage = "La identificacion es obligatoria.")]
    [RegularExpression(@"^\d{1,12}$", ErrorMessage = "La identificacion solo debe contener numeros.")]
    public string NumeroDocumento { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contrasena es obligatoria.")]
    [DataType(DataType.Password)]
    [MinLength(4, ErrorMessage = "La contrasena debe tener al menos 4 digitos.")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Confirma la contrasena.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Password), ErrorMessage = "Las contrasenas no coinciden.")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre completo es obligatorio.")]
    public string NombreCompleto { get; set; } = string.Empty;
}
