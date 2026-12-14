namespace ArtNails.Web.Services;

public readonly record struct Intervalo(DateTime Inicio, DateTime Fin)
{
    public bool SeSolapaCon(Intervalo otro) => Inicio < otro.Fin && otro.Inicio < Fin;
}

/// <summary>Cálculo puro (sin base de datos) de las horas de inicio libres para una empleada en un día.</summary>
public static class Disponibilidad
{
    /// <param name="fecha">Día a evaluar.</param>
    /// <param name="duracionMinutos">Duración del servicio.</param>
    /// <param name="intervaloMinutos">Separación entre horas de inicio ofrecidas.</param>
    /// <param name="turnos">Turnos de trabajo de ese día.</param>
    /// <param name="ocupados">Citas y bloqueos existentes.</param>
    /// <param name="inicioMinimo">No se ofrecen horas anteriores a este momento (ahora + anticipación mínima).</param>
    public static List<DateTime> CalcularHorasLibres(
        DateOnly fecha,
        int duracionMinutos,
        int intervaloMinutos,
        IEnumerable<(TimeOnly Inicio, TimeOnly Fin)> turnos,
        IEnumerable<Intervalo> ocupados,
        DateTime inicioMinimo)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(duracionMinutos, 0);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(intervaloMinutos, 0);

        var listaOcupados = ocupados.ToList();
        var libres = new SortedSet<DateTime>();
        var duracion = TimeSpan.FromMinutes(duracionMinutos);
        var paso = TimeSpan.FromMinutes(intervaloMinutos);

        foreach (var (inicioTurno, finTurno) in turnos)
        {
            if (finTurno <= inicioTurno) continue; // turno inválido

            var hora = fecha.ToDateTime(inicioTurno);
            var limite = fecha.ToDateTime(finTurno);

            while (hora + duracion <= limite)
            {
                var candidato = new Intervalo(hora, hora + duracion);
                if (hora >= inicioMinimo && !listaOcupados.Any(o => o.SeSolapaCon(candidato)))
                    libres.Add(hora);
                hora += paso;
            }
        }

        return [.. libres];
    }
}
