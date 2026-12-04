namespace ConsultasPlan.Helpers;

/// <summary>
/// Unica fuente de "hora actual" del sistema: hora de Argentina (UTC-3).
///
/// Por que existe: el codigo mezclaba DateTime.Now (hora del servidor) con
/// DateTime.UtcNow, y ambas pueden diferir de la hora real de los turnos.
/// Las fechas de las consultas se cargan en hora de Argentina, asi que toda
/// comparacion contra "ahora" debe hacerse en esa misma hora.
///
/// Argentina no tiene horario de verano, por eso alcanza con un desfase fijo
/// de -3 horas y no depende de la zona horaria configurada en el servidor.
///
/// Regla: en el resto del codigo NO usar DateTime.Now ni DateTime.UtcNow.
/// </summary>
public static class ArgentinaTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(-3);

    /// <summary>Fecha y hora actual en Argentina.</summary>
    public static DateTime Now => FromUtc(DateTime.UtcNow);

    /// <summary>Convierte una fecha UTC a hora de Argentina.</summary>
    public static DateTime FromUtc(DateTime utc) =>
        DateTime.SpecifyKind(utc, DateTimeKind.Unspecified) + Offset;
}
