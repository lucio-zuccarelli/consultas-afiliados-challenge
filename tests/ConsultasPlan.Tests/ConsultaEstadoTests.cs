using ConsultasPlan.Helpers;
using ConsultasPlan.Models;
using ConsultasPlan.Services;

namespace ConsultasPlan.Tests;

/// <summary>
/// Pruebas de las reglas de estado de las consultas:
/// transiciones permitidas, cancelacion con 24 h, atencion e inasistencia.
///
/// Cada test crea una consulta propia con la fecha que necesita, relativa a "ahora",
/// asi no dependen de los datos de la semilla.
/// </summary>
public class ConsultaEstadoTests : IDisposable
{
    // xUnit crea una instancia de la clase por cada test: cada uno tiene su propia base.
    private readonly TestDb _db = TestDb.ConDatosIniciales();

    public void Dispose() => _db.Dispose();

    /// <summary>Crea una consulta de Gonzalo con la clinica, en el estado y la fecha indicados.</summary>
    private Consulta NuevaConsulta(DateTime fecha, EstadoConsulta estado = EstadoConsulta.Pendiente)
    {
        var afiliado = _db.Context.Afiliados.Single(a => a.DNI == "28445123");
        var profesional = _db.Context.Profesionales.First(p => p.EspecialidadId == EspecialidadIds.ClinicaMedica);
        var consulta = new Consulta
        {
            AfiliadoId = afiliado.Id,
            ProfesionalId = profesional.Id,
            FechaHora = fecha,
            Estado = estado,
            Modalidad = ModalidadConsulta.Presencial,
            FechaCreacion = ArgentinaTime.Now,
            Motivo = "Prueba"
        };
        _db.Context.Consultas.Add(consulta);
        _db.Context.SaveChanges();
        return consulta;
    }

    private ConsultaService Servicio() => new(_db.Context, new CupoService(_db.Context));

    private static DateTime EnHoras(double horas) => ArgentinaTime.Now.AddHours(horas);

    // ---- Cancelar (regla de 24 horas) ----

    [Fact]
    public async Task Cancelar_ConMasDe24HorasDeAnticipacion_Cancela()
    {
        var consulta = NuevaConsulta(EnHoras(48));

        var resultado = await Servicio().CancelarAsync(consulta.Id);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(EstadoConsulta.Cancelado, resultado.Valor!.Estado);
    }

    [Fact]
    public async Task Cancelar_ConMenosDe24Horas_EsRechazado()
    {
        var consulta = NuevaConsulta(EnHoras(2));

        var resultado = await Servicio().CancelarAsync(consulta.Id);

        Assert.Equal(TipoError.Invalido, resultado.Error);
        Assert.Contains("24 horas", resultado.Mensaje);
    }

    [Fact]
    public async Task Cancelar_ConCasi24Horas_EsRechazado()
    {
        // Antes el limite real era de 23 horas, aunque el mensaje decia 24.
        var consulta = NuevaConsulta(EnHoras(23.5));

        var resultado = await Servicio().CancelarAsync(consulta.Id);

        Assert.Equal(TipoError.Invalido, resultado.Error);
    }

    // ---- Transiciones ----

    [Theory]
    [InlineData(EstadoConsulta.Cancelado)]
    [InlineData(EstadoConsulta.Atendido)]
    [InlineData(EstadoConsulta.Inasistencia)]
    public async Task UnEstadoFinal_NoPuedeCambiar(EstadoConsulta estadoFinal)
    {
        var consulta = NuevaConsulta(EnHoras(-1), estadoFinal);

        var resultado = await Servicio().CambiarEstadoAsync(consulta.Id, EstadoConsulta.Confirmado);

        Assert.Equal(TipoError.Invalido, resultado.Error);
    }

    [Fact]
    public async Task Cancelar_UnaConsultaYaCancelada_EsRechazado()
    {
        var consulta = NuevaConsulta(EnHoras(72), EstadoConsulta.Cancelado);

        var resultado = await Servicio().CancelarAsync(consulta.Id);

        Assert.Equal(TipoError.Invalido, resultado.Error);
    }

    [Fact]
    public async Task Pendiente_PuedePasarAConfirmado()
    {
        var consulta = NuevaConsulta(EnHoras(72));

        var resultado = await Servicio().CambiarEstadoAsync(consulta.Id, EstadoConsulta.Confirmado);

        Assert.Equal(EstadoConsulta.Confirmado, resultado.Valor!.Estado);
    }

    [Fact]
    public async Task Confirmado_NoPuedeVolverAPendiente()
    {
        var consulta = NuevaConsulta(EnHoras(72), EstadoConsulta.Confirmado);

        var resultado = await Servicio().CambiarEstadoAsync(consulta.Id, EstadoConsulta.Pendiente);

        Assert.Equal(TipoError.Invalido, resultado.Error);
    }

    [Fact]
    public async Task Confirmado_PuedeCancelarse()
    {
        var consulta = NuevaConsulta(EnHoras(72), EstadoConsulta.Confirmado);

        var resultado = await Servicio().CancelarAsync(consulta.Id);

        Assert.Equal(EstadoConsulta.Cancelado, resultado.Valor!.Estado);
    }

    [Fact]
    public async Task PutEstado_NoPermiteSaltarseLaReglaDe24Horas()
    {
        // Antes, el cambio de estado generico cancelaba cualquier consulta sin validar nada.
        var consulta = NuevaConsulta(EnHoras(2));

        var resultado = await Servicio().CambiarEstadoAsync(consulta.Id, EstadoConsulta.Cancelado);

        Assert.Equal(TipoError.Invalido, resultado.Error);
    }

    // ---- Atencion ----

    [Fact]
    public async Task Atender_UnaConsultaPasadaDelAnioEnCurso_LaMarcaYSumaConsultaUsada()
    {
        var consulta = NuevaConsulta(EnHoras(-1));
        var usadasAntes = consulta.AfiliadoId.HasValue
            ? _db.Context.Afiliados.Find(consulta.AfiliadoId)!.ConsultasUsadas
            : 0;

        var resultado = await Servicio().RegistrarAtencionAsync(consulta.Id);

        Assert.Equal(EstadoConsulta.Atendido, resultado.Valor!.Estado);
        Assert.Equal(usadasAntes + 1, resultado.Valor.Afiliado!.ConsultasUsadas);
    }

    [Fact]
    public async Task Atender_UnaConsultaFutura_EsRechazado()
    {
        var consulta = NuevaConsulta(EnHoras(48));

        var resultado = await Servicio().RegistrarAtencionAsync(consulta.Id);

        Assert.Equal(TipoError.Invalido, resultado.Error);
    }

    [Fact]
    public async Task Atender_UnaConsultaDelAnioAnterior_EsRechazado()
    {
        var consulta = NuevaConsulta(new DateTime(ArgentinaTime.Now.Year - 1, 6, 1, 10, 0, 0));

        var resultado = await Servicio().RegistrarAtencionAsync(consulta.Id);

        Assert.Equal(TipoError.Invalido, resultado.Error);
        Assert.Contains("año en curso", resultado.Mensaje);
    }

    [Fact]
    public async Task Atender_UnaConsultaCancelada_EsRechazado()
    {
        var consulta = NuevaConsulta(EnHoras(-1), EstadoConsulta.Cancelado);

        var resultado = await Servicio().RegistrarAtencionAsync(consulta.Id);

        Assert.Equal(TipoError.Invalido, resultado.Error);
    }

    // ---- Inasistencia ----

    [Fact]
    public async Task Inasistencia_SobreUnaConsultaPasada_LaRegistra()
    {
        var consulta = NuevaConsulta(EnHoras(-1));

        var resultado = await Servicio().MarcarInasistenciaAsync(consulta.Id);

        Assert.Equal(EstadoConsulta.Inasistencia, resultado.Valor!.Estado);
    }

    [Fact]
    public async Task Inasistencia_SobreUnaConsultaFutura_EsRechazada()
    {
        var consulta = NuevaConsulta(EnHoras(48));

        var resultado = await Servicio().MarcarInasistenciaAsync(consulta.Id);

        Assert.Equal(TipoError.Invalido, resultado.Error);
    }

    // ---- Otros ----

    [Fact]
    public async Task CambiarEstado_DeUnaConsultaInexistente_DaNoEncontrado()
    {
        var resultado = await Servicio().CancelarAsync(9999);

        Assert.Equal(TipoError.NoEncontrado, resultado.Error);
    }

    [Fact]
    public async Task LaRespuesta_IncluyeAfiliadoYProfesional()
    {
        // El frontend muestra estos datos despues de cambiar el estado.
        var consulta = NuevaConsulta(EnHoras(72));

        var resultado = await Servicio().CambiarEstadoAsync(consulta.Id, EstadoConsulta.Confirmado);

        Assert.NotNull(resultado.Valor!.Afiliado);
        Assert.NotNull(resultado.Valor.Profesional);
    }
}
