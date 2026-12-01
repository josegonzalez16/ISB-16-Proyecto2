using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ISB_16_Proyecto2.Models.Enums;

namespace ISB_16_Proyecto2.Models
{
    public class Recarga
    {
        public int Id { get; set; }
        public int CuentaId { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal Monto { get; set; }
        public EstadoRecarga Estado { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        // Navegación
        public Cuenta? Cuenta { get; set; }
    }
}
