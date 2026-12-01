using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ISB_16_Proyecto2.Models
{
    public class Cuenta
    {
        public int Id { get; set; }

        [Required]
        public string UsuarioId { get; set; } = string.Empty;

        [Column(TypeName = "decimal(18,2)")]
        public decimal Saldo { get; set; } = 0m;

        public DateTime FechaUltimaActualizacion { get; set; } = DateTime.UtcNow;

        // Navegación
        public Usuario? Usuario { get; set; }
        public ICollection<Recarga> Recargas { get; set; } = new List<Recarga>();
        public ICollection<Movimiento> Movimientos { get; set; } = new List<Movimiento>();
    }
}