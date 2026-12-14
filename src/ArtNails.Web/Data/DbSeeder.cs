using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ArtNails.Web.Data;

/// <summary>Aplica migraciones y carga datos iniciales la primera vez que arranca la aplicación.</summary>
public static class DbSeeder
{
    public static async Task InicializarAsync(IServiceProvider servicios)
    {
        using var scope = servicios.CreateScope();
        var sp = scope.ServiceProvider;
        var log = sp.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");
        var config = sp.GetRequiredService<IConfiguration>();
        var db = sp.GetRequiredService<ApplicationDbContext>();

        await db.Database.MigrateAsync();

        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var rol in new[] { Roles.Admin, Roles.Empleada, Roles.Cliente })
            if (!await roles.RoleExistsAsync(rol))
                await roles.CreateAsync(new IdentityRole(rol));

        await CrearAdminInicialAsync(sp, config, log);

        if (!await db.Negocio.AnyAsync())
        {
            db.Negocio.Add(new Negocio
            {
                Nombre = "Art Nails",
                Eslogan = "Manos y pies hermosos, con el cuidado que mereces.",
                Telefono = "",
                Direccion = "",
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Categorias.AnyAsync())
        {
            await CargarCatalogoAsync(db);
            log.LogInformation("Catálogo inicial de servicios y empleadas cargado.");
        }
    }

    private static async Task CrearAdminInicialAsync(IServiceProvider sp, IConfiguration config, ILogger log)
    {
        var email = config["AdminInicial:Email"];
        var clave = config["AdminInicial:Clave"];
        var usuarios = sp.GetRequiredService<UserManager<ApplicationUser>>();

        if ((await usuarios.GetUsersInRoleAsync(Roles.Admin)).Count > 0) return;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(clave))
        {
            log.LogWarning("No hay administradores. Configura AdminInicial:Email y AdminInicial:Clave para crear el primero.");
            return;
        }

        var admin = await usuarios.FindByEmailAsync(email);
        if (admin is null)
        {
            admin = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                Nombre = "Administrador",
            };
            var resultado = await usuarios.CreateAsync(admin, clave);
            if (!resultado.Succeeded)
            {
                log.LogError("No se pudo crear el admin inicial: {Errores}", string.Join("; ", resultado.Errors.Select(e => e.Description)));
                return;
            }
        }
        await usuarios.AddToRoleAsync(admin, Roles.Admin);
        log.LogInformation("Administrador inicial creado: {Email}", email);
    }

    private static async Task CargarCatalogoAsync(ApplicationDbContext db)
    {
        // Precios de ejemplo: ajústalos en Admin → Servicios.
        var catalogo = new (string Categoria, string Descripcion, (string Nombre, int Min, decimal Precio)[] Servicios)[]
        {
            ("Manos", "Esmaltados, gel y extensiones.", [
                ("Esmaltado regular", 45, 12), ("Gel Color", 60, 20), ("Multi Flex", 150, 45),
                ("Gel X", 90, 40), ("Uñas moldeadas", 120, 45), ("Mantenimiento acrílico", 90, 30),
                ("Uña extra", 15, 3), ("Remoción de Gel Color", 30, 8), ("Remoción Gel X, Multi Flex o acrílico", 45, 12)]),
            ("Spa Mujer", "Manicure y pedicure con tratamiento spa.", [
                ("Manicure Spa", 60, 20), ("Pedicure Spa", 75, 28), ("Pedicure Spa regular", 60, 22),
                ("Pedicure Spa Gel Color", 90, 32), ("Envoltura adicional", 15, 5)]),
            ("Spa Caballeros", "Cuidado de manos y pies para él.", [
                ("Manicure", 45, 15), ("Pedicure Spa", 60, 25), ("Envoltura adicional", 15, 5)]),
            ("Kids", "Diseños divertidos para los más pequeños.", [
                ("Esmaltado regular", 30, 8), ("Gel Color", 45, 12), ("Manicure Gel Color", 45, 15), ("Pedicure regular", 45, 15)]),
        };

        var servicios = new List<Servicio>();
        var ordenCategoria = 0;
        foreach (var (nombre, descripcion, items) in catalogo)
        {
            var categoria = new Categoria { Nombre = nombre, Descripcion = descripcion, Orden = ordenCategoria++ };
            var orden = 0;
            foreach (var (s, min, precio) in items)
            {
                var servicio = new Servicio { Nombre = s, DuracionMinutos = min, Precio = precio, Orden = orden++, Categoria = categoria };
                categoria.Servicios.Add(servicio);
                servicios.Add(servicio);
            }
            db.Categorias.Add(categoria);
        }

        var ordenEmpleada = 0;
        foreach (var nombre in new[] { "Irene", "Valeria" })
        {
            var empleada = new Empleada
            {
                Nombre = nombre,
                Descripcion = "Especialista en uñas.",
                Orden = ordenEmpleada++,
                Servicios = [.. servicios],
            };
            // Horario del sistema anterior: todos los días de 10:00 a 20:00.
            foreach (var dia in Enum.GetValues<DayOfWeek>())
                empleada.Horarios.Add(new HorarioEmpleada { Dia = dia, Inicio = new TimeOnly(10, 0), Fin = new TimeOnly(20, 0) });
            db.Empleadas.Add(empleada);
        }

        await db.SaveChangesAsync();
    }
}
