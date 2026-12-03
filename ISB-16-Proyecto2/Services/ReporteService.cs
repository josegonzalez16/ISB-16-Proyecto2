using System.Globalization;
using System.Text;
using ISB_16_Proyecto2.Data;
using ISB_16_Proyecto2.Models.Enums;
using ISB_16_Proyecto2.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace ISB_16_Proyecto2.Services
{
    public class ReporteService : IReporteService
    {
        private readonly PagoDigitalContext _contexto;

        public ReporteService(PagoDigitalContext contexto)
        {
            _contexto = contexto;
        }

        public async Task<ReportesConductorViewModel> ObtenerReportesAsync(
            string conductorId, DateTime? fechaDesde, DateTime? fechaHasta, AgrupacionPeriodo agrupacion)
        {
            var (desde, hasta, inicioUtc, finExclusivoUtc) = NormalizarRango(fechaDesde, fechaHasta);
            var ahoraUtc = DateTime.UtcNow;

            await _contexto.Cobros
                .Where(c => c.ConductorId == conductorId
                    && c.Estado == EstadoCobro.Pendiente
                    && c.FechaExpiracion <= ahoraUtc)
                .ExecuteUpdateAsync(actualizacion => actualizacion
                    .SetProperty(c => c.Estado, EstadoCobro.Expirado));

            var cobrosPorEstado = await _contexto.Cobros
                .AsNoTracking()
                .Where(c => c.ConductorId == conductorId
                    && c.FechaCreacion >= inicioUtc
                    && c.FechaCreacion < finExclusivoUtc)
                .GroupBy(c => c.Estado)
                .Select(grupo => new { Estado = grupo.Key, Cantidad = grupo.Count() })
                .ToListAsync();

            var cantidadesPorEstado = cobrosPorEstado.ToDictionary(grupo => grupo.Estado, grupo => grupo.Cantidad);

            var pagos = await _contexto.Pagos
                .AsNoTracking()
                .Where(p => p.Cobro != null
                    && p.Cobro.ConductorId == conductorId
                    && p.FechaPago >= inicioUtc
                    && p.FechaPago < finExclusivoUtc)
                .Select(p => new PagoRecibidoItemViewModel
                {
                    CobroId = p.CobroId,
                    FechaPago = p.FechaPago,
                    Codigo = p.Cobro!.Codigo,
                    NombreCliente = p.Cliente != null ? p.Cliente.NombreCompleto : string.Empty,
                    Descripcion = p.Cobro.Descripcion,
                    Monto = p.Monto,
                    Estado = p.Cobro.Estado
                })
                .OrderByDescending(p => p.FechaPago)
                .ToListAsync();

            var ingresosPorPeriodo = pagos
                .GroupBy(p => ObtenerPeriodo(p.FechaPago, agrupacion))
                .OrderBy(grupo => grupo.Key.Inicio)
                .Select(grupo => new IngresoPeriodoItemViewModel
                {
                    EtiquetaPeriodo = grupo.Key.Etiqueta,
                    CantidadPagos = grupo.Count(),
                    TotalRecaudado = grupo.Sum(p => p.Monto)
                })
                .ToList();

            return new ReportesConductorViewModel
            {
                FechaDesde = desde,
                FechaHasta = hasta,
                Agrupacion = agrupacion,
                CantidadPendientes = ObtenerCantidad(cantidadesPorEstado, EstadoCobro.Pendiente),
                CantidadPagados = ObtenerCantidad(cantidadesPorEstado, EstadoCobro.Pagado),
                CantidadValidados = ObtenerCantidad(cantidadesPorEstado, EstadoCobro.Validado),
                CantidadExpirados = ObtenerCantidad(cantidadesPorEstado, EstadoCobro.Expirado),
                CantidadCancelados = ObtenerCantidad(cantidadesPorEstado, EstadoCobro.Cancelado),
                TotalIngresosPeriodo = pagos.Sum(p => p.Monto),
                IngresosPorPeriodo = ingresosPorPeriodo,
                PagosRecibidos = pagos
            };
        }

        public async Task<byte[]> GenerarCsvPagosRecibidosAsync(
            string conductorId, DateTime? fechaDesde, DateTime? fechaHasta)
        {
            var (_, _, inicioUtc, finExclusivoUtc) = NormalizarRango(fechaDesde, fechaHasta);
            var pagos = await _contexto.Pagos
                .AsNoTracking()
                .Where(p => p.Cobro != null
                    && p.Cobro.ConductorId == conductorId
                    && p.FechaPago >= inicioUtc
                    && p.FechaPago < finExclusivoUtc)
                .OrderBy(p => p.FechaPago)
                .Select(p => new PagoRecibidoItemViewModel
                {
                    CobroId = p.CobroId,
                    FechaPago = p.FechaPago,
                    Codigo = p.Cobro!.Codigo,
                    NombreCliente = p.Cliente != null ? p.Cliente.NombreCompleto : string.Empty,
                    Descripcion = p.Cobro.Descripcion,
                    Monto = p.Monto,
                    Estado = p.Cobro.Estado
                })
                .ToListAsync();

            var contenido = new StringBuilder();
            contenido.AppendLine("CobroId,FechaPago,Codigo,NombreCliente,Descripcion,Monto,Estado");
            foreach (var pago in pagos)
            {
                contenido.Append(CrearCampoCsv(pago.CobroId.ToString(CultureInfo.InvariantCulture))).Append(',')
                    .Append(CrearCampoCsv(pago.FechaPago.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss", CultureInfo.InvariantCulture))).Append(',')
                    .Append(CrearCampoCsv(pago.Codigo)).Append(',')
                    .Append(CrearCampoCsv(pago.NombreCliente)).Append(',')
                    .Append(CrearCampoCsv(pago.Descripcion)).Append(',')
                    .Append(CrearCampoCsv(pago.Monto.ToString(CultureInfo.InvariantCulture))).Append(',')
                    .AppendLine(CrearCampoCsv(pago.Estado.ToString()));
            }

            return Encoding.UTF8.GetBytes(contenido.ToString());
        }

        private static (DateTime Desde, DateTime Hasta, DateTime InicioUtc, DateTime FinExclusivoUtc) NormalizarRango(
            DateTime? fechaDesde, DateTime? fechaHasta)
        {
            var hoy = DateTime.Today;
            var desde = (fechaDesde ?? hoy.AddDays(-30)).Date;
            var hasta = (fechaHasta ?? hoy).Date;

            if (desde > hasta)
            {
                (desde, hasta) = (hasta, desde);
            }

            return (
                desde,
                hasta,
                desde.ToUniversalTime(),
                hasta.AddDays(1).ToUniversalTime());
        }

        private static (DateTime Inicio, string Etiqueta) ObtenerPeriodo(DateTime fechaUtc, AgrupacionPeriodo agrupacion)
        {
            var fechaLocal = DateTime.SpecifyKind(fechaUtc, DateTimeKind.Utc).ToLocalTime();
            switch (agrupacion)
            {
                case AgrupacionPeriodo.Semana:
                    var numeroSemana = ISOWeek.GetWeekOfYear(fechaLocal);
                    var anioSemana = ISOWeek.GetYear(fechaLocal);
                    var inicioSemana = fechaLocal.Date.AddDays(-(((int)fechaLocal.DayOfWeek + 6) % 7));
                    return (inicioSemana, $"Semana {numeroSemana} - {anioSemana}");
                case AgrupacionPeriodo.Mes:
                    var inicioMes = new DateTime(fechaLocal.Year, fechaLocal.Month, 1);
                    return (inicioMes, fechaLocal.ToString("MM/yyyy", CultureInfo.InvariantCulture));
                default:
                    return (fechaLocal.Date, fechaLocal.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture));
            }
        }

        private static int ObtenerCantidad(
            IReadOnlyDictionary<EstadoCobro, int> cantidadesPorEstado, EstadoCobro estado)
        {
            return cantidadesPorEstado.TryGetValue(estado, out var cantidad) ? cantidad : 0;
        }

        private static string CrearCampoCsv(string valor)
        {
            return $"\"{valor.Replace("\"", "\"\"")}\"";
        }
    }
}
