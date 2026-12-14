using System.Data;
using ArtNails.Web.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ArtNails.Web.Services;

public record Resultado(bool Ok, string Mensaje, int? CitaId = null)
{
    public static Resultado Exito(string mensaje, int? id = null) => new(true, mensaje, id);
    public static Resultado Error(string mensaje) => new(false, mensaje);
}

/// <summary>Una hora de inicio y las empleadas que la tienen libre.</summary>
public record HoraDisponible(DateTime Inicio, IReadOnlyList<int> EmpleadaIds);

public class ReservasService(IDbContextFactory<ApplicationDbContext> dbFactory, TimeProvider reloj)
{
    public DateTime Ahora => reloj.GetLocalNow().DateTime;

    /// <param name="comoPersonal">El personal puede agendar sin anticipación mínima ni límite de días (solo no en el pasado).</param>
    public async Task<List<HoraDisponible>> HorasDisponiblesAsync(int servicioId, int? empleadaId, DateOnly fecha, bool comoPersonal = false)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var negocio = await ObtenerNegocioAsync(db);
        var servicio = await db.Servicios.AsNoTracking().FirstOrDefaultAsync(s => s.Id == servicioId && s.Activo);
        if (servicio is null) return [];
        return await CalcularAsync(db, negocio, servicio, empleadaId, fecha, comoPersonal);
    }

    public async Task<Resultado> ReservarAsync(string clienteId, int servicioId, int? empleadaId, DateTime inicio, string? notas = null, bool comoPersonal = false)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        try
        {
            // Serializable: dos personas reservando la misma hora a la vez no pueden ganar ambas.
            await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var negocio = await ObtenerNegocioAsync(db);
            var servicio = await db.Servicios.FirstOrDefaultAsync(s => s.Id == servicioId && s.Activo);
            if (servicio is null) return Resultado.Error("El servicio ya no está disponible.");

            var horas = await CalcularAsync(db, negocio, servicio, empleadaId, DateOnly.FromDateTime(inicio), comoPersonal);
            var hueco = horas.FirstOrDefault(h => h.Inicio == inicio);
            if (hueco is null)
                return Resultado.Error("Esa hora ya no está disponible. Por favor elige otra.");

            var fin = inicio.AddMinutes(servicio.DuracionMinutos);
            var clienteOcupado = await db.Citas.AnyAsync(c =>
                c.ClienteId == clienteId && c.Estado != EstadoCita.Cancelada && c.Inicio < fin && c.Fin > inicio);
            if (clienteOcupado)
                return Resultado.Error("Ya tienes otra cita que se cruza con ese horario.");

            var empleadaAsignada = empleadaId ?? await EmpleadaConMenosCitasAsync(db, hueco.EmpleadaIds, inicio.Date);

            var cita = new Cita
            {
                ClienteId = clienteId,
                EmpleadaId = empleadaAsignada,
                ServicioId = servicio.Id,
                Inicio = inicio,
                Fin = fin,
                Precio = servicio.Precio,
                Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim(),
                CreadaEn = Ahora,
            };
            db.Citas.Add(cita);
            await db.SaveChangesAsync();
            await tx.CommitAsync();

            return Resultado.Exito("¡Tu cita quedó reservada!", cita.Id);
        }
        catch (Exception ex) when (EsConflictoDeConcurrencia(ex))
        {
            return Resultado.Error("Alguien acaba de reservar esa hora. Por favor elige otra.");
        }
    }

    /// <summary>Cancelación hecha por el propio cliente: respeta la anticipación mínima configurada.</summary>
    public async Task<Resultado> CancelarComoClienteAsync(int citaId, string clienteId)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var cita = await db.Citas.FirstOrDefaultAsync(c => c.Id == citaId && c.ClienteId == clienteId);
        if (cita is null) return Resultado.Error("No encontramos esa cita.");
        if (cita.Estado != EstadoCita.Confirmada) return Resultado.Error("Esta cita ya no se puede cancelar.");

        var negocio = await ObtenerNegocioAsync(db);
        if (cita.Inicio < Ahora.AddHours(negocio.HorasMinimasCancelacion))
            return Resultado.Error($"Solo puedes cancelar con al menos {negocio.HorasMinimasCancelacion} horas de anticipación. Comunícate con el salón.");

        cita.Estado = EstadoCita.Cancelada;
        cita.CanceladaEn = Ahora;
        await db.SaveChangesAsync();
        return Resultado.Exito("Tu cita fue cancelada.");
    }

    /// <summary>Cambio de estado hecho por el personal. Si <paramref name="soloEmpleadaId"/> tiene valor, solo puede tocar sus propias citas.</summary>
    public async Task<Resultado> CambiarEstadoAsync(int citaId, EstadoCita nuevoEstado, int? soloEmpleadaId = null)
    {
        await using var db = await dbFactory.CreateDbContextAsync();
        var cita = await db.Citas.FirstOrDefaultAsync(c => c.Id == citaId);
        if (cita is null || (soloEmpleadaId is not null && cita.EmpleadaId != soloEmpleadaId))
            return Resultado.Error("No encontramos esa cita.");

        if (cita.Estado == EstadoCita.Cancelada && nuevoEstado != EstadoCita.Cancelada)
        {
            // Reactivar una cita cancelada solo si el horario sigue libre.
            var ocupado = await db.Citas.AnyAsync(c => c.Id != cita.Id && c.EmpleadaId == cita.EmpleadaId &&
                c.Estado != EstadoCita.Cancelada && c.Inicio < cita.Fin && c.Fin > cita.Inicio);
            if (ocupado) return Resultado.Error("Ese horario ya fue ocupado por otra cita.");
        }

        cita.Estado = nuevoEstado;
        cita.CanceladaEn = nuevoEstado == EstadoCita.Cancelada ? Ahora : null;
        await db.SaveChangesAsync();
        return Resultado.Exito("Cita actualizada.");
    }

    public static async Task<Negocio> ObtenerNegocioAsync(ApplicationDbContext db) =>
        await db.Negocio.AsNoTracking().OrderBy(n => n.Id).FirstOrDefaultAsync() ?? new Negocio();

    private async Task<List<HoraDisponible>> CalcularAsync(
        ApplicationDbContext db, Negocio negocio, Servicio servicio, int? empleadaId, DateOnly fecha, bool comoPersonal)
    {
        var ahora = Ahora;
        var hoy = DateOnly.FromDateTime(ahora);
        if (fecha < hoy || (!comoPersonal && fecha > hoy.AddDays(negocio.DiasMaximosReserva))) return [];

        var dia = fecha.DayOfWeek;
        var empleadas = await db.Empleadas.AsNoTracking()
            .Where(e => e.Activa && e.Servicios.Any(s => s.Id == servicio.Id))
            .Where(e => empleadaId == null || e.Id == empleadaId)
            .Select(e => new { e.Id, Turnos = e.Horarios.Where(h => h.Dia == dia).Select(h => new { h.Inicio, h.Fin }).ToList() })
            .ToListAsync();
        if (empleadas.Count == 0) return [];

        var ids = empleadas.Select(e => e.Id).ToList();
        var desde = fecha.ToDateTime(TimeOnly.MinValue);
        var hasta = desde.AddDays(1);

        var citas = await db.Citas.AsNoTracking()
            .Where(c => ids.Contains(c.EmpleadaId) && c.Estado != EstadoCita.Cancelada && c.Inicio < hasta && c.Fin > desde)
            .Select(c => new { c.EmpleadaId, c.Inicio, c.Fin })
            .ToListAsync();
        var bloqueos = await db.Bloqueos.AsNoTracking()
            .Where(b => ids.Contains(b.EmpleadaId) && b.Inicio < hasta && b.Fin > desde)
            .Select(b => new { b.EmpleadaId, b.Inicio, b.Fin })
            .ToListAsync();

        var inicioMinimo = comoPersonal ? ahora : ahora.AddMinutes(negocio.AnticipacionMinimaMinutos);
        var resultado = new SortedDictionary<DateTime, List<int>>();

        foreach (var empleada in empleadas)
        {
            var ocupados = citas.Where(c => c.EmpleadaId == empleada.Id).Select(c => new Intervalo(c.Inicio, c.Fin))
                .Concat(bloqueos.Where(b => b.EmpleadaId == empleada.Id).Select(b => new Intervalo(b.Inicio, b.Fin)));

            var libres = Disponibilidad.CalcularHorasLibres(fecha, servicio.DuracionMinutos, negocio.IntervaloMinutos,
                empleada.Turnos.Select(t => (t.Inicio, t.Fin)), ocupados, inicioMinimo);

            foreach (var hora in libres)
            {
                if (!resultado.TryGetValue(hora, out var lista)) resultado[hora] = lista = [];
                lista.Add(empleada.Id);
            }
        }

        return [.. resultado.Select(kv => new HoraDisponible(kv.Key, kv.Value))];
    }

    private static async Task<int> EmpleadaConMenosCitasAsync(ApplicationDbContext db, IReadOnlyList<int> candidatas, DateTime dia)
    {
        var siguiente = dia.AddDays(1);
        var conteo = await db.Citas
            .Where(c => candidatas.Contains(c.EmpleadaId) && c.Estado != EstadoCita.Cancelada && c.Inicio >= dia && c.Inicio < siguiente)
            .GroupBy(c => c.EmpleadaId)
            .Select(g => new { EmpleadaId = g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.EmpleadaId, x => x.Total);
        return candidatas.OrderBy(id => conteo.GetValueOrDefault(id)).ThenBy(id => id).First();
    }

    private static bool EsConflictoDeConcurrencia(Exception ex)
    {
        for (var e = ex; e is not null; e = e.InnerException)
        {
            if (e is SqlException sql && (sql.Number == 1205 || sql.Number == 2627 || sql.Number == 2601)) return true; // deadlock / duplicado
            if (e is DbUpdateConcurrencyException) return true;
        }
        return false;
    }
}
