using ConsultasPlan.Helpers;

namespace ConsultasPlan.Tests;

/// <summary>Pruebas de la hora unificada del sistema (UTC-3).</summary>
public class ArgentinaTimeTests
{
    [Fact]
    public void FromUtc_RestaTresHoras()
    {
        var utc = new DateTime(2026, 5, 10, 15, 0, 0, DateTimeKind.Utc);

        var local = ArgentinaTime.FromUtc(utc);

        Assert.Equal(new DateTime(2026, 5, 10, 12, 0, 0), local);
    }

    [Fact]
    public void FromUtc_CruzaElDiaCorrectamente()
    {
        // 01:00 UTC del 1 de enero todavia es 31 de diciembre a las 22:00 en Argentina.
        var utc = new DateTime(2026, 1, 1, 1, 0, 0, DateTimeKind.Utc);

        var local = ArgentinaTime.FromUtc(utc);

        Assert.Equal(new DateTime(2025, 12, 31, 22, 0, 0), local);
    }

    [Fact]
    public void Now_EstaTresHorasAtrasDeUtc()
    {
        var diferencia = DateTime.UtcNow - ArgentinaTime.Now;

        // Margen de unos segundos por el tiempo entre las dos lecturas del reloj.
        Assert.InRange(diferencia.TotalHours, 2.99, 3.01);
    }

    [Fact]
    public void IsInCurrentYear_UsaElAnioDeLaFechaDeReferencia()
    {
        var ahora = new DateTime(2026, 6, 1);

        Assert.True(new DateTime(2026, 1, 15).IsInCurrentYear(ahora));
        Assert.False(new DateTime(2025, 12, 31).IsInCurrentYear(ahora));
    }
}
