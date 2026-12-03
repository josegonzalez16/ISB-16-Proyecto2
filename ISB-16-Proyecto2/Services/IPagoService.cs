using ISB_16_Proyecto2.ViewModels;

namespace ISB_16_Proyecto2.Services
{
    public interface IPagoService
    {
        Task<(ResultadoOperacion Resultado, DetalleCobroPagoViewModel? Detalle)> ConsultarCodigoAsync(
            string clienteId, string codigo);

        Task<ResultadoOperacion> EjecutarPagoAsync(string clienteId, string codigo);

        Task<ValidarPagoViewModel?> ObtenerCobroParaValidarAsync(string conductorId, int cobroId);

        Task<ResultadoOperacion> ValidarPagoAsync(string conductorId, int cobroId);
    }
}