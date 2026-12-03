using ISB_16_Proyecto2.Models.Enums;
using ISB_16_Proyecto2.ViewModels;

namespace ISB_16_Proyecto2.Services
{
    public interface IReporteService
    {
        Task<ReportesConductorViewModel> ObtenerReportesAsync(
            string conductorId, DateTime? fechaDesde, DateTime? fechaHasta, AgrupacionPeriodo agrupacion);

        Task<byte[]> GenerarCsvPagosRecibidosAsync(
            string conductorId, DateTime? fechaDesde, DateTime? fechaHasta);
    }
}