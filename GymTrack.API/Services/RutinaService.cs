using Microsoft.EntityFrameworkCore;
using GymTrack.API.Data;
using GymTrack.API.DTOs.Rutina;
using GymTrack.API.Exceptions;
using GymTrack.API.Helpers;
using GymTrack.API.Models;
using GymTrack.API.Services.Interfaces;

namespace GymTrack.API.Services
{
    public class RutinaService : IRutinaService
    {
        private static readonly string[] NombresDias =
            { "", "Lunes", "Martes", "Miércoles", "Jueves", "Viernes", "Sábado", "Domingo" };

        private readonly AppDbContext _context;
        private readonly IAuditoriaService _auditoria;

        public RutinaService(AppDbContext context, IAuditoriaService auditoria)
        {
            _context = context;
            _auditoria = auditoria;
        }

        // Rutina de una semana cualquiera: 0 = esta semana, -1 = la pasada, 1 = la que viene
        public async Task<RutinaDto> ObtenerSemanaAsync(int alumnoId, int desplazamiento)
        {
            if (desplazamiento < -52 || desplazamiento > 52)
            {
                throw new ReglaDeNegocioException("La semana pedida está fuera de rango.");
            }

            var hoy = FechaHelper.Hoy;
            var lunes = FechaHelper.LunesDeEstaSemana.AddDays(7 * desplazamiento);

            var rutinas = await _context.Rutinas
                .Where(r => r.AlumnoId == alumnoId)
                .Select(r => new
                {
                    r.Id,
                    r.FechaCreacion,
                    r.FechaInicio,
                    r.CantidadSemanas,
                    ProfesorNombre = r.Profesor!.Nombre
                })
                .ToListAsync();

            if (rutinas.Count == 0)
            {
                throw new NoEncontradoException("El alumno no tiene una rutina asignada.");
            }

            var respuesta = new RutinaDto
            {
                AlumnoId = alumnoId,
                SemanaDesde = lunes,
                SemanaHasta = lunes.AddDays(6),
                Desplazamiento = desplazamiento
            };

            // La rutina de esa semana es la última que ya había empezado (las anteriores quedan como historial)
            var rutina = rutinas
                .Where(r => FechaHelper.LunesDe(r.FechaInicio) <= lunes)
                .OrderByDescending(r => FechaHelper.LunesDe(r.FechaInicio))
                .ThenByDescending(r => r.Id)
                .FirstOrDefault();

            if (rutina == null)
            {
                // Esa semana el alumno todavía no tenía rutina: se devuelve vacía
                return respuesta;
            }

            var semana = FechaHelper.SemanaDelPlan(rutina.FechaInicio, rutina.CantidadSemanas, lunes);

            respuesta.Id = rutina.Id;
            respuesta.FechaCreacion = rutina.FechaCreacion;
            respuesta.ProfesorNombre = rutina.ProfesorNombre;
            respuesta.NumeroSemana = semana;
            respuesta.TotalSemanas = Math.Max(1, rutina.CantidadSemanas);

            var items = await _context.RutinaEjercicios
                .Where(re => re.RutinaId == rutina.Id && re.Semana == semana)
                .Select(re => new RutinaItemDto
                {
                    Id = re.Id,
                    EjercicioId = re.EjercicioId,
                    EjercicioNombre = re.Ejercicio!.Nombre,
                    GrupoMuscular = re.Ejercicio.GrupoMuscular!.Nombre,
                    Descripcion = re.Ejercicio.Descripcion,
                    FotoUrl = re.Ejercicio.FotoUrl,
                    VideoUrl = re.Ejercicio.VideoUrl,
                    DiaSemana = re.DiaSemana,
                    Series = re.Series,
                    Repeticiones = re.Repeticiones,
                    KgObjetivo = re.KgObjetivo,
                    Orden = re.Orden
                })
                .ToListAsync();

            // Pesos que cargó el alumno en estos ejercicios
            var ejercicioIds = items.Select(i => i.EjercicioId).Distinct().ToList();

            var registros = await _context.HistorialProgresos
                .Where(h => h.AlumnoId == alumnoId && ejercicioIds.Contains(h.EjercicioId))
                .Select(h => new { h.EjercicioId, h.Fecha, h.PesoKg, h.Realizado })
                .ToListAsync();

            foreach (var item in items)
            {
                var delEjercicio = registros.Where(r => r.EjercicioId == item.EjercicioId).ToList();

                item.UltimoPesoKg = delEjercicio
                    .OrderByDescending(r => r.Fecha)
                    .Select(r => (decimal?)r.PesoKg)
                    .FirstOrDefault();

                // Lo que cargó en el día que le corresponde a este ejercicio dentro de la semana que se mira
                var dia = lunes.AddDays(item.DiaSemana - 1);
                var diaSiguiente = dia.AddDays(1);

                var delDia = delEjercicio
                    .Where(r => r.Fecha >= dia && r.Fecha < diaSiguiente)
                    .OrderByDescending(r => r.Fecha)
                    .FirstOrDefault();

                item.PesoRegistradoKg = delDia?.PesoKg;

                // Los días que todavía no llegaron nunca cuentan como realizados
                item.RealizadoHoy = dia <= hoy && delDia != null && delDia.Realizado;
            }

            respuesta.Dias = items
                .GroupBy(i => i.DiaSemana)
                .OrderBy(g => g.Key)
                .Select(g => new RutinaDiaDto
                {
                    DiaSemana = g.Key,
                    NombreDia = NombresDias[g.Key],
                    Fecha = lunes.AddDays(g.Key - 1),
                    Ejercicios = g.OrderBy(i => i.Orden).ToList()
                })
                .ToList();

            return respuesta;
        }

        public async Task<RutinaDto> GuardarAsync(int alumnoId, GuardarRutinaDto dto, int usuarioId)
        {
            var ids = dto.Ejercicios.Select(e => e.EjercicioId).Distinct().ToList();

            var activos = await _context.Ejercicios
                .CountAsync(e => ids.Contains(e.Id) && e.Activo);

            if (activos != ids.Count)
            {
                throw new ReglaDeNegocioException("Uno o más ejercicios no existen o están dados de baja.");
            }

            // Cada semana de la rutina tiene que tener al menos un ejercicio
            if (dto.Ejercicios.Any(e => e.Semana > dto.CantidadSemanas))
            {
                throw new ReglaDeNegocioException("Hay ejercicios cargados en una semana que no existe en la rutina.");
            }

            for (var semana = 1; semana <= dto.CantidadSemanas; semana++)
            {
                if (!dto.Ejercicios.Any(e => e.Semana == semana))
                {
                    throw new ReglaDeNegocioException(
                        $"La semana {semana} no tiene ejercicios. Agregalos o copiá otra semana.");
                }
            }

            // La rutina anterior se desactiva (no se borra): queda como historial
            var anteriores = await _context.Rutinas
                .Where(r => r.AlumnoId == alumnoId && r.Activa)
                .ToListAsync();

            foreach (var anterior in anteriores)
            {
                anterior.Activa = false;
            }

            var rutina = new Rutina
            {
                AlumnoId = alumnoId,
                ProfesorId = usuarioId,
                FechaCreacion = FechaHelper.Ahora,
                // La semana 1 es la semana en la que se arma la rutina
                FechaInicio = FechaHelper.LunesDeEstaSemana,
                CantidadSemanas = dto.CantidadSemanas,
                Activa = true
            };

            // Orden dentro de cada día de cada semana: el que mandan o, si viene 0, el orden de llegada
            foreach (var dia in dto.Ejercicios.GroupBy(e => new { e.Semana, e.DiaSemana }))
            {
                var posicion = 1;

                foreach (var item in dia)
                {
                    rutina.Ejercicios.Add(new RutinaEjercicio
                    {
                        EjercicioId = item.EjercicioId,
                        Semana = item.Semana,
                        DiaSemana = item.DiaSemana,
                        Series = item.Series,
                        Repeticiones = item.Repeticiones,
                        KgObjetivo = item.KgObjetivo,
                        Orden = item.Orden > 0 ? item.Orden : posicion
                    });

                    posicion++;
                }
            }

            _context.Rutinas.Add(rutina);

            // Un solo SaveChanges: desactivar la anterior y crear la nueva van juntos
            await _context.SaveChangesAsync();

            await _auditoria.RegistrarAsync("GUARDAR_RUTINA", "Alumno", alumnoId, usuarioId,
                $"Rutina {rutina.Id} de {rutina.CantidadSemanas} semana(s) con {rutina.Ejercicios.Count} ejercicio(s)");

            return await ObtenerSemanaAsync(alumnoId, 0);
        }
    }
}
