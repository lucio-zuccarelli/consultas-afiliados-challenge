using System.Text.Json;
using ConsultasPlan.Dtos;
using ConsultasPlan.Helpers;
using ConsultasPlan.Models;

namespace ConsultasPlan.Tests;

/// <summary>
/// Pruebas de la configuracion JSON de la API: los enums solo se aceptan como texto.
/// Usan la misma configuracion que Program.cs (JsonOptionsExtensions.ConfigurarApi).
/// </summary>
public class JsonEnumTests
{
    private static readonly JsonSerializerOptions Opciones =
        new JsonSerializerOptions(JsonSerializerDefaults.Web).ConfigurarApi();

    private static CrearConsultaRequest? LeerPedido(string modalidadJson) =>
        JsonSerializer.Deserialize<CrearConsultaRequest>(
            $$"""{"afiliadoId":1,"profesionalId":1,"modalidad":{{modalidadJson}},"fechaHora":"2027-05-05T10:00","motivo":"x"}""",
            Opciones);

    [Theory]
    [InlineData("\"Presencial\"", ModalidadConsulta.Presencial)]
    [InlineData("\"Virtual\"", ModalidadConsulta.Virtual)]
    public void LaModalidad_SeAceptaComoTexto(string json, ModalidadConsulta esperada)
    {
        var pedido = LeerPedido(json);

        Assert.Equal(esperada, pedido!.Modalidad);
    }

    [Theory]
    [InlineData("99")]      // numero fuera del enum: el caso que antes se aceptaba
    [InlineData("0")]       // numero valido del enum: tampoco se acepta, solo texto
    [InlineData("\"Otra\"")] // texto que no existe
    public void LaModalidad_NoSeAceptaConNumerosNiTextosInvalidos(string json)
    {
        Assert.Throws<JsonException>(() => LeerPedido(json));
    }

    [Fact]
    public void ElCambioDeEstado_TambienRechazaNumeros()
    {
        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<Controllers.ActualizarEstadoRequest>("""{"estado":3}""", Opciones));
    }

    [Fact]
    public void LosEnums_SeEscribenComoTexto()
    {
        var json = JsonSerializer.Serialize(new { Estado = EstadoConsulta.Atendido }, Opciones);

        Assert.Contains("\"Atendido\"", json);
    }
}
