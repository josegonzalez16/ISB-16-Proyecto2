using ISB_16_Proyecto2.Models.Enums;
using ISB_16_Proyecto2.ViewModels;

namespace ISB_16_Proyecto2.Services
{
    public interface ICobroService
    {
        Task<PanelConductorViewModel> ObtenerPanelConductorAsync(string conductorId);
        Task<(ResultadoOperacion Resultado, int? CobroId)> CrearCobroAsync(string conductorId, decimal monto, string descripcion);
        Task<CobroItemViewModel?> ObtenerCobroPorIdAsync(string conductorId, int cobroId);
        Task<ResultadoOperacion> CancelarCobroAsync(string conductorId, int cobroId);
        Task<List<CobroItemViewModel>> ConsultarCobrosAsync(string conductorId, EstadoCobro? estado, DateTime? fechaDesde, DateTime? fechaHasta);
    }
}