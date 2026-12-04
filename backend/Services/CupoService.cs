using ConsultasPlan.Data;
using ConsultasPlan.Dtos;
using ConsultasPlan.Helpers;
using ConsultasPlan.Models;
using Microsoft.EntityFrameworkCore;

namespace ConsultasPlan.Services;

public interface ICupoService
{
    /// <summary>Estado del cupo de nutricion del afiliado en el año y mes de la fecha indicada (por defecto, hoy).</summary>
    Task<Resultado<CupoNutricionResponse>> ObtenerCupoNutricionAsync(int afiliadoId, DateTime? fecha = null);

    /// <summary>Verifica que agendar esa consulta no supere el cupo del plan.</summary>
    Task<Resultado<bool>> ValidarAsync(int afiliadoId, Profesional profesional, ModalidadConsulta modalidad, DateTime fechaHora);
}

/// <summary>
/// Politica de cupo de consultas de nutricion.
///
///   "El plan incluye 6 consultas de nutricion por año, no mas de 1 por mes.
///    Las consultas no usadas no se acumulan. Aplica a consultas presenciales."
///
/// Como se traduce a reglas:
///   - Solo se limita lo que es nutricion Y presencial. Una consulta virtual, o de
///     cualquier otra especialidad, nunca consume ni se ve afectada por el cupo.
///   - Maximo 6 por año calendario y 1 por mes calendario, segun la FechaHora de la consulta.
///   - "No se acumulan": no hay saldo que arrastrar. Cada año empieza en 0 y cada mes tambien,
///     porque el cupo se calcula contando consultas dentro del año y del mes consultado.
///
/// Que consultas consumen cupo (decision de negocio):
///   Pendiente, Confirmado, Atendido e Inasistencia SI cuentan.
///   Cancelado NO cuenta: cancelar con anticipacion libera el cupo.
///   La inasistencia cuenta: el turno se reservo y se perdio.
///
/// El cupo se calcula siempre contando consultas reales. No usa el contador
/// Afiliado.ConsultasUsadas, que no distingue especialidad, modalidad ni mes.
/// </summary>
public class CupoService : ICupoService
{
    public const int CupoAnual = 6;
    public const int CupoMensual = 1;

    private static readonly string[] Meses =
    {
        "enero", "febrero", "marzo", "abril", "mayo", "junio",
        "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
    };

    private readonly AppDbContext _context;

    public CupoService(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Resultado<CupoNutricionResponse>> ObtenerCupoNutricionAsync(int afiliadoId, DateTime? fecha = null)
    {
        var existe = await _context.Afiliados.AnyAsync(a => a.Id == afiliadoId && a.isActive);
        if (!existe)
            return Resultado<CupoNutricionResponse>.Fallo(TipoError.NoEncontrado, "Afiliado no encontrado.");

        var referencia = fecha ?? ArgentinaTime.Now;
        return Resultado<CupoNutricionResponse>.Ok(await CalcularAsync(afiliadoId, referencia));
    }

    public async Task<Resultado<bool>> ValidarAsync(int afiliadoId, Profesional profesional, ModalidadConsulta modalidad, DateTime fechaHora)
    {
        // El cupo solo aplica a nutricion presencial.
        if (profesional.EspecialidadId != EspecialidadIds.Nutricion || modalidad != ModalidadConsulta.Presencial)
            return Resultado<bool>.Ok(true);

        var cupo = await CalcularAsync(afiliadoId, fechaHora);
        return cupo.PuedeAgendar
            ? Resultado<bool>.Ok(true)
            : Resultado<bool>.Fallo(TipoError.Invalido, cupo.Motivo!);
    }

    private async Task<CupoNutricionResponse> CalcularAsync(int afiliadoId, DateTime referencia)
    {
        // Consultas del afiliado que consumen cupo, dentro del año consultado.
        var delAnio = await _context.Consultas
            .Where(c => c.AfiliadoId == afiliadoId
                     && c.Modalidad == ModalidadConsulta.Presencial
                     && c.Profesional!.EspecialidadId == EspecialidadIds.Nutricion
                     && c.Estado != EstadoConsulta.Cancelado
                     && c.FechaHora.Year == referencia.Year)
            .Select(c => c.FechaHora)
            .ToListAsync();

        var usadasAnio = delAnio.Count;
        var usadasMes = delAnio.Count(f => f.Month == referencia.Month);

        var respuesta = new CupoNutricionResponse
        {
            Anio = referencia.Year,
            Mes = referencia.Month,
            CupoAnual = CupoAnual,
            UsadasEnElAnio = usadasAnio,
            RestantesEnElAnio = Math.Max(0, CupoAnual - usadasAnio),
            CupoMensual = CupoMensual,
            UsadasEnElMes = usadasMes,
            RestantesEnElMes = Math.Max(0, CupoMensual - usadasMes)
        };

        // Primero el limite anual, que es el mas restrictivo: sin cupo anual no importa el mes.
        if (respuesta.RestantesEnElAnio == 0)
            respuesta.Motivo = $"El afiliado ya utilizó las {CupoAnual} consultas de nutrición presenciales de {referencia.Year}.";
        else if (respuesta.RestantesEnElMes == 0)
            respuesta.Motivo = $"El afiliado ya tiene una consulta de nutrición presencial en {Meses[referencia.Month - 1]} de {referencia.Year}; el plan permite {CupoMensual} por mes.";

        respuesta.PuedeAgendar = respuesta.Motivo == null;
        return respuesta;
    }
}
