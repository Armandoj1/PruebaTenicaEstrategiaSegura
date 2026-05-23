using Reservas.Application.Models;

namespace Reservas.Application.Contracts;

public interface IAuthWorkflowService
{
    Task<AuthLoginResultDto> IniciarSesionAsync(AuthLoginRequestDto solicitud);
    Task<AuthOperationResultDto> RegistrarAsync(AuthRegisterRequestDto solicitud);
    Task<AuthOperationResultDto> ActivarCuentaAsync(AuthActivationRequestDto solicitud);
    Task<AuthOperationResultDto> ReenviarCodigoAsync(string numeroDocumento);
    Task<AuthOperationResultDto> RecuperarContrasenaAsync(AuthForgotPasswordRequestDto solicitud);
    Task<AuthOperationResultDto> RestablecerContrasenaAsync(AuthResetPasswordRequestDto solicitud);
    Task<AuthOperationResultDto> RegistrarCambioVisualAsync(AuthChangePasswordRequestDto solicitud);
}
