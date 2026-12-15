using GymTrack.API.DTOs.Auth;

namespace GymTrack.API.Services.Interfaces
{
    public interface IAuthService
    {
        // Devuelve null si las credenciales son incorrectas
        Task<LoginRespuestaDto?> LoginAsync(LoginDto dto);

        // Cada usuario cambia SU contraseña (necesita conocer la actual)
        Task CambiarPasswordAsync(int usuarioId, CambiarPasswordDto dto);
    }
}
