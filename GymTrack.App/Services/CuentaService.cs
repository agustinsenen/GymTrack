using GymTrack.App.Models;

namespace GymTrack.App.Services;

// Lo que cada usuario hace con su propia cuenta (hoy: cambiar su contraseña)
public class CuentaService
{
    private readonly ApiClient _api;
    private readonly AuthService _auth;

    public CuentaService(ApiClient api, AuthService auth)
    {
        _api = api;
        _auth = auth;
    }

    // Devuelve null si salió bien, o el mensaje de error
    public async Task<string?> CambiarPasswordAsync(string actual, string nueva)
    {
        var error = await _api.PutSinRespuestaAsync("api/auth/cambiar-password",
            new CambiarPasswordDto { PasswordActual = actual, PasswordNueva = nueva });

        if (error == null)
        {
            await _auth.PasswordCambiadaAsync();
        }

        return error;
    }
}
