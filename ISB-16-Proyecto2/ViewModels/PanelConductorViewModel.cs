namespace ISB_16_Proyecto2.ViewModels
{
    public class PanelConductorViewModel
    {
        public string NombreCompleto { get; set; } = string.Empty;
        public int CobrosHoy { get; set; }
        public decimal RecaudadoHoy { get; set; }
        public int Pendientes { get; set; }
        public List<CobroItemViewModel> UltimosCobros { get; set; } = new();
    }
}