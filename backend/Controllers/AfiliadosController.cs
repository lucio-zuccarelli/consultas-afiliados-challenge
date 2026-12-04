using Microsoft.AspNetCore.Mvc;
using ConsultasPlan.Dtos;
using ConsultasPlan.Services;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
public class AfiliadosController : ControllerBase
{
    private readonly IAfiliadoService _service;
    private readonly ICupoService _cupoService;

    public AfiliadosController(IAfiliadoService service, ICupoService cupoService)
    {
        _service = service;
        _cupoService = cupoService;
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

    /// <summary>
    /// Cupo de consultas de nutricion presenciales del afiliado (6 por año, 1 por mes).
    /// Sin parametro calcula para hoy; con <c>fecha</c> calcula para el año y mes de esa fecha.
    /// </summary>
    [HttpGet("{id}/cupo-nutricion")]
    public async Task<IActionResult> GetCupoNutricion(int id, [FromQuery] DateTime? fecha)
    {
        var resultado = await _cupoService.ObtenerCupoNutricionAsync(id, fecha);
        return resultado.ToActionResult(this);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] AfiliadoRequest request)
    {
        var resultado = await _service.CrearAsync(request);
        if (!resultado.EsExitoso) return resultado.ToActionResult(this);

        return CreatedAtAction(nameof(GetById), new { id = resultado.Valor!.Id }, resultado.Valor);
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] AfiliadoRequest request)
    {
        var resultado = await _service.ActualizarAsync(id, request);
        return resultado.ToActionResult(this);
    }

    /// <summary>Baja logica: el afiliado se desactiva, no se borra.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var resultado = await _service.EliminarAsync(id);
        if (!resultado.EsExitoso) return resultado.ToActionResult(this);

        return NoContent();
    }
}
