using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace ISB_16_Proyecto2.Models
{
    public class Usuario : IdentityUser
    {
        [Required]
        [StringLength(150)]
        public string NombreCompleto { get; set; } = string.Empty;

        public DateTime FechaRegistro { get; set; } = DateTime.UtcNow;

        // Propiedades de navegación
        public Cuenta? Cuenta { get; set; }
        public ICollection<Cobro> CobrosCreados { get; set; } = new List<Cobro>();
        public ICollection<Pago> PagosRealizados { get; set; } = new List<Pago>();
    }
}