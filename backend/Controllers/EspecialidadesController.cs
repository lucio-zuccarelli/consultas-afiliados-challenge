using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ConsultasPlan.Data;

namespace ConsultasPlan.Controllers;

[ApiController]
[Route("[controller]")]
public class EspecialidadesController : ControllerBase
{
    private readonly AppDbContext _context;

    public EspecialidadesController(AppDbContext context)
    {
        _context = context;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var especialidades = await _context.Especialidades.OrderBy(e => e.Nombre).ToListAsync();
        return Ok(especialidades);
    }
}
