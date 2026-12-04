using ConsultasPlan.Dtos;
using ConsultasPlan.Services;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Tests;

/// <summary>
/// Pruebas de las reglas de afiliados: alta, modificacion y baja logica.
/// Cada test arma su propia base, asi que no dependen entre si.
/// </summary>
public class AfiliadoServiceTests
{
    private static AfiliadoRequest Datos(string dni = "40111222", string nombre = "Ana Perez") => new()
    {
        NombreCompleto = nombre,
        DNI = dni,
        Email = "ana@mail.com",
        Telefono = "1155556666"
    };

    // ---- Alta ----

    [Fact]
    public async Task Crear_FijaLosCamposDeControlDelSistema()
    {
        using var db = new TestDb();
        var service = new AfiliadoService(db.Context);

        var resultado = await service.CrearAsync(Datos());

        Assert.True(resultado.EsExitoso);
        var afiliado = resultado.Valor!;
        Assert.True(afiliado.isActive);
        Assert.False(afiliado.Bloqueado);
        Assert.Equal(0, afiliado.ConsultasUsadas);
        Assert.Equal("Plan Integral", afiliado.Plan);
    }

    [Fact]
    public async Task Crear_ConDniDeUnAfiliadoActivo_DaConflicto()
    {
        using var db = TestDb.ConDatosIniciales();
        var service = new AfiliadoService(db.Context);

        // 28445123 es el DNI de Gonzalo Herrera, que esta activo en la semilla.
        var resultado = await service.CrearAsync(Datos(dni: "28445123"));

        Assert.False(resultado.EsExitoso);
        Assert.Equal(TipoError.Conflicto, resultado.Error);
    }

    [Fact]
    public async Task Crear_ConDniDeUnAfiliadoDadoDeBaja_EsPosible()
    {
        using var db = new TestDb();
        var service = new AfiliadoService(db.Context);
        var original = (await service.CrearAsync(Datos())).Valor!;
        await service.EliminarAsync(original.Id);

        var resultado = await service.CrearAsync(Datos());

        Assert.True(resultado.EsExitoso);
        Assert.NotEqual(original.Id, resultado.Valor!.Id);
    }

    // ---- Baja logica ----

    [Fact]
    public async Task Eliminar_DesactivaAlAfiliadoPeroNoBorraLaFila()
    {
        using var db = new TestDb();
        var service = new AfiliadoService(db.Context);
        var afiliado = (await service.CrearAsync(Datos())).Valor!;

        var resultado = await service.EliminarAsync(afiliado.Id);

        Assert.True(resultado.EsExitoso);
        var enBase = await db.Context.Afiliados.SingleAsync(a => a.Id == afiliado.Id);
        Assert.False(enBase.isActive);
    }

    [Fact]
    public async Task Eliminar_ConservaLasConsultasDelAfiliado()
    {
        using var db = TestDb.ConDatosIniciales();
        var service = new AfiliadoService(db.Context);
        var mariana = db.Context.Afiliados.Single(a => a.DNI == "31202456");
        var consultasAntes = db.Context.Consultas.Count(c => c.AfiliadoId == mariana.Id);

        await service.EliminarAsync(mariana.Id);

        var consultasDespues = db.Context.Consultas.Count(c => c.AfiliadoId == mariana.Id);
        Assert.Equal(5, consultasAntes);
        Assert.Equal(consultasAntes, consultasDespues);
    }

    [Fact]
    public async Task Eliminar_UnAfiliadoYaDadoDeBaja_DaNoEncontrado()
    {
        using var db = new TestDb();
        var service = new AfiliadoService(db.Context);
        var afiliado = (await service.CrearAsync(Datos())).Valor!;
        await service.EliminarAsync(afiliado.Id);

        var resultado = await service.EliminarAsync(afiliado.Id);

        Assert.Equal(TipoError.NoEncontrado, resultado.Error);
    }

    [Fact]
    public async Task Listar_NoIncluyeAfiliadosDadosDeBaja()
    {
        using var db = TestDb.ConDatosIniciales();
        var service = new AfiliadoService(db.Context);
        var gonzalo = db.Context.Afiliados.Single(a => a.DNI == "28445123");

        await service.EliminarAsync(gonzalo.Id);
        var lista = await service.ListarAsync();

        Assert.Equal(7, lista.Count);
        Assert.DoesNotContain(lista, a => a.Id == gonzalo.Id);
    }

    [Fact]
    public async Task Obtener_UnAfiliadoDadoDeBaja_DaNoEncontrado()
    {
        using var db = new TestDb();
        var service = new AfiliadoService(db.Context);
        var afiliado = (await service.CrearAsync(Datos())).Valor!;
        await service.EliminarAsync(afiliado.Id);

        var resultado = await service.ObtenerAsync(afiliado.Id);

        Assert.Equal(TipoError.NoEncontrado, resultado.Error);
    }

    // ---- Modificacion ----

    [Fact]
    public async Task Actualizar_ModificaSoloLosDatosPersonales()
    {
        using var db = TestDb.ConDatosIniciales();
        var service = new AfiliadoService(db.Context);
        var roberto = db.Context.Afiliados.Single(a => a.DNI == "25789012");

        var resultado = await service.ActualizarAsync(roberto.Id, Datos(dni: "25789012", nombre: "Roberto Q."));

        Assert.True(resultado.EsExitoso);
        Assert.Equal("Roberto Q.", resultado.Valor!.NombreCompleto);
        Assert.Equal(6, resultado.Valor.ConsultasUsadas); // no se toca
    }

    [Fact]
    public async Task Actualizar_ConElDniDeOtroAfiliado_DaConflicto()
    {
        using var db = TestDb.ConDatosIniciales();
        var service = new AfiliadoService(db.Context);
        var roberto = db.Context.Afiliados.Single(a => a.DNI == "25789012");

        var resultado = await service.ActualizarAsync(roberto.Id, Datos(dni: "28445123"));

        Assert.Equal(TipoError.Conflicto, resultado.Error);
    }

    [Fact]
    public async Task Actualizar_UnAfiliadoInexistente_DaNoEncontrado()
    {
        using var db = new TestDb();
        var service = new AfiliadoService(db.Context);

        var resultado = await service.ActualizarAsync(999, Datos());

        Assert.Equal(TipoError.NoEncontrado, resultado.Error);
    }
}
