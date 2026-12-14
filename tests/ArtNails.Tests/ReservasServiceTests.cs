using ArtNails.Web.Data;
using ArtNails.Web.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace ArtNails.Tests;

/// <summary>Pruebas del servicio de reservas contra una base SQLite en memoria.</summary>
public sealed class ReservasServiceTests : IDisposable
{
    // "Ahora" fijo: lunes 4 de marzo de 2030, 08:00.
    private static readonly DateTime Ahora = new(2030, 3, 4, 8, 0, 0);
    private static readonly DateOnly Hoy = DateOnly.FromDateTime(Ahora);
    private static DateTime Hoy_(int h, int m = 0) => Hoy.ToDateTime(new TimeOnly(h, m));

    private readonly SqliteConnection conexion = new("DataSource=:memory:");
    private readonly Fabrica fabrica;
    private readonly ReservasService servicio;
    private int idServicio, idIrene, idValeria;

    public ReservasServiceTests()
    {
        conexion.Open();
        fabrica = new Fabrica(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlite(conexion).Options);
        servicio = new ReservasService(fabrica, new RelojFijo(Ahora));
        Sembrar();
    }

    private void Sembrar()
    {
        using var db = fabrica.CreateDbContext();
        db.Database.EnsureCreated();
        db.Negocio.Add(new Negocio { IntervaloMinutos = 30, AnticipacionMinimaMinutos = 60, DiasMaximosReserva = 30, HorasMinimasCancelacion = 12 });
        var cat = new Categoria { Nombre = "Manos" };
        var gel = new Servicio { Nombre = "Gel", DuracionMinutos = 60, Precio = 20, Categoria = cat };
        db.Servicios.Add(gel);

        Empleada Crear(string nombre) => new()
        {
            Nombre = nombre,
            Servicios = [gel],
            Horarios = [.. Enum.GetValues<DayOfWeek>().Select(d => new HorarioEmpleada { Dia = d, Inicio = new(10, 0), Fin = new(13, 0) })],
        };
        var irene = Crear("Irene");
        var valeria = Crear("Valeria");
        db.Empleadas.AddRange(irene, valeria);

        db.Users.AddRange(
            new ApplicationUser { Id = "ana", UserName = "ana@x.com", Email = "ana@x.com", Nombre = "Ana" },
            new ApplicationUser { Id = "bea", UserName = "bea@x.com", Email = "bea@x.com", Nombre = "Bea" });
        db.SaveChanges();
        (idServicio, idIrene, idValeria) = (gel.Id, irene.Id, valeria.Id);
    }

    [Fact]
    public async Task Reserva_una_hora_libre()
    {
        var r = await servicio.ReservarAsync("ana", idServicio, idIrene, Hoy_(10));

        Assert.True(r.Ok, r.Mensaje);
        await using var db = fabrica.CreateDbContext();
        var cita = await db.Citas.SingleAsync();
        Assert.Equal(Hoy_(11), cita.Fin);
        Assert.Equal(20, cita.Precio);
    }

    [Fact]
    public async Task No_permite_reservar_dos_veces_la_misma_hora_con_la_misma_empleada()
    {
        await servicio.ReservarAsync("ana", idServicio, idIrene, Hoy_(10));
        var segunda = await servicio.ReservarAsync("bea", idServicio, idIrene, Hoy_(10, 30));

        Assert.False(segunda.Ok);
    }

    [Fact]
    public async Task Sin_preferencia_asigna_a_la_empleada_libre()
    {
        await servicio.ReservarAsync("ana", idServicio, idIrene, Hoy_(10));
        var r = await servicio.ReservarAsync("bea", idServicio, null, Hoy_(10));

        Assert.True(r.Ok, r.Mensaje);
        await using var db = fabrica.CreateDbContext();
        Assert.Equal(idValeria, (await db.Citas.FindAsync(r.CitaId))!.EmpleadaId);
    }

    [Fact]
    public async Task Las_horas_disponibles_quitan_las_ocupadas_y_las_demasiado_proximas()
    {
        await servicio.ReservarAsync("ana", idServicio, idIrene, Hoy_(11));

        var horas = await servicio.HorasDisponiblesAsync(idServicio, idIrene, Hoy);

        Assert.Equal([Hoy_(10), Hoy_(12)], horas.Select(h => h.Inicio));
    }

    [Fact]
    public async Task No_ofrece_horas_en_el_pasado_ni_fuera_del_rango_permitido()
    {
        Assert.Empty(await servicio.HorasDisponiblesAsync(idServicio, null, Hoy.AddDays(-1)));
        Assert.Empty(await servicio.HorasDisponiblesAsync(idServicio, null, Hoy.AddDays(31)));
        Assert.NotEmpty(await servicio.HorasDisponiblesAsync(idServicio, null, Hoy.AddDays(30)));
    }

    [Fact]
    public async Task Un_cliente_no_puede_tener_dos_citas_cruzadas()
    {
        await servicio.ReservarAsync("ana", idServicio, idIrene, Hoy_(10));
        var r = await servicio.ReservarAsync("ana", idServicio, idValeria, Hoy_(10, 30));

        Assert.False(r.Ok);
    }

    [Fact]
    public async Task El_cliente_no_puede_cancelar_tarde_ni_citas_ajenas()
    {
        var hoy = await servicio.ReservarAsync("ana", idServicio, idIrene, Hoy_(10));
        var manana = await servicio.ReservarAsync("ana", idServicio, idIrene, Hoy_(10).AddDays(1));

        Assert.False((await servicio.CancelarComoClienteAsync(hoy.CitaId!.Value, "ana")).Ok);      // faltan menos de 12 h
        Assert.False((await servicio.CancelarComoClienteAsync(manana.CitaId!.Value, "bea")).Ok);   // no es suya
        Assert.True((await servicio.CancelarComoClienteAsync(manana.CitaId!.Value, "ana")).Ok);
    }

    [Fact]
    public async Task Una_cita_cancelada_libera_el_horario()
    {
        var manana = Hoy_(10).AddDays(1);
        var r = await servicio.ReservarAsync("ana", idServicio, idIrene, manana);
        await servicio.CancelarComoClienteAsync(r.CitaId!.Value, "ana");

        var otra = await servicio.ReservarAsync("bea", idServicio, idIrene, manana);
        Assert.True(otra.Ok, otra.Mensaje);
    }

    [Fact]
    public async Task Los_bloqueos_quitan_disponibilidad()
    {
        await using (var db = fabrica.CreateDbContext())
        {
            db.Bloqueos.Add(new Bloqueo { EmpleadaId = idIrene, Inicio = Hoy_(10), Fin = Hoy_(13), Motivo = "Permiso" });
            await db.SaveChangesAsync();
        }

        Assert.Empty(await servicio.HorasDisponiblesAsync(idServicio, idIrene, Hoy));
        Assert.False((await servicio.ReservarAsync("ana", idServicio, idIrene, Hoy_(10))).Ok);
    }

    [Fact]
    public async Task Empleada_solo_puede_cambiar_sus_propias_citas()
    {
        var r = await servicio.ReservarAsync("ana", idServicio, idIrene, Hoy_(10));

        Assert.False((await servicio.CambiarEstadoAsync(r.CitaId!.Value, EstadoCita.Completada, soloEmpleadaId: idValeria)).Ok);
        Assert.True((await servicio.CambiarEstadoAsync(r.CitaId!.Value, EstadoCita.Completada, soloEmpleadaId: idIrene)).Ok);
    }

    public void Dispose() => conexion.Dispose();

    private sealed class Fabrica(DbContextOptions<ApplicationDbContext> opciones) : IDbContextFactory<ApplicationDbContext>
    {
        public ApplicationDbContext CreateDbContext() => new(opciones);
    }

    private sealed class RelojFijo(DateTime ahora) : TimeProvider
    {
        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
        public override DateTimeOffset GetUtcNow() => new(ahora, TimeSpan.Zero);
    }
}
