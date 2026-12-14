using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ArtNails.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Negocio> Negocio => Set<Negocio>();
    public DbSet<Categoria> Categorias => Set<Categoria>();
    public DbSet<Servicio> Servicios => Set<Servicio>();
    public DbSet<Empleada> Empleadas => Set<Empleada>();
    public DbSet<HorarioEmpleada> Horarios => Set<HorarioEmpleada>();
    public DbSet<Bloqueo> Bloqueos => Set<Bloqueo>();
    public DbSet<Cita> Citas => Set<Cita>();
    public DbSet<FotoGaleria> Fotos => Set<FotoGaleria>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        b.Entity<Servicio>().Property(s => s.Precio).HasPrecision(12, 2);
        b.Entity<Cita>().Property(c => c.Precio).HasPrecision(12, 2);

        b.Entity<Servicio>()
            .HasOne(s => s.Categoria).WithMany(c => c.Servicios)
            .HasForeignKey(s => s.CategoriaId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<Empleada>()
            .HasMany(e => e.Servicios).WithMany(s => s.Empleadas)
            .UsingEntity(j => j.ToTable("EmpleadaServicio"));

        b.Entity<Empleada>()
            .HasOne(e => e.Usuario).WithMany()
            .HasForeignKey(e => e.UsuarioId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Empleada>().HasIndex(e => e.UsuarioId).IsUnique().HasFilter("[UsuarioId] IS NOT NULL");

        b.Entity<Cita>(c =>
        {
            c.HasOne(x => x.Cliente).WithMany().HasForeignKey(x => x.ClienteId).OnDelete(DeleteBehavior.Restrict);
            c.HasOne(x => x.Empleada).WithMany().HasForeignKey(x => x.EmpleadaId).OnDelete(DeleteBehavior.Restrict);
            c.HasOne(x => x.Servicio).WithMany().HasForeignKey(x => x.ServicioId).OnDelete(DeleteBehavior.Restrict);
            c.HasIndex(x => new { x.EmpleadaId, x.Inicio });
            c.HasIndex(x => new { x.ClienteId, x.Inicio });
            c.Ignore(x => x.OcupaHorario);
        });

        b.Entity<Bloqueo>().HasIndex(x => new { x.EmpleadaId, x.Inicio });
        b.Entity<HorarioEmpleada>().HasIndex(x => new { x.EmpleadaId, x.Dia });
    }
}
