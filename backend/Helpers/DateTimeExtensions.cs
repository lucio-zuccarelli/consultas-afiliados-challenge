namespace ConsultasPlan.Helpers;

public static class DateTimeExtensions
{
    /// <summary>Indica si la fecha pertenece al año en curso (hora de Argentina).</summary>
    public static bool IsInCurrentYear(this DateTime fecha)
    {
        return fecha.IsInCurrentYear(ArgentinaTime.Now);
    }

    /// <summary>Version con "ahora" explicito, para poder probarla sin depender del reloj.</summary>
    public static bool IsInCurrentYear(this DateTime fecha, DateTime ahora)
    {
        return fecha.Year == ahora.Year;
    }
}
