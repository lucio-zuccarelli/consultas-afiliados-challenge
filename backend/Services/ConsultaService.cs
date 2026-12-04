using ConsultasPlan.Data;
using ConsultasPlan.Helpers;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public interface IConsultaService
{
    Task<List<Consulta>> ListarAsync();
    Task<Resultado<Consulta>> ObtenerAsync(int id);
    Task<Resultado<Consulta>> CrearAsync(Consulta consulta);
    Task<Resultado<Consulta>> CancelarAsync(int id);
    Task<Resultado<Consulta>> MarcarInasistenciaAsync(int id);
    Task<Resultado<Consulta>> RegistrarAtencionAsync(int id);
    Task<Resultado<Consulta>> CambiarEstadoAsync(int id, EstadoConsulta nuevoEstado);
}

/// <summary>
/// Reglas de negocio de las consultas.
///
/// Todo cambio de estado (cancelar, atender, marcar inasistencia o el PUT generico)
/// pasa por <see cref="CambiarEstadoAsync"/>. Asi hay un unico lugar donde se validan
/// las transiciones y las reglas de cada estado, y ningun endpoint puede saltarselas.
///
/// Transiciones permitidas:
///     Pendiente  -> Confirmado | Cancelado | Atendido | Inasistencia
///     Confirmado -> Cancelado | Atendido | Inasistencia
///     Cancelado, Atendido, Inasistencia -> (estados finales, no cambian)
/// </summary>
public class ConsultaService : IConsultaService
{
    /// <summary>Anticipacion minima para cancelar una consulta.</summary>
    public static readonly TimeSpan AnticipacionMinimaCancelacion = TimeSpan.FromHours(24);

    private static readonly Dictionary<EstadoConsulta, EstadoConsulta[]> Transiciones = new()
    {
        [EstadoConsulta.Pendiente] = new[]
        {
            EstadoConsulta.Confirmado, EstadoConsulta.Cancelado,
            EstadoConsulta.Atendido, EstadoConsulta.Inasistencia
        },
        [EstadoConsulta.Confirmado] = new[]
        {
            EstadoConsulta.Cancelado, EstadoConsulta.Atendido, EstadoConsulta.Inasistencia
        },
        [EstadoConsulta.Cancelado] = Array.Empty<EstadoConsulta>(),
        [EstadoConsulta.Atendido] = Array.Empty<EstadoConsulta>(),
        [EstadoConsulta.Inasistencia] = Array.Empty<EstadoConsulta>()
    };

    private readonly AppDbContext _context;

    public ConsultaService(AppDbContext context)
    {
        _context = context;
    }

    public Task<List<Consulta>> ListarAsync() =>
        ConsultasConDetalle().ToListAsync();

    public async Task<Resultado<Consulta>> ObtenerAsync(int id)
    {
        var consulta = await ConsultasConDetalle().FirstOrDefaultAsync(c => c.Id == id);
        return consulta == null ? NoEncontrada() : Resultado<Consulta>.Ok(consulta);
    }

    public async Task<Resultado<Consulta>> CrearAsync(Consulta consulta)
    {
        var afiliado = await _context.Afiliados.FindAsync(consulta.AfiliadoId);
        if (afiliado == null || !afiliado.isActive)
            return Resultado<Consulta>.Fallo(TipoError.NoEncontrado, "Afiliado no encontrado.");

        if (afiliado.Bloqueado)
            return Resultado<Consulta>.Fallo(TipoError.Invalido, "El afiliado se encuentra bloqueado para agendar consultas.");

        var profesionalExiste = await _context.Profesionales.AnyAsync(p => p.Id == consulta.ProfesionalId);
        if (!profesionalExiste)
            return Resultado<Consulta>.Fallo(TipoError.NoEncontrado, "Profesional no encontrado.");

        var consultaConflicto = await _context.Consultas.AnyAsync(c =>
            c.ProfesionalId == consulta.ProfesionalId &&
            c.FechaHora == consulta.FechaHora &&
            c.Estado != EstadoConsulta.Cancelado);
        if (consultaConflicto)
            return Resultado<Consulta>.Fallo(TipoError.Invalido, "El profesional ya tiene una consulta en ese horario.");

        consulta.FechaCreacion = ArgentinaTime.Now;
        consulta.Estado = EstadoConsulta.Pendiente;
        _context.Consultas.Add(consulta);
        await _context.SaveChangesAsync();
        return Resultado<Consulta>.Ok(consulta);
    }

    public Task<Resultado<Consulta>> CancelarAsync(int id) =>
        CambiarEstadoAsync(id, EstadoConsulta.Cancelado);

    public Task<Resultado<Consulta>> MarcarInasistenciaAsync(int id) =>
        CambiarEstadoAsync(id, EstadoConsulta.Inasistencia);

    public Task<Resultado<Consulta>> RegistrarAtencionAsync(int id) =>
        CambiarEstadoAsync(id, EstadoConsulta.Atendido);

    public async Task<Resultado<Consulta>> CambiarEstadoAsync(int id, EstadoConsulta nuevoEstado)
    {
        var consulta = await ConsultasConDetalle().FirstOrDefaultAsync(c => c.Id == id);
        if (consulta == null) return NoEncontrada();

        // 1) La transicion tiene que estar permitida.
        if (!Transiciones[consulta.Estado].Contains(nuevoEstado))
            return Invalida($"No se puede pasar una consulta de {consulta.Estado} a {nuevoEstado}.");

        // 2) Reglas propias del estado de destino.
        var ahora = ArgentinaTime.Now;
        switch (nuevoEstado)
        {
            case EstadoConsulta.Cancelado:
                if (consulta.FechaHora - ahora < AnticipacionMinimaCancelacion)
                    return Invalida("No se puede cancelar con menos de 24 horas de anticipación.");
                break;

            case EstadoConsulta.Inasistencia:
                if (consulta.FechaHora > ahora)
                    return Invalida("No se puede registrar una inasistencia sobre una consulta futura.");
                break;

            case EstadoConsulta.Atendido:
                if (consulta.FechaHora > ahora)
                    return Invalida("No se puede registrar la atención de una consulta futura.");
                if (!consulta.FechaHora.IsInCurrentYear())
                    return Invalida("Solo se pueden registrar atenciones de consultas del año en curso.");
                break;
        }

        consulta.Estado = nuevoEstado;

        // Una consulta atendida consume una consulta del plan del afiliado.
        if (nuevoEstado == EstadoConsulta.Atendido && consulta.Afiliado != null)
            consulta.Afiliado.ConsultasUsadas++;

        await _context.SaveChangesAsync();
        return Resultado<Consulta>.Ok(consulta);
    }

    // Siempre se devuelve la consulta con afiliado y profesional: el frontend los muestra
    // y antes se perdian al refrescar la pantalla despues de cambiar el estado.
    private IQueryable<Consulta> ConsultasConDetalle() =>
        _context.Consultas.Include(c => c.Afiliado).Include(c => c.Profesional);

    private static Resultado<Consulta> NoEncontrada() =>
        Resultado<Consulta>.Fallo(TipoError.NoEncontrado, "Consulta no encontrada.");

    private static Resultado<Consulta> Invalida(string mensaje) =>
        Resultado<Consulta>.Fallo(TipoError.Invalido, mensaje);
}
