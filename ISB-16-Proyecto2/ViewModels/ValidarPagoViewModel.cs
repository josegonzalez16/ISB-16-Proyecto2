using ISB_16_Proyecto2.Models.Enums;

namespace ISB_16_Proyecto2.ViewModels
{
    public class ValidarPagoViewModel
    {
        public int CobroId { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string NombreCliente { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public EstadoCobro Estado { get; set; }
        public DateTime FechaPago { get; set; }
        public DateTime? FechaValidacion { get; set; }
    }
}
