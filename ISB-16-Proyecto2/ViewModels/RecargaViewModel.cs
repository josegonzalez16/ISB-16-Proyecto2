using System.ComponentModel.DataAnnotations;

namespace ISB_16_Proyecto2.ViewModels
{
    public class RecargaViewModel
    {
        [Required(ErrorMessage = "Ingrese el monto de la recarga")]
        [Range(1, 50000, ErrorMessage = "El valor es entre 1 a 50000")]
        [Display(Name = "Monto a recargar")]
        public decimal Monto { get; set; }
    }
}
