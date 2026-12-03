using System.ComponentModel.DataAnnotations;

namespace ISB_16_Proyecto2.ViewModels
{
    public class PagarCodigoViewModel
    {
        [Required(ErrorMessage = "Ingrese el código de 6 dígitos.")]
        [RegularExpression(@"^\d{6}$", ErrorMessage = "El código debe tener exactamente 6 dígitos numéricos.")]
        [Display(Name = "Código de 6 dígitos")]
        public string Codigo { get; set; } = string.Empty;

        public DetalleCobroPagoViewModel? DetalleCobro { get; set; }
    }
}