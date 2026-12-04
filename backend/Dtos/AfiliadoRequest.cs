using System.ComponentModel.DataAnnotations;

namespace ConsultasPlan.Dtos;

/// <summary>
/// Datos que el cliente puede enviar para crear o modificar un afiliado.
///
/// Se usa en lugar de la entidad Afiliado para que el cliente NO pueda fijar
/// campos que maneja el sistema: Id, Bloqueado, ConsultasUsadas, isActive, etc.
/// </summary>
public class AfiliadoRequest
{
    [Required(ErrorMessage = "El nombre es obligatorio.")]
    [StringLength(100, ErrorMessage = "El nombre no puede superar los 100 caracteres.")]
    public string NombreCompleto { get; set; } = string.Empty;

    [Required(ErrorMessage = "El DNI es obligatorio.")]
    [RegularExpression(@"^\d{7,8}$", ErrorMessage = "El DNI debe tener 7 u 8 digitos, sin puntos.")]
    public string DNI { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio.")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato valido.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El telefono es obligatorio.")]
    [RegularExpression(@"^\d{8,15}$", ErrorMessage = "El telefono debe tener entre 8 y 15 digitos, sin espacios ni guiones.")]
    public string Telefono { get; set; } = string.Empty;
}
