using ConsultasPlan.Data;
using ConsultasPlan.Dtos;
using ConsultasPlan.Helpers;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public interface IAfiliadoService
{
    Task<List<Afiliado>> ListarAsync();
    Task<Resultado<Afiliado>> ObtenerAsync(int id);
    Task<Resultado<Afiliado>> CrearAsync(AfiliadoRequest request);
    Task<Resultado<Afiliado>> ActualizarAsync(int id, AfiliadoRequest request);
    Task<Resultado<Afiliado>> EliminarAsync(int id);
}

/// <summary>
/// Reglas de negocio de los afiliados.
///
/// Borrado logico: eliminar un afiliado NO borra la fila, solo pone isActive = false.
/// Asi sus consultas historicas conservan al afiliado asociado. Un afiliado dado
/// de baja desaparece de los listados y no se puede consultar, modificar ni
/// volver a eliminar.
/// </summary>
public class AfiliadoService : IAfiliadoService
{
    private readonly AppDbContext _context;

    public AfiliadoService(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<Afiliado>> ListarAsync() =>
        _context.Afiliados.Where(a => a.isActive).ToListAsync();

    public async Task<Resultado<Afiliado>> ObtenerAsync(int id)
    {
        var afiliado = await BuscarActivoAsync(id);
        return afiliado == null ? NoEncontrado() : Resultado<Afiliado>.Ok(afiliado);
    }

    public async Task<Resultado<Afiliado>> CrearAsync(AfiliadoRequest request)
    {
        var dni = request.DNI.Trim();
        if (await ExisteDniActivoAsync(dni, excluirId: null))
            return DniDuplicado();

        // El sistema fija los campos de control; el cliente no puede enviarlos.
        var afiliado = new Afiliado
        {
            NombreCompleto = request.NombreCompleto.Trim(),
            DNI = dni,
            Email = request.Email.Trim(),
            Telefono = request.Telefono.Trim(),
            createdAt = ArgentinaTime.Now,
            isActive = true
        };

        _context.Afiliados.Add(afiliado);
        await _context.SaveChangesAsync();
        return Resultado<Afiliado>.Ok(afiliado);
    }

    public async Task<Resultado<Afiliado>> ActualizarAsync(int id, AfiliadoRequest request)
    {
        var afiliado = await BuscarActivoAsync(id);
        if (afiliado == null) return NoEncontrado();

        var dni = request.DNI.Trim();
        if (await ExisteDniActivoAsync(dni, excluirId: id))
            return DniDuplicado();

        afiliado.NombreCompleto = request.NombreCompleto.Trim();
        afiliado.DNI = dni;
        afiliado.Email = request.Email.Trim();
        afiliado.Telefono = request.Telefono.Trim();

        await _context.SaveChangesAsync();
        return Resultado<Afiliado>.Ok(afiliado);
    }

    public async Task<Resultado<Afiliado>> EliminarAsync(int id)
    {
        var afiliado = await BuscarActivoAsync(id);
        if (afiliado == null) return NoEncontrado();

        afiliado.isActive = false;
        await _context.SaveChangesAsync();
        return Resultado<Afiliado>.Ok(afiliado);
    }

    private Task<Afiliado?> BuscarActivoAsync(int id) =>
        _context.Afiliados.FirstOrDefaultAsync(a => a.Id == id && a.isActive);

    // Solo se comparan afiliados activos: quien fue dado de baja puede volver a afiliarse con el mismo DNI.
    private Task<bool> ExisteDniActivoAsync(string dni, int? excluirId) =>
        _context.Afiliados.AnyAsync(a => a.isActive && a.DNI == dni && a.Id != excluirId);

    private static Resultado<Afiliado> NoEncontrado() =>
        Resultado<Afiliado>.Fallo(TipoError.NoEncontrado, "Afiliado no encontrado.");

    private static Resultado<Afiliado> DniDuplicado() =>
        Resultado<Afiliado>.Fallo(TipoError.Conflicto, "Ya existe un afiliado activo con ese DNI.");
}
