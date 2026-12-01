using ISB_16_Proyecto2.Models.Enums;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
namespace ISB_16_Proyecto2.Models
{
    public class Cobro
    {
        public int Id { get; set; }
        public string ConductorId { get; set; } = string.Empty;
        [Required]
        [StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal Monto { get; set; }
        [Required]
        [StringLength(6)]
        public string Codigo { get; set; } = string.Empty;
        public DateTime FechaCreacion { get; set; } = DateTime.UtcNow;
        public DateTime FechaExpiracion { get; set; }
        public DateTime? FechaValidacion { get; set; }
        public EstadoCobro Estado { get; set; }

        // Navegación
        public Usuario? Conductor { get; set; }
        public Pago? Pago { get; set; }


    }
}
