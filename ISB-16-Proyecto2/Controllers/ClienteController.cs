using ISB_16_Proyecto2.Services;
using ISB_16_Proyecto2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace ISB_16_Proyecto2.Controllers
{
    [Authorize(Roles = "Cliente")]
    public class ClienteController : Controller
    {
        private readonly IRecargaService _recargaService;
        private readonly IPagoService _pagoService;

        public ClienteController(IRecargaService recargaService, IPagoService pagoService)
        {
            _recargaService = recargaService;
            _pagoService = pagoService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var panel = await _recargaService.ObtenerPanelClienteAsync(ObtenerUsuarioIdActual());
            return View(panel);
        }

        [HttpGet]
        public IActionResult Recargar()
        {
            return View(new RecargaViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Recargar(RecargaViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            return View("ConfirmarRecarga", modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarRecarga(RecargaViewModel modelo, string decision)
        {
            if (!ModelState.IsValid)
            {
                return View("ConfirmarRecarga", modelo);
            }

            bool aprobar = decision == "aprobar";
            var resultado = await _recargaService.ProcesarRecargaSimuladaAsync(
                ObtenerUsuarioIdActual(), modelo.Monto, aprobar);

            TempData[resultado.Exito ? "MensajeExito" : "MensajeError"] = resultado.Mensaje;

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public IActionResult Pagar()
        {
            return View(new PagarCodigoViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConsultarCodigo(PagarCodigoViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View("Pagar", modelo);
            }

            var (resultado, detalle) = await _pagoService.ConsultarCodigoAsync(
                ObtenerUsuarioIdActual(), modelo.Codigo);
            if (!resultado.Exito)
            {
                ModelState.AddModelError(string.Empty, resultado.Mensaje ?? "No se pudo consultar el código.");
                return View("Pagar", modelo);
            }

            modelo.DetalleCobro = detalle;
            return View("Pagar", modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarPago(string codigo)
        {
            var resultado = await _pagoService.EjecutarPagoAsync(ObtenerUsuarioIdActual(), codigo);
            TempData[resultado.Exito ? "MensajeExito" : "MensajeError"] = resultado.Mensaje;
            return RedirectToAction(nameof(Pagar));
        }

        [HttpGet]
        public async Task<IActionResult> Historial()
        {
            var movimientos = await _recargaService.ObtenerHistorialAsync(ObtenerUsuarioIdActual());
            return View(movimientos);
        }

        private string ObtenerUsuarioIdActual()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        }
    }

}
