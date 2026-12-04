using Microsoft.AspNetCore.Mvc;

namespace ConsultasPlan.Services;

/// <summary>Tipos de fallo que un servicio puede informar.</summary>
public enum TipoError
{
    Ninguno,
    NoEncontrado,
    Invalido,
    Conflicto
}

/// <summary>
/// Resultado de una operacion de negocio: o trae un valor, o trae un error con mensaje.
///
/// Los servicios devuelven esto en lugar de lanzar excepciones o de conocer HTTP.
/// El controlador lo traduce a una respuesta con <see cref="ResultadoExtensions.ToActionResult{T}"/>.
/// </summary>
public class Resultado<T>
{
    public T? Valor { get; private init; }
    public TipoError Error { get; private init; }
    public string Mensaje { get; private init; } = string.Empty;
    public bool EsExitoso => Error == TipoError.Ninguno;

    public static Resultado<T> Ok(T valor) => new() { Valor = valor };

    public static Resultado<T> Fallo(TipoError error, string mensaje) =>
        new() { Error = error, Mensaje = mensaje };
}

public static class ResultadoExtensions
{
    /// <summary>
    /// Traduce un Resultado a HTTP: NoEncontrado -> 404, Invalido -> 400, Conflicto -> 409.
    /// Los errores devuelven siempre { mensaje }, que es lo que lee el frontend.
    /// </summary>
    public static IActionResult ToActionResult<T>(this Resultado<T> resultado, ControllerBase controller)
    {
        if (resultado.EsExitoso)
            return controller.Ok(resultado.Valor);

        var cuerpo = new { mensaje = resultado.Mensaje };
        return resultado.Error switch
        {
            TipoError.NoEncontrado => controller.NotFound(cuerpo),
            TipoError.Conflicto => controller.Conflict(cuerpo),
            _ => controller.BadRequest(cuerpo)
        };
    }
}
