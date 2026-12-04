using Microsoft.AspNetCore.Mvc;
using ConsultasPlan.Dtos;
using ConsultasPlan.Models;
using ConsultasPlan.Services;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
public class ConsultasController : ControllerBase
{
    private readonly IConsultaService _service;

    public ConsultasController(IConsultaService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        return Ok(await _service.ListarAsync());
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        var resultado = await _service.ObtenerAsync(id);
        return resultado.ToActionResult(this);
    }

    [HttpPost]
    public async Task<IActionResult> CrearConsulta([FromBody] CrearConsultaRequest request)
    {
        var resultado = await _service.CrearAsync(request);
        if (!resultado.EsExitoso) return resultado.ToActionResult(this);

        return CreatedAtAction(nameof(GetById), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    /// <summary>Cancela una consulta. Requiere al menos 24 horas de anticipacion.</summary>
    [HttpPost("{id}/cancelar")]
    public async Task<IActionResult> CancelarConsulta(int id)
    {
        var resultado = await _service.CancelarAsync(id);
        return resultado.ToActionResult(this);
    }

    [HttpPost("{id}/inasistencia")]
    public async Task<IActionResult> MarcarInasistencia(int id)
    {
        var resultado = await _service.MarcarInasistenciaAsync(id);
        return resultado.ToActionResult(this);
    }

    [HttpPost("{id}/atencion")]
    public async Task<IActionResult> RegistrarAtencion(int id)
    {
        var resultado = await _service.RegistrarAtencionAsync(id);
        return resultado.ToActionResult(this);
    }

    /// <summary>Cambio de estado generico. Aplica las mismas reglas que los endpoints especificos.</summary>
    [HttpPut("{id}/estado")]
    public async Task<IActionResult> ActualizarEstado(int id, [FromBody] ActualizarEstadoRequest request)
    {
        var resultado = await _service.CambiarEstadoAsync(id, request.Estado);
        return resultado.ToActionResult(this);
    }
}

public class ActualizarEstadoRequest
{
    public EstadoConsulta Estado { get; set; }
}
