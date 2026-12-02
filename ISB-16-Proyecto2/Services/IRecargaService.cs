using ISB_16_Proyecto2.ViewModels;

namespace ISB_16_Proyecto2.Services
{
    public interface IRecargaService
    {
        Task<PanelClienteViewModel?> ObtenerPanelClienteAsync(string usuarioId);
        Task<List<MovimientoItemViewModel>> ObtenerHistorialAsync(string usuarioId);
        Task<ResultadoOperacion> ProcesarRecargaSimuladaAsync(string usuarioId, decimal monto, bool aprobar);
    }
}