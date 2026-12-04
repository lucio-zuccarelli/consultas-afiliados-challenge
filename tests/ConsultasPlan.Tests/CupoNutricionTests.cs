using ConsultasPlan.Dtos;
using ConsultasPlan.Helpers;
using ConsultasPlan.Models;
using ConsultasPlan.Services;

namespace ConsultasPlan.Tests;

/// <summary>
/// Pruebas de la politica de cupo de consultas de nutricion:
/// 6 por año, no mas de 1 por mes, no se acumulan, solo presenciales.
///
/// Hay dos grupos:
///  1) "Casos de la semilla": usan los afiliados de ejemplo (cada uno ilustra una situacion)
///     y llaman directo a CupoService, asi no dependen de que la fecha sea futura.
///  2) "De punta a punta": crean consultas reales con ConsultaService en el año proximo,
///     para probar el flujo completo sin depender del dia en que se corre el test.
/// </summary>
public class CupoNutricionTests : IDisposable
{
    private readonly TestDb _db = TestDb.ConDatosIniciales();

    public void Dispose() => _db.Dispose();

    private CupoService Cupo() => new(_db.Context);
    private ConsultaService Consultas() => new(_db.Context, Cupo());

    private int IdAfiliado(string dni) => _db.Context.Afiliados.Single(a => a.DNI == dni).Id;

    private Profesional Profesional(int especialidadId) =>
        _db.Context.Profesionales.First(p => p.EspecialidadId == especialidadId);

    private Task<Resultado<bool>> Validar(string dni, int especialidadId, ModalidadConsulta modalidad, DateTime fecha) =>
        Cupo().ValidarAsync(IdAfiliado(dni), Profesional(especialidadId), modalidad, fecha);

    // =====================================================================
    // 1) Casos de la semilla
    // =====================================================================

    [Fact]
    public async Task Roberto_TieneSeisEnElAnio_CupoAnualAgotado()
    {
        // Roberto: 6 consultas de nutricion presenciales de enero a junio.
        var resultado = await Validar("25789012", EspecialidadIds.Nutricion, ModalidadConsulta.Presencial,
            new DateTime(ArgentinaTime.Now.Year, 12, 20, 10, 0, 0));

        Assert.False(resultado.EsExitoso);
        Assert.Contains("6 consultas", resultado.Mensaje);
    }

    [Fact]
    public async Task Roberto_ElCupoNoSeAcumulaNiSeArrastra_ElAnioSiguienteEmpiezaDeCero()
    {
        var resultado = await Validar("25789012", EspecialidadIds.Nutricion, ModalidadConsulta.Presencial,
            new DateTime(ArgentinaTime.Now.Year + 1, 1, 15, 10, 0, 0));

        Assert.True(resultado.EsExitoso);
    }

    [Fact]
    public async Task Mariana_TieneCincoEnElAnio_PuedeAgendarUnaMasEnUnMesLibre()
    {
        // Mariana: 5 consultas, de junio a octubre. Noviembre esta libre.
        var resultado = await Validar("31202456", EspecialidadIds.Nutricion, ModalidadConsulta.Presencial,
            new DateTime(ArgentinaTime.Now.Year, 11, 15, 10, 0, 0));

        Assert.True(resultado.EsExitoso);
    }

    [Fact]
    public async Task Mariana_NoPuedeAgendarOtraEnUnMesQueYaUso()
    {
        // Julio ya tiene una consulta de Mariana.
        var resultado = await Validar("31202456", EspecialidadIds.Nutricion, ModalidadConsulta.Presencial,
            new DateTime(ArgentinaTime.Now.Year, 7, 25, 10, 0, 0));

        Assert.False(resultado.EsExitoso);
        Assert.Contains("julio", resultado.Mensaje);
        Assert.Contains("por mes", resultado.Mensaje);
    }

    [Fact]
    public async Task Sofia_YaTuvoUnaConsultaEnElMesCorriente_NoPuedeOtraEseMes()
    {
        var hoy = ArgentinaTime.Now;

        var resultado = await Validar("35123789", EspecialidadIds.Nutricion, ModalidadConsulta.Presencial,
            new DateTime(hoy.Year, hoy.Month, 20, 10, 0, 0));

        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public async Task Diego_LaVirtualYLaCanceladaNoConsumenCupo()
    {
        // Diego: una consulta virtual atendida y una presencial cancelada.
        var diego = IdAfiliado("29876543");
        var cancelada = _db.Context.Consultas
            .Single(c => c.AfiliadoId == diego && c.Estado == EstadoConsulta.Cancelado);

        // En el mes de la cancelada puede agendar: cancelar libero el cupo.
        var resultado = await Validar("29876543", EspecialidadIds.Nutricion, ModalidadConsulta.Presencial,
            cancelada.FechaHora);
        var cupo = await Cupo().ObtenerCupoNutricionAsync(diego, cancelada.FechaHora);

        Assert.True(resultado.EsExitoso);
        Assert.Equal(0, cupo.Valor!.UsadasEnElAnio);
    }

    [Fact]
    public async Task Laura_LaInasistenciaCuentaComoConsultaUsada()
    {
        var laura = IdAfiliado("33456789");
        var inasistencia = _db.Context.Consultas
            .Single(c => c.AfiliadoId == laura && c.Estado == EstadoConsulta.Inasistencia);

        var resultado = await Validar("33456789", EspecialidadIds.Nutricion, ModalidadConsulta.Presencial,
            inasistencia.FechaHora.AddDays(1));

        Assert.False(resultado.EsExitoso);
    }

    [Fact]
    public async Task Carolina_LaConsultaDelAnioAnteriorNoCuenta()
    {
        // Carolina: una consulta de nutricion en diciembre del año pasado.
        var cupo = await Cupo().ObtenerCupoNutricionAsync(IdAfiliado("36901234"));

        Assert.Equal(0, cupo.Valor!.UsadasEnElAnio);
        Assert.True(cupo.Valor.PuedeAgendar);
    }

    // ---- A quien NO aplica la politica ----

    [Fact]
    public async Task LaPoliticaNoAplicaALasConsultasVirtuales()
    {
        // Roberto tiene el cupo anual agotado, pero una virtual no esta limitada.
        var resultado = await Validar("25789012", EspecialidadIds.Nutricion, ModalidadConsulta.Virtual,
            new DateTime(ArgentinaTime.Now.Year, 12, 20, 10, 0, 0));

        Assert.True(resultado.EsExitoso);
    }

    [Fact]
    public async Task LaPoliticaNoAplicaAOtrasEspecialidades()
    {
        var resultado = await Validar("25789012", EspecialidadIds.Cardiologia, ModalidadConsulta.Presencial,
            new DateTime(ArgentinaTime.Now.Year, 12, 20, 10, 0, 0));

        Assert.True(resultado.EsExitoso);
    }

    [Fact]
    public async Task LaPoliticaAplicaConCualquierNutricionista()
    {
        // Roberto uso su cupo con la Lic. Ibarra; el cupo es del plan, no de un profesional.
        var otraNutricionista = _db.Context.Profesionales
            .Where(p => p.EspecialidadId == EspecialidadIds.Nutricion).OrderBy(p => p.Id).First();

        var resultado = await Cupo().ValidarAsync(IdAfiliado("25789012"), otraNutricionista,
            ModalidadConsulta.Presencial, new DateTime(ArgentinaTime.Now.Year, 12, 20, 10, 0, 0));

        Assert.False(resultado.EsExitoso);
    }

    // ---- Consulta del cupo ----

    [Fact]
    public async Task ObtenerCupo_DeRoberto_InformaCeroRestantes()
    {
        var resultado = await Cupo().ObtenerCupoNutricionAsync(IdAfiliado("25789012"));

        var cupo = resultado.Valor!;
        Assert.Equal(6, cupo.UsadasEnElAnio);
        Assert.Equal(0, cupo.RestantesEnElAnio);
        Assert.False(cupo.PuedeAgendar);
        Assert.NotNull(cupo.Motivo);
    }

    [Fact]
    public async Task ObtenerCupo_DeMariana_InformaUnaRestante()
    {
        var fecha = new DateTime(ArgentinaTime.Now.Year, 11, 15);

        var cupo = (await Cupo().ObtenerCupoNutricionAsync(IdAfiliado("31202456"), fecha)).Valor!;

        Assert.Equal(5, cupo.UsadasEnElAnio);
        Assert.Equal(1, cupo.RestantesEnElAnio);
        Assert.True(cupo.PuedeAgendar);
        Assert.Null(cupo.Motivo);
    }

    [Fact]
    public async Task ObtenerCupo_DeUnAfiliadoInexistente_DaNoEncontrado()
    {
        var resultado = await Cupo().ObtenerCupoNutricionAsync(9999);

        Assert.Equal(TipoError.NoEncontrado, resultado.Error);
    }

    // =====================================================================
    // 2) De punta a punta, creando consultas reales en el año proximo
    // =====================================================================

    private int AnioProximo => ArgentinaTime.Now.Year + 1;

    private Task<Resultado<Consulta>> AgendarNutricion(int afiliadoId, int mes, int dia = 10,
        ModalidadConsulta modalidad = ModalidadConsulta.Presencial) =>
        Consultas().CrearAsync(new CrearConsultaRequest
        {
            AfiliadoId = afiliadoId,
            ProfesionalId = Profesional(EspecialidadIds.Nutricion).Id,
            Modalidad = modalidad,
            FechaHora = new DateTime(AnioProximo, mes, dia, 10, 0, 0),
            Motivo = "Seguimiento"
        });

    private int NuevoAfiliado() =>
        new AfiliadoService(_db.Context).CrearAsync(new AfiliadoRequest
        {
            NombreCompleto = "Afiliado Prueba",
            DNI = "40555666",
            Email = "prueba@mail.com",
            Telefono = "1100000000"
        }).Result.Valor!.Id;

    [Fact]
    public async Task AlAgendar_LaSegundaConsultaDelMismoMes_EsRechazada()
    {
        var afiliado = NuevoAfiliado();

        var primera = await AgendarNutricion(afiliado, mes: 3, dia: 10);
        var segunda = await AgendarNutricion(afiliado, mes: 3, dia: 24);

        Assert.True(primera.EsExitoso);
        Assert.False(segunda.EsExitoso);
        Assert.Contains("por mes", segunda.Mensaje);
    }

    [Fact]
    public async Task AlAgendar_SeisConsultasEnMesesDistintos_SeAceptan_LaSeptimaNo()
    {
        var afiliado = NuevoAfiliado();

        for (var mes = 1; mes <= 6; mes++)
            Assert.True((await AgendarNutricion(afiliado, mes)).EsExitoso, $"La consulta del mes {mes} deberia aceptarse.");

        var septima = await AgendarNutricion(afiliado, mes: 7);

        Assert.False(septima.EsExitoso);
        Assert.Contains("6 consultas", septima.Mensaje);
    }

    [Fact]
    public async Task AlAgendar_UnaVirtualNoConsumeCupo()
    {
        var afiliado = NuevoAfiliado();

        await AgendarNutricion(afiliado, mes: 3, dia: 10, ModalidadConsulta.Virtual);
        var presencial = await AgendarNutricion(afiliado, mes: 3, dia: 24);

        Assert.True(presencial.EsExitoso);
    }

    [Fact]
    public async Task AlCancelar_SeLiberaElCupoDelMes()
    {
        var afiliado = NuevoAfiliado();
        var primera = (await AgendarNutricion(afiliado, mes: 3, dia: 10)).Valor!;
        Assert.False((await AgendarNutricion(afiliado, mes: 3, dia: 24)).EsExitoso);

        await Consultas().CancelarAsync(primera.Id);
        var nueva = await AgendarNutricion(afiliado, mes: 3, dia: 24);

        Assert.True(nueva.EsExitoso);
    }
}
