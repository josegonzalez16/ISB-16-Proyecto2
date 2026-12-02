using ISB_16_Proyecto2.Models.Enums;

namespace ISB_16_Proyecto2.ViewModels
{
    public class MisCobrosViewModel
    {
        public EstadoCobro? Estado { get; set; }
        public DateTime? FechaDesde { get; set; }
        public DateTime? FechaHasta { get; set; }
        public List<CobroItemViewModel> Cobros { get; set; } = new();
    }
}
