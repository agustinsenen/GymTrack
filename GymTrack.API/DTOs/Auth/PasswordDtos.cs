using System.ComponentModel.DataAnnotations;

namespace GymTrack.API.DTOs.Auth
{
    // El propio usuario cambia su contraseña
    public class CambiarPasswordDto
    {
        [Required]
        public string PasswordActual { get; set; } = string.Empty;

        [Required]
        [MinLength(6, ErrorMessage = "La contraseña nueva debe tener al menos 6 caracteres.")]
        public string PasswordNueva { get; set; } = string.Empty;
    }

    // Respuesta al restablecer la contraseña de otra persona: se muestra una sola vez
    public class RestablecerPasswordRespuestaDto
    {
        public string PasswordTemporal { get; set; } = string.Empty;
    }
}
