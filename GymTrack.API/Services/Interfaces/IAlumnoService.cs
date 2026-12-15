using GymTrack.API.DTOs.Alumno;
using GymTrack.API.DTOs.Auth;

namespace GymTrack.API.Services.Interfaces
{
    // usuarioActualId + esAdmin: un profesor solo ve y modifica SUS alumnos,
    // el administrador ve todos
    public interface IAlumnoService
    {
        Task<List<AlumnoDto>> ListarAsync(int usuarioActualId, bool esAdmin, string? buscar, bool incluirInactivos);

        Task<AlumnoDto> ObtenerAsync(int id, int usuarioActualId, bool esAdmin);

        // Para el propio alumno (GET api/alumnos/yo)
        Task<AlumnoDto> ObtenerPropioAsync(int alumnoId);

        Task<AlumnoDto> CrearAsync(CrearAlumnoDto dto, int usuarioActualId, bool esAdmin);

        Task<AlumnoDto> ActualizarAsync(int id, ActualizarAlumnoDto dto, int usuarioActualId, bool esAdmin);

        Task DarDeBajaAsync(int id, int usuarioActualId, bool esAdmin);

        // Vuelve a habilitar a un alumno dado de baja (con su DNI, historial y rutinas intactos)
        Task ReactivarAsync(int id, int usuarioActualId, bool esAdmin);

        // La contraseña pasa a ser el DNI y el alumno tendrá que elegir una nueva al entrar
        Task<RestablecerPasswordRespuestaDto> RestablecerPasswordAsync(int id, int usuarioActualId, bool esAdmin);

        Task<AlumnoDto> ReasignarProfesorAsync(int id, int profesorId, int adminId);

        // Lanza excepción si el alumno no existe o no es del profesor.
        // La usan otros servicios (cuotas, rutinas, progreso).
        Task VerificarAccesoAsync(int alumnoId, int usuarioActualId, bool esAdmin);
    }
}
