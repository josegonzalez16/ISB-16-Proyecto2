using ISB_16_Proyecto2.Models.Enums;

namespace ISB_16_Proyecto2.ViewModels
{
    public class MovimientoItemViewModel
    {
        public DateTime Fecha { get; set; }
        public TipoMovimiento Tipo { get; set; }
        public string Descripcion { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public decimal SaldoResultante { get; set; }
    }
}