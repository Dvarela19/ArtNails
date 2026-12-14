using ArtNails.Web.Services;

namespace ArtNails.Tests;

public class DisponibilidadTests
{
    private static readonly DateOnly Dia = new(2030, 3, 4);
    private static DateTime H(int h, int m = 0) => Dia.ToDateTime(new TimeOnly(h, m));
    private static readonly DateTime SinLimite = DateTime.MinValue;

    [Fact]
    public void Ofrece_horas_cada_intervalo_dentro_del_turno()
    {
        var horas = Disponibilidad.CalcularHorasLibres(Dia, 60, 30,
            [(new TimeOnly(10, 0), new TimeOnly(12, 0))], [], SinLimite);

        Assert.Equal([H(10), H(10, 30), H(11)], horas);
    }

    [Fact]
    public void No_ofrece_horas_que_se_cruzan_con_citas_existentes()
    {
        var horas = Disponibilidad.CalcularHorasLibres(Dia, 60, 30,
            [(new TimeOnly(10, 0), new TimeOnly(13, 0))],
            [new Intervalo(H(11), H(11, 30))], SinLimite);

        // 10:30 y 11:00 chocan con la cita de 11:00-11:30; 10:00 termina justo a las 11:00 (permitido).
        Assert.Equal([H(10), H(11, 30), H(12)], horas);
    }

    [Fact]
    public void Respeta_la_anticipacion_minima()
    {
        var horas = Disponibilidad.CalcularHorasLibres(Dia, 30, 30,
            [(new TimeOnly(10, 0), new TimeOnly(12, 0))], [], inicioMinimo: H(10, 45));

        Assert.Equal([H(11), H(11, 30)], horas);
    }

    [Fact]
    public void Combina_varios_turnos_sin_duplicados()
    {
        var horas = Disponibilidad.CalcularHorasLibres(Dia, 60, 60,
            [(new TimeOnly(9, 0), new TimeOnly(11, 0)), (new TimeOnly(14, 0), new TimeOnly(16, 0)), (new TimeOnly(9, 0), new TimeOnly(10, 0))],
            [], SinLimite);

        Assert.Equal([H(9), H(10), H(14), H(15)], horas);
    }

    [Fact]
    public void Servicio_mas_largo_que_el_turno_no_tiene_horas()
    {
        var horas = Disponibilidad.CalcularHorasLibres(Dia, 150, 15,
            [(new TimeOnly(10, 0), new TimeOnly(12, 0))], [], SinLimite);

        Assert.Empty(horas);
    }

    [Fact]
    public void Ignora_turnos_invalidos()
    {
        var horas = Disponibilidad.CalcularHorasLibres(Dia, 30, 30,
            [(new TimeOnly(12, 0), new TimeOnly(10, 0))], [], SinLimite);

        Assert.Empty(horas);
    }

    [Fact]
    public void Un_bloqueo_de_todo_el_dia_elimina_todas_las_horas()
    {
        var horas = Disponibilidad.CalcularHorasLibres(Dia, 30, 15,
            [(new TimeOnly(10, 0), new TimeOnly(20, 0))],
            [new Intervalo(Dia.ToDateTime(TimeOnly.MinValue), Dia.AddDays(1).ToDateTime(TimeOnly.MinValue))], SinLimite);

        Assert.Empty(horas);
    }
}
