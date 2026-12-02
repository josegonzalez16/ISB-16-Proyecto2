using ISB_16_Proyecto2.Models.Enums;

namespace ISB_16_Proyecto2.ViewModels
{
    public class CobroItemViewModel
    {
        public int Id { get; set; }
        public string Codigo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public EstadoCobro Estado { get; set; }
        public DateTime FechaCreacion { get; set; }
        public DateTime FechaExpiracion { get; set; }
        public string? NombreCliente { get; set; }
    }
}