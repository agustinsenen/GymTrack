using GymTrack.App.Models;

namespace GymTrack.App.Services;

public class RutinasService
{
    private readonly ApiClient _api;

    public RutinasService(ApiClient api)
    {
        _api = api;
    }

    // alumnoId = null -> la rutina del alumno logueado
    // semana: 0 = esta semana, -1 = la pasada, 1 = la que viene...
    public Task<(RutinaDto? Datos, string? Error)> ObtenerAsync(int? alumnoId = null, int semana = 0)
        => _api.GetAsync<RutinaDto>(
            (alumnoId.HasValue ? $"api/alumnos/{alumnoId}/rutina" : "api/alumnos/yo/rutina") + $"?semana={semana}");

    // Crea o reemplaza la rutina del alumno (profesor / administrador)
    public Task<(RutinaDto? Datos, string? Error)> GuardarAsync(int alumnoId, GuardarRutinaDto dto)
        => _api.PutAsync<GuardarRutinaDto, RutinaDto>($"api/alumnos/{alumnoId}/rutina", dto);
}
