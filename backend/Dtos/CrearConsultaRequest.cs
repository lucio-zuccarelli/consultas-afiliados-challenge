using System.ComponentModel.DataAnnotations;
using ConsultasPlan.Models;

namespace ConsultasPlan.Dtos;

/// <summary>
/// Datos que el cliente envia para agendar una consulta.
///
/// Se usa en lugar de la entidad Consulta para que el cliente NO pueda fijar
/// campos del sistema (Id, Estado, FechaCreacion) ni adjuntar objetos Afiliado
/// o Profesional completos.
/// </summary>
public class CrearConsultaRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "Debe indicar un afiliado.")]
    public int AfiliadoId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Debe indicar un profesional.")]
    public int ProfesionalId { get; set; }

    // Nullable + Required: si el cliente no la envia, falla en lugar de asumir "Presencial" en silencio.
    [Required(ErrorMessage = "La modalidad es obligatoria (Presencial o Virtual).")]
    public ModalidadConsulta? Modalidad { get; set; }

    [Required(ErrorMessage = "La fecha y hora son obligatorias.")]
    public DateTime? FechaHora { get; set; }

    [Required(ErrorMessage = "El motivo es obligatorio.")]
    [StringLength(200, ErrorMessage = "El motivo no puede superar los 200 caracteres.")]
    public string Motivo { get; set; } = string.Empty;
}
