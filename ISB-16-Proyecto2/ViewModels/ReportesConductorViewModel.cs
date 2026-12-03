using ISB_16_Proyecto2.Models.Enums;

namespace ISB_16_Proyecto2.ViewModels
{
    public class ReportesConductorViewModel
    {
        // Filtros
        public DateTime FechaDesde { get; set; }
        public DateTime FechaHasta { get; set; }
        public AgrupacionPeriodo Agrupacion { get; set; } = AgrupacionPeriodo.Dia;

        // Reporte 1: Cobros por estado
        public int CantidadPendientes { get; set; }
        public int CantidadPagados { get; set; }
        public int CantidadValidados { get; set; }
        public int CantidadExpirados { get; set; }
        public int CantidadCancelados { get; set; }

        // Reporte 2: Ingresos por período
        public decimal TotalIngresosPeriodo { get; set; }
        public List<IngresoPeriodoItemViewModel> IngresosPorPeriodo { get; set; } = new();

        // Reporte 3: Detalle de pagos recibidos
        public List<PagoRecibidoItemViewModel> PagosRecibidos { get; set; } = new();
    }
}