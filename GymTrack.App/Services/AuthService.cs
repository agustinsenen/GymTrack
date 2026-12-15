using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using GymTrack.App.Models;

namespace GymTrack.App.Services;

public class AuthService
{
    public const string RolAdmin = "Administrador";
    public const string RolProfesor = "Profesor";
    public const string RolAlumno = "Alumno";

    private readonly HttpClient _http;
    private bool _sesionRestaurada;

    public AuthService(HttpClient http)
    {
        _http = http;
    }

    public string? Token { get; private set; }
    public string? Nombre { get; private set; }
    public string? Rol { get; private set; }
    public int UsuarioId { get; private set; }

    // true si le restablecieron la contraseña: tiene que elegir una nueva antes de seguir
    public bool DebeCambiarPassword { get; private set; }

    public bool EstaLogueado => !string.IsNullOrEmpty(Token);
    public bool EsAdmin => Rol == RolAdmin;

    // Se dispara cuando alguien inicia o cierra sesión
    public event Action? SesionCambio;

    // "usuario" puede ser el email o el DNI
    public async Task<(bool Exito, string? Error)> LoginAsync(string usuario, string password)
    {
        try
        {
            var respuesta = await _http.PostAsJsonAsync(
                "api/Auth/login",
                new LoginDto { Usuario = usuario.Trim(), Password = password });

            if (!respuesta.IsSuccessStatusCode)
            {
                return (false, await ApiClient.LeerErrorAsync(respuesta));
            }

            var datos = await respuesta.Content.ReadFromJsonAsync<LoginRespuestaDto>();

            if (datos == null)
            {
                return (false, "Respuesta inválida del servidor.");
            }

            EstablecerSesion(datos.Token, datos.Nombre, datos.Rol, datos.UsuarioId);

            DebeCambiarPassword = datos.DebeCambiarPassword;

            // Si tiene que cambiar la contraseña no se guarda la sesión: hasta que la cambie,
            // al reabrir la app vuelve a pedir el login
            if (!DebeCambiarPassword)
            {
                await GuardarSesionAsync();
            }

            SesionCambio?.Invoke();

            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, $"No se pudo conectar con el servidor. Revisá tu conexión. ({ex.GetType().Name}: {ex.Message})");
        }
    }

    // Guardar la sesión es opcional: si el almacenamiento seguro falla
    // (pasa en algunos emuladores) el login igual debe funcionar
    private async Task GuardarSesionAsync()
    {
        try
        {
            await SecureStorage.Default.SetAsync("token", Token ?? "");
            await SecureStorage.Default.SetAsync("nombre", Nombre ?? "");
            await SecureStorage.Default.SetAsync("rol", Rol ?? "");
            await SecureStorage.Default.SetAsync("usuarioId", UsuarioId.ToString());
        }
        catch (Exception)
        {
            // Sin sesión guardada: al reabrir la app habrá que volver a iniciar sesión
        }
    }

    // Se llama cuando el usuario ya eligió su contraseña nueva
    public async Task PasswordCambiadaAsync()
    {
        DebeCambiarPassword = false;

        await GuardarSesionAsync();

        SesionCambio?.Invoke();
    }

    // Al abrir la app: si quedó un token guardado y no venció, se entra directo
    public async Task RestaurarSesionAsync()
    {
        if (_sesionRestaurada)
        {
            return;
        }

        _sesionRestaurada = true;

        try
        {
            var token = await SecureStorage.Default.GetAsync("token");

            if (string.IsNullOrEmpty(token))
            {
                return;
            }

            var expiracion = ObtenerExpiracion(token);

            if (expiracion == null || expiracion <= DateTime.UtcNow)
            {
                SecureStorage.Default.RemoveAll();
                return;
            }

            var nombre = await SecureStorage.Default.GetAsync("nombre");
            var rol = await SecureStorage.Default.GetAsync("rol");
            var idTexto = await SecureStorage.Default.GetAsync("usuarioId");

            int.TryParse(idTexto, out var usuarioId);

            EstablecerSesion(token, nombre ?? "", rol ?? "", usuarioId);
        }
        catch (Exception)
        {
            // Si el almacenamiento seguro falla, se arranca sin sesión
        }
    }

    public void Logout()
    {
        Token = null;
        Nombre = null;
        Rol = null;
        UsuarioId = 0;
        DebeCambiarPassword = false;

        _http.DefaultRequestHeaders.Authorization = null;
        SecureStorage.Default.RemoveAll();

        SesionCambio?.Invoke();
    }

    private void EstablecerSesion(string token, string nombre, string rol, int usuarioId)
    {
        Token = token;
        Nombre = nombre;
        Rol = rol;
        UsuarioId = usuarioId;

        _http.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    // Lee el campo "exp" (expiración) del payload del JWT
    private static DateTime? ObtenerExpiracion(string token)
    {
        try
        {
            var partes = token.Split('.');

            if (partes.Length != 3)
            {
                return null;
            }

            var payload = partes[1].Replace('-', '+').Replace('_', '/');
            payload = payload.PadRight(payload.Length + (4 - payload.Length % 4) % 4, '=');

            var json = Encoding.UTF8.GetString(Convert.FromBase64String(payload));

            using var documento = JsonDocument.Parse(json);

            if (documento.RootElement.TryGetProperty("exp", out var exp))
            {
                return DateTimeOffset.FromUnixTimeSeconds(exp.GetInt64()).UtcDateTime;
            }
        }
        catch (Exception)
        {
        }

        return null;
    }
}
