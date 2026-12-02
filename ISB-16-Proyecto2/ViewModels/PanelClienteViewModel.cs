namespace ISB_16_Proyecto2.ViewModels
{
    public class PanelClienteViewModel
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public decimal SaldoActual { get; set; }
        public List<MovimientoItemViewModel> UltimosMovimientos { get; set; } = new();
    }
}