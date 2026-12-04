using ConsultasPlan.Dtos;
using ConsultasPlan.Helpers;
using ConsultasPlan.Models;
using ConsultasPlan.Services;

namespace ConsultasPlan.Tests;

/// <summary>
/// Pruebas de las validaciones al agendar una consulta.
/// Se usa la semilla: Gonzalo (sin consultas pasadas) y la clinica (Dr. Rios).
/// </summary>
public class ConsultaCreacionTests : IDisposable
{
    private readonly TestDb _db = TestDb.ConDatosIniciales();

    public void Dispose() => _db.Dispose();

    private ConsultaService Servicio() => new(_db.Context, new CupoService(_db.Context));

    private int IdAfiliado(string dni) => _db.Context.Afiliados.Single(a => a.DNI == dni).Id;

    private int IdProfesional(int especialidadId) =>
        _db.Context.Profesionales.First(p => p.EspecialidadId == especialidadId).Id;

    // Un horario libre y futuro, que no choca con ninguna consulta de la semilla.
    private static DateTime HorarioLibre() => ArgentinaTime.Now.Date.AddDays(60).AddHours(11);

    private CrearConsultaRequest Pedido(DateTime? fecha = null, string dniAfiliado = "28445123") => new()
    {
        AfiliadoId = IdAfiliado(dniAfiliado),
        ProfesionalId = IdProfesional(EspecialidadIds.ClinicaMedica),
        Modalidad = ModalidadConsulta.Presencial,
        FechaHora = fecha ?? HorarioLibre(),
        Motivo = "Control"
    };

    [Fact]
    public async Task ConDatosValidos_CreaLaConsultaPendiente()
    {
        var resultado = await Servicio().CrearAsync(Pedido());

        Assert.True(resultado.EsExitoso);
        Assert.Equal(EstadoConsulta.Pendiente, resultado.Valor!.Estado);
        Assert.NotNull(resultado.Valor.Afiliado);
        Assert.NotNull(resultado.Valor.Profesional);
    }

    [Fact]
    public async Task ConUnaFechaPasada_EsRechazada()
    {
        var resultado = await Servicio().CrearAsync(Pedido(ArgentinaTime.Now.AddDays(-1)));

        Assert.Equal(TipoError.Invalido, resultado.Error);
        Assert.Contains("posterior", resultado.Mensaje);
    }

    [Fact]
    public async Task ConUnAfiliadoInexistente_DaNoEncontrado()
    {
        var pedido = Pedido();
        pedido.AfiliadoId = 9999;

        var resultado = await Servicio().CrearAsync(pedido);

        Assert.Equal(TipoError.NoEncontrado, resultado.Error);
    }

    [Fact]
    public async Task ConUnAfiliadoBloqueado_EsRechazada()
    {
        // Facundo Sosa esta bloqueado en la semilla.
        var resultado = await Servicio().CrearAsync(Pedido(dniAfiliado: "27345678"));

        Assert.Equal(TipoError.Invalido, resultado.Error);
        Assert.Contains("bloqueado", resultado.Mensaje);
    }

    [Fact]
    public async Task ConUnProfesionalInexistente_DaNoEncontrado()
    {
        var pedido = Pedido();
        pedido.ProfesionalId = 9999;

        var resultado = await Servicio().CrearAsync(pedido);

        Assert.Equal(TipoError.NoEncontrado, resultado.Error);
    }

    [Fact]
    public async Task ConElProfesionalOcupado_EsRechazada()
    {
        var horario = HorarioLibre();
        await Servicio().CrearAsync(Pedido(horario));

        // Otro afiliado pide el mismo profesional a la misma hora.
        var resultado = await Servicio().CrearAsync(Pedido(horario, dniAfiliado: "31202456"));

        Assert.Equal(TipoError.Invalido, resultado.Error);
        Assert.Contains("profesional", resultado.Mensaje);
    }

    [Fact]
    public async Task ConElAfiliadoOcupado_EsRechazada()
    {
        var horario = HorarioLibre();
        await Servicio().CrearAsync(Pedido(horario));

        // El mismo afiliado pide otro profesional a la misma hora.
        var otroProfesional = Pedido(horario);
        otroProfesional.ProfesionalId = IdProfesional(EspecialidadIds.Cardiologia);
        var resultado = await Servicio().CrearAsync(otroProfesional);

        Assert.Equal(TipoError.Invalido, resultado.Error);
        Assert.Contains("afiliado", resultado.Mensaje);
    }

    [Fact]
    public async Task UnaConsultaCancelada_LiberaElHorario()
    {
        var horario = HorarioLibre();
        var primera = (await Servicio().CrearAsync(Pedido(horario))).Valor!;
        await Servicio().CancelarAsync(primera.Id);

        var resultado = await Servicio().CrearAsync(Pedido(horario, dniAfiliado: "31202456"));

        Assert.True(resultado.EsExitoso);
    }
}
