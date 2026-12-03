namespace ISB_16_Proyecto2.ViewModels
{
    public class DetalleCobroPagoViewModel
    {
        public string Codigo { get; set; } = string.Empty;
        public string NombreConductor { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public decimal Monto { get; set; }
        public DateTime FechaExpiracion { get; set; }
        public decimal SaldoActualCliente { get; set; }
        public decimal SaldoDespuesPago => SaldoActualCliente - Monto;
        public bool TieneFondosSuficientes => SaldoActualCliente >= Monto;
    }
}