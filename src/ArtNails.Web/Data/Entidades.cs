using System.ComponentModel.DataAnnotations;

namespace ArtNails.Web.Data;

public static class Roles
{
    public const string Admin = "Admin";
    public const string Empleada = "Empleada";
    public const string Cliente = "Cliente";
}

/// <summary>Datos del salón. Hay una sola fila; se edita desde Admin → Configuración.</summary>
public class Negocio
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = "Art Nails";

    [MaxLength(160)]
    public string? Eslogan { get; set; }

    [MaxLength(30)]
    public string? Telefono { get; set; }

    [MaxLength(30)]
    public string? WhatsApp { get; set; }

    [MaxLength(120), EmailAddress]
    public string? Email { get; set; }

    [MaxLength(200)]
    public string? Direccion { get; set; }

    [MaxLength(80)]
    public string? Instagram { get; set; }

    /// <summary>Símbolo usado para mostrar precios (₡, $, €...).</summary>
    [Required, MaxLength(5)]
    public string Moneda { get; set; } = "$";

    /// <summary>Cada cuántos minutos se ofrecen horas de inicio (ej. 15 → 10:00, 10:15...).</summary>
    [Range(5, 120)]
    public int IntervaloMinutos { get; set; } = 15;

    /// <summary>Tiempo mínimo entre "ahora" y la cita para poder reservar.</summary>
    [Range(0, 10080)]
    public int AnticipacionMinimaMinutos { get; set; } = 60;

    /// <summary>Cuántos días hacia adelante se puede reservar.</summary>
    [Range(1, 365)]
    public int DiasMaximosReserva { get; set; } = 60;

    /// <summary>Horas mínimas antes de la cita para que el cliente pueda cancelar.</summary>
    [Range(0, 168)]
    public int HorasMinimasCancelacion { get; set; } = 12;
}

public class Categoria
{
    public int Id { get; set; }

    [Required, MaxLength(60)]
    public string Nombre { get; set; } = "";

    [MaxLength(300)]
    public string? Descripcion { get; set; }

    public int Orden { get; set; }
    public bool Activa { get; set; } = true;

    public List<Servicio> Servicios { get; set; } = [];
}

public class Servicio
{
    public int Id { get; set; }

    public int CategoriaId { get; set; }
    public Categoria? Categoria { get; set; }

    [Required, MaxLength(100)]
    public string Nombre { get; set; } = "";

    [MaxLength(400)]
    public string? Descripcion { get; set; }

    [Range(5, 600)]
    public int DuracionMinutos { get; set; } = 60;

    [Range(0, 10_000_000)]
    public decimal Precio { get; set; }

    public int Orden { get; set; }
    public bool Activo { get; set; } = true;

    public List<Empleada> Empleadas { get; set; } = [];
}

public class Empleada
{
    public int Id { get; set; }

    [Required, MaxLength(80)]
    public string Nombre { get; set; } = "";

    [MaxLength(400)]
    public string? Descripcion { get; set; }

    /// <summary>Ruta relativa dentro de wwwroot (ej. uploads/empleadas/x.jpg).</summary>
    [MaxLength(200)]
    public string? Foto { get; set; }

    public bool Activa { get; set; } = true;
    public int Orden { get; set; }

    /// <summary>Cuenta de acceso opcional para que la empleada vea su agenda.</summary>
    public string? UsuarioId { get; set; }
    public ApplicationUser? Usuario { get; set; }

    public List<Servicio> Servicios { get; set; } = [];
    public List<HorarioEmpleada> Horarios { get; set; } = [];
    public List<Bloqueo> Bloqueos { get; set; } = [];
}

/// <summary>Turno de trabajo semanal. Puede haber varios por día (ej. mañana y tarde).</summary>
public class HorarioEmpleada
{
    public int Id { get; set; }
    public int EmpleadaId { get; set; }
    public Empleada? Empleada { get; set; }

    public DayOfWeek Dia { get; set; }
    public TimeOnly Inicio { get; set; }
    public TimeOnly Fin { get; set; }
}

/// <summary>Periodo en que la empleada no atiende (vacaciones, almuerzo, permiso...).</summary>
public class Bloqueo
{
    public int Id { get; set; }
    public int EmpleadaId { get; set; }
    public Empleada? Empleada { get; set; }

    public DateTime Inicio { get; set; }
    public DateTime Fin { get; set; }

    [MaxLength(120)]
    public string? Motivo { get; set; }
}

public enum EstadoCita
{
    Confirmada = 0,
    Completada = 1,
    Cancelada = 2,
    NoAsistio = 3,
}

public class Cita
{
    public int Id { get; set; }

    [Required]
    public string ClienteId { get; set; } = "";
    public ApplicationUser? Cliente { get; set; }

    public int EmpleadaId { get; set; }
    public Empleada? Empleada { get; set; }

    public int ServicioId { get; set; }
    public Servicio? Servicio { get; set; }

    public DateTime Inicio { get; set; }
    public DateTime Fin { get; set; }

    /// <summary>Precio al momento de reservar (si luego cambia el precio del servicio, la cita conserva el suyo).</summary>
    public decimal Precio { get; set; }

    public EstadoCita Estado { get; set; } = EstadoCita.Confirmada;

    [MaxLength(500)]
    public string? Notas { get; set; }

    public DateTime CreadaEn { get; set; } = DateTime.Now;
    public DateTime? CanceladaEn { get; set; }

    /// <summary>Las citas canceladas no ocupan horario.</summary>
    public bool OcupaHorario => Estado != EstadoCita.Cancelada;
}

public class FotoGaleria
{
    public int Id { get; set; }

    [MaxLength(100)]
    public string? Titulo { get; set; }

    [MaxLength(300)]
    public string? Descripcion { get; set; }

    [Required, MaxLength(200)]
    public string Archivo { get; set; } = "";

    public int Orden { get; set; }
    public DateTime CreadaEn { get; set; } = DateTime.Now;
}
