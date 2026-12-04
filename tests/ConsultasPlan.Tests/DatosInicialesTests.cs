using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Tests;

/// <summary>
/// Pruebas de humo: confirman que la infraestructura de tests funciona
/// y que los datos iniciales tienen la forma que esperan las pruebas siguientes.
/// </summary>
public class DatosInicialesTests
{
    [Fact]
    public void BaseVacia_NoTieneAfiliados()
    {
        using var db = new TestDb();

        Assert.Empty(db.Context.Afiliados);
    }

    [Fact]
    public void Semilla_CargaLosDatosEsperados()
    {
        using var db = TestDb.ConDatosIniciales();

        Assert.Equal(8, db.Context.Afiliados.Count());
        Assert.Equal(6, db.Context.Profesionales.Count());
        Assert.Equal(3, db.Context.Sedes.Count());
    }

    [Fact]
    public void Semilla_Roberto_TieneSeisConsultasDeNutricionPresenciales()
    {
        using var db = TestDb.ConDatosIniciales();
        var roberto = db.Context.Afiliados.Single(a => a.DNI == "25789012");

        var cantidad = db.Context.Consultas
            .Include(c => c.Profesional)
            .Count(c => c.AfiliadoId == roberto.Id
                     && c.Profesional!.Especialidad == "Nutrición"
                     && c.Modalidad == ModalidadConsulta.Presencial);

        Assert.Equal(6, cantidad);
    }
}
