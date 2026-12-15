namespace GymTrack.API.Helpers
{
    // Fecha y hora de Argentina, sin importar el huso horario del servidor
    // (el hosting puede estar en otro país). Usar siempre esto en vez de DateTime.Now.
    public static class FechaHelper
    {
        private static readonly TimeZoneInfo ZonaArgentina = ObtenerZona();

        private static TimeZoneInfo ObtenerZona()
        {
            try
            {
                // Nombre de la zona en Windows (MonsterASP corre en Windows)
                return TimeZoneInfo.FindSystemTimeZoneById("Argentina Standard Time");
            }
            catch (TimeZoneNotFoundException)
            {
                // Nombre de la zona en Linux/Mac
                return TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
            }
        }

        public static DateTime Ahora =>
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaArgentina);

        public static DateTime Hoy => Ahora.Date;

        // Día de la semana de hoy en Argentina: 1 = lunes ... 7 = domingo
        public static int DiaSemanaHoy
        {
            get
            {
                var dia = (int)Ahora.DayOfWeek;
                return dia == 0 ? 7 : dia;
            }
        }

        // Fecha, en la semana actual (de lunes a domingo), del día indicado (1 = lunes ... 7 = domingo)
        public static DateTime FechaDeDiaSemana(int diaSemana) =>
            Hoy.AddDays(diaSemana - DiaSemanaHoy);

        // Lunes de la semana de la fecha indicada
        public static DateTime LunesDe(DateTime fecha)
        {
            var dia = (int)fecha.DayOfWeek;
            dia = dia == 0 ? 7 : dia;

            return fecha.Date.AddDays(1 - dia);
        }

        // Lunes de la semana actual en Argentina
        public static DateTime LunesDeEstaSemana => LunesDe(Hoy);

        // Qué semana de la rutina (1..cantidad) le toca a la semana que empieza en "lunes".
        // Si la rutina es más corta que el tiempo transcurrido, vuelve a empezar (se repite).
        public static int SemanaDelPlan(DateTime fechaInicio, int cantidadSemanas, DateTime lunes)
        {
            var total = Math.Max(1, cantidadSemanas);
            var transcurridas = (int)((lunes - LunesDe(fechaInicio)).TotalDays / 7);

            if (transcurridas < 0)
            {
                transcurridas = 0;
            }

            return transcurridas % total + 1;
        }

        // Convierte una fecha recibida (ej.: "2026-11-06T22:27:28Z" en UTC)
        // al día correspondiente en Argentina
        public static DateTime ADiaArgentina(DateTime fecha) =>
            fecha.Kind == DateTimeKind.Utc
                ? TimeZoneInfo.ConvertTimeFromUtc(fecha, ZonaArgentina).Date
                : fecha.Date;
    }
}
