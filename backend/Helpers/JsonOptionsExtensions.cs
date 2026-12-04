using System.Text.Json;
using System.Text.Json.Serialization;

namespace ConsultasPlan.Helpers;

public static class JsonOptionsExtensions
{
    /// <summary>
    /// Configuracion JSON de la API. Se define aca (y no inline en Program.cs)
    /// para poder probar exactamente la misma configuracion en los tests.
    ///
    /// Enums: se escriben y se leen como texto ("Presencial", "Atendido").
    /// allowIntegerValues: false rechaza los numeros. Sin esto, un cliente podia enviar
    /// "modalidad": 99 y la API lo aceptaba, guardando un valor que no existe.
    /// </summary>
    public static JsonSerializerOptions ConfigurarApi(this JsonSerializerOptions options)
    {
        options.ReferenceHandler = ReferenceHandler.IgnoreCycles;
        options.Converters.Add(new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false));
        return options;
    }
}
