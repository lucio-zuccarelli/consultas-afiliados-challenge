using ConsultasPlan.Services;

namespace ConsultasPlan.Tests;

/// <summary>Pruebas del listado de consultas.</summary>
public class ConsultaListadoTests
{
    [Fact]
    public async Task Listar_DevuelveLasConsultasDeLaMasRecienteALaMasAntigua()
    {
        using var db = TestDb.ConDatosIniciales();
        var servicio = new ConsultaService(db.Context, new CupoService(db.Context));

        var consultas = await servicio.ListarAsync();

        var fechas = consultas.Select(c => c.FechaHora).ToList();
        Assert.Equal(fechas.OrderByDescending(f => f), fechas);
    }

    [Fact]
    public async Task Listar_IncluyeAfiliadoProfesionalYEspecialidad()
    {
        using var db = TestDb.ConDatosIniciales();
        var servicio = new ConsultaService(db.Context, new CupoService(db.Context));

        var consultas = await servicio.ListarAsync();

        Assert.All(consultas, c =>
        {
            Assert.NotNull(c.Afiliado);
            Assert.NotNull(c.Profesional);
            Assert.NotNull(c.Profesional!.Especialidad);
        });
    }
}
