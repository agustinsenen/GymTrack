using GymTrack.App.Models;

namespace GymTrack.App.Services;

// Alumnos, pagos de cuota y los números del panel
public class AlumnosService
{
    private readonly ApiClient _api;

    public AlumnosService(ApiClient api)
    {
        _api = api;
    }

    public Task<(ResumenDto? Datos, string? Error)> ResumenAsync()
        => _api.GetAsync<ResumenDto>("api/resumen");

    // incluirInactivos = true trae también a los dados de baja (la lista trae el campo Activo)
    public Task<(List<AlumnoDto>? Datos, string? Error)> ListarAsync(string? buscar = null, bool incluirInactivos = false)
    {
        var url = $"api/alumnos?incluirInactivos={(incluirInactivos ? "true" : "false")}";

        if (!string.IsNullOrWhiteSpace(buscar))
        {
            url += $"&buscar={Uri.EscapeDataString(buscar.Trim())}";
        }

        return _api.GetAsync<List<AlumnoDto>>(url);
    }

    public Task<(AlumnoDto? Datos, string? Error)> ObtenerAsync(int id)
        => _api.GetAsync<AlumnoDto>($"api/alumnos/{id}");

    // Los datos del alumno que está logueado
    public Task<(AlumnoDto? Datos, string? Error)> ObtenerPropioAsync()
        => _api.GetAsync<AlumnoDto>("api/alumnos/yo");

    public Task<(AlumnoDto? Datos, string? Error)> CrearAsync(GuardarAlumnoDto dto)
        => _api.PostAsync<GuardarAlumnoDto, AlumnoDto>("api/alumnos", dto);

    public Task<(AlumnoDto? Datos, string? Error)> ActualizarAsync(int id, GuardarAlumnoDto dto)
        => _api.PutAsync<GuardarAlumnoDto, AlumnoDto>($"api/alumnos/{id}", dto);

    public Task<string?> DarDeBajaAsync(int id)
        => _api.DeleteAsync($"api/alumnos/{id}");

    public Task<string?> ReactivarAsync(int id)
        => _api.PutSinRespuestaAsync($"api/alumnos/{id}/reactivar");

    // Devuelve la contraseña temporal (el DNI) para pasársela al alumno
    public Task<(RestablecerPasswordRespuestaDto? Datos, string? Error)> RestablecerPasswordAsync(int id)
        => _api.PutAsync<object, RestablecerPasswordRespuestaDto>($"api/alumnos/{id}/restablecer-password", new { });

    public Task<(AlumnoDto? Datos, string? Error)> ReasignarProfesorAsync(int id, int profesorId)
        => _api.PutAsync<ReasignarProfesorDto, AlumnoDto>(
            $"api/alumnos/{id}/profesor",
            new ReasignarProfesorDto { ProfesorId = profesorId });

    // alumnoId = null -> pagos del alumno logueado
    public Task<(List<PagoCuotaDto>? Datos, string? Error)> PagosAsync(int? alumnoId = null)
        => _api.GetAsync<List<PagoCuotaDto>>(
            alumnoId.HasValue ? $"api/alumnos/{alumnoId}/pagos" : "api/alumnos/yo/pagos");

    public Task<(PagoCuotaDto? Datos, string? Error)> RegistrarPagoAsync(int alumnoId, RegistrarPagoDto dto)
        => _api.PostAsync<RegistrarPagoDto, PagoCuotaDto>($"api/alumnos/{alumnoId}/pagos", dto);
}
