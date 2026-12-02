using System.ComponentModel.DataAnnotations;

namespace ISB_16_Proyecto2.ViewModels
{
    public class CrearCobroViewModel
    {
        [Required]
        [Range(1, 50000, ErrorMessage = "El monto debe ser mayor a 0.")]
        public decimal Monto { get; set; }

        [Required]
        [StringLength(200, MinimumLength = 3)]
        public string Descripcion { get; set; } = string.Empty;

        public CobroItemViewModel? CobroCreado { get; set; }
    }
}
