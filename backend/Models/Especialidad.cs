namespace ConsultasPlan.Models;

/// <summary>
/// Especialidad medica. Reemplaza al texto libre que tenia el profesional
/// ("Nutricion", "Nutrición ", "nutricion"...) por un catalogo con id.
/// Las reglas del plan, como el cupo de nutricion, se apoyan en el Id, no en el nombre.
/// </summary>
public class Especialidad
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>
/// Ids fijos de las especialidades a las que el negocio les aplica reglas propias.
/// El sembrado de datos las crea con exactamente estos ids.
/// </summary>
public static class EspecialidadIds
{
    public const int ClinicaMedica = 1;
    public const int Pediatria = 2;
    public const int Cardiologia = 3;
    public const int Nutricion = 4;
    public const int Traumatologia = 5;
}
