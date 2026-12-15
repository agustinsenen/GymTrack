using GymTrack.API.DTOs.Rutina;

namespace GymTrack.API.Services.Interfaces
{
    // El permiso sobre el alumno lo verifica el controlador con IAlumnoService.VerificarAccesoAsync
    public interface IRutinaService
    {
        // desplazamiento: 0 = esta semana, -1 = la semana pasada, 1 = la que viene...
        Task<RutinaDto> ObtenerSemanaAsync(int alumnoId, int desplazamiento);

        Task<RutinaDto> GuardarAsync(int alumnoId, GuardarRutinaDto dto, int usuarioId);
    }
}
