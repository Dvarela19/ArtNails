using System.Globalization;
using ArtNails.Web.Data;

namespace ArtNails.Web.Components.Shared;

public static class Formato
{
    public static string Precio(decimal valor, string moneda) =>
        $"{moneda}{valor.ToString(valor % 1 == 0 ? "N0" : "N2", CultureInfo.CurrentCulture)}";

    public static string Duracion(int minutos)
    {
        var h = minutos / 60;
        var m = minutos % 60;
        return (h, m) switch
        {
            (0, _) => $"{m} min",
            (_, 0) => $"{h} h",
            _ => $"{h} h {m} min",
        };
    }

    public static string Hora(DateTime fecha) => fecha.ToString("HH:mm");
    public static string Hora(TimeOnly hora) => hora.ToString("HH:mm");

    public static string FechaLarga(DateTime fecha) => Capitalizar(fecha.ToString("dddd d 'de' MMMM", CultureInfo.CurrentCulture));
    public static string FechaLarga(DateOnly fecha) => FechaLarga(fecha.ToDateTime(TimeOnly.MinValue));
    public static string FechaCorta(DateTime fecha) => fecha.ToString("dd/MM/yyyy");

    public static string NombreDia(DayOfWeek dia) =>
        Capitalizar(CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(dia));

    public static string NombreEstado(EstadoCita estado) => estado switch
    {
        EstadoCita.Confirmada => "Confirmada",
        EstadoCita.Completada => "Completada",
        EstadoCita.Cancelada => "Cancelada",
        EstadoCita.NoAsistio => "No asistió",
        _ => estado.ToString(),
    };

    public static string Iniciales(string? nombre) =>
        string.Concat((nombre ?? "?").Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpper(p[0])));

    /// <summary>Días de la semana empezando en lunes.</summary>
    public static readonly DayOfWeek[] Semana =
        [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday];

    private static string Capitalizar(string s) => s.Length == 0 ? s : char.ToUpper(s[0]) + s[1..];
}
