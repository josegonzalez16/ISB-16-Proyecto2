using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace ISB_16_Proyecto2.Models
{
    public class Pago
    {
        public int Id { get; set; }
        public int CobroId { get; set; }
        [Required]
        public string ClienteId { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal Monto { get; set; }
        public DateTime FechaPago { get; set; } = DateTime.UtcNow;

        // Navegación
        public Cobro? Cobro { get; set; }
        public Usuario? Cliente { get; set; } 

    }
}
