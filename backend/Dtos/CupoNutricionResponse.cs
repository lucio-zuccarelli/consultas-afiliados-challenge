namespace ConsultasPlan.Dtos;

/// <summary>
/// Estado del cupo de consultas de nutricion de un afiliado, para un año y un mes dados.
/// Lo consume el frontend para mostrar cuantas consultas le quedan al afiliado.
/// </summary>
public class CupoNutricionResponse
{
    public int Anio { get; set; }
    public int Mes { get; set; }

    /// <summary>Consultas de nutricion presenciales que el plan incluye por año.</summary>
    public int CupoAnual { get; set; }
    public int UsadasEnElAnio { get; set; }
    public int RestantesEnElAnio { get; set; }

    /// <summary>Maximo de consultas de nutricion presenciales por mes.</summary>
    public int CupoMensual { get; set; }
    public int UsadasEnElMes { get; set; }
    public int RestantesEnElMes { get; set; }

    /// <summary>True si el afiliado puede agendar otra consulta de nutricion presencial en ese mes.</summary>
    public bool PuedeAgendar { get; set; }

    /// <summary>Motivo por el que no puede agendar. Vacio si puede.</summary>
    public string? Motivo { get; set; }
}
