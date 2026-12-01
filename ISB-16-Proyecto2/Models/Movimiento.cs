using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ISB_16_Proyecto2.Models.Enums;

namespace ISB_16_Proyecto2.Models
{
    public class Movimiento
    {
        public int Id { get; set; }
        public int CuentaId { get; set; }
        public TipoMovimiento Tipo { get; set; }
        [Required]
        [StringLength(200)]
        public string Descripcion { get; set; } = string.Empty;
        [Column(TypeName = "decimal(18,2)")]
        public decimal Monto { get; set; }
        [Column(TypeName = "decimal(18,2)")]
        public decimal SaldoResultante { get; set; }
        public DateTime Fecha { get; set; } = DateTime.UtcNow;

        // Navegación

        public Cuenta? Cuenta { get; set; }

    }
}
