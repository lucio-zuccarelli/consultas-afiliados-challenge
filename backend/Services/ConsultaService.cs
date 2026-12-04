using ConsultasPlan.Data;
using ConsultasPlan.Dtos;
using ConsultasPlan.Helpers;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public interface IConsultaService
{
    Task<List<Consulta>> ListarAsync();
    Task<Resultado<Consulta>> ObtenerAsync(int id);
    Task<Resultado<Consulta>> CrearAsync(CrearConsultaRequest request);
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
    private readonly ICupoService _cupoService;

    public ConsultaService(AppDbContext context, ICupoService cupoService)
    {
        _context = context;
        _cupoService = cupoService;
    }

    /// <summary>Lista las consultas de la mas reciente a la mas antigua (las proximas quedan arriba).</summary>
    public Task<List<Consulta>> ListarAsync() =>
        ConsultasConDetalle()
            .OrderByDescending(c => c.FechaHora)
            .ThenBy(c => c.Id)
            .ToListAsync();

    public async Task<Resultado<Consulta>> ObtenerAsync(int id)
    {
        var consulta = await ConsultasConDetalle().FirstOrDefaultAsync(c => c.Id == id);
        return consulta == null ? NoEncontrada() : Resultado<Consulta>.Ok(consulta);
    }

    public async Task<Resultado<Consulta>> CrearAsync(CrearConsultaRequest request)
    {
        // Los campos obligatorios ya los valida el controlador; aca se protege el servicio
        // por si se lo usa desde otro lugar.
        if (request.Modalidad == null || request.FechaHora == null)
            return Invalida("La modalidad y la fecha son obligatorias.");

        var fechaHora = request.FechaHora.Value;

        var afiliado = await _context.Afiliados.FindAsync(request.AfiliadoId);
        if (afiliado == null || !afiliado.isActive)
            return Resultado<Consulta>.Fallo(TipoError.NoEncontrado, "Afiliado no encontrado.");

        if (afiliado.Bloqueado)
            return Invalida("El afiliado se encuentra bloqueado para agendar consultas.");

        var profesional = await _context.Profesionales.FindAsync(request.ProfesionalId);
        if (profesional == null)
            return Resultado<Consulta>.Fallo(TipoError.NoEncontrado, "Profesional no encontrado.");

        // No se agendan turnos en el pasado.
        if (fechaHora <= ArgentinaTime.Now)
            return Invalida("La fecha de la consulta debe ser posterior al momento actual.");

        // Una consulta cancelada libera el horario, por eso no cuenta como ocupado.
        var profesionalOcupado = await _context.Consultas.AnyAsync(c =>
            c.ProfesionalId == request.ProfesionalId &&
            c.FechaHora == fechaHora &&
            c.Estado != EstadoConsulta.Cancelado);
        if (profesionalOcupado)
            return Invalida("El profesional ya tiene una consulta en ese horario.");

        var afiliadoOcupado = await _context.Consultas.AnyAsync(c =>
            c.AfiliadoId == request.AfiliadoId &&
            c.FechaHora == fechaHora &&
            c.Estado != EstadoConsulta.Cancelado);
        if (afiliadoOcupado)
            return Invalida("El afiliado ya tiene una consulta en ese horario.");

        // Politica de cupo: 6 consultas de nutricion presenciales por año, 1 por mes.
        var cupo = await _cupoService.ValidarAsync(request.AfiliadoId, profesional, request.Modalidad.Value, fechaHora);
        if (!cupo.EsExitoso)
            return Invalida(cupo.Mensaje);

        var consulta = new Consulta
        {
            AfiliadoId = request.AfiliadoId,
            ProfesionalId = request.ProfesionalId,
            Modalidad = request.Modalidad.Value,
            FechaHora = fechaHora,
            Motivo = request.Motivo.Trim(),
            // El sistema fija estos campos; el cliente no puede enviarlos.
            Estado = EstadoConsulta.Pendiente,
            FechaCreacion = ArgentinaTime.Now
        };

        _context.Consultas.Add(consulta);
        await _context.SaveChangesAsync();

        // Se recarga para devolver la consulta con afiliado y profesional.
        return await ObtenerAsync(consulta.Id);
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
        _context.Consultas
            .Include(c => c.Afiliado)
            .Include(c => c.Profesional).ThenInclude(p => p!.Especialidad);

    private static Resultado<Consulta> NoEncontrada() =>
        Resultado<Consulta>.Fallo(TipoError.NoEncontrado, "Consulta no encontrada.");

    private static Resultado<Consulta> Invalida(string mensaje) =>
        Resultado<Consulta>.Fallo(TipoError.Invalido, mensaje);
}
