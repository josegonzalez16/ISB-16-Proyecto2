using System.Security.Claims;
using ISB_16_Proyecto2.Models.Enums;
using ISB_16_Proyecto2.Services;
using ISB_16_Proyecto2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISB_16_Proyecto2.Controllers
{
    [Authorize(Roles = "Conductor")]
    public class ConductorController : Controller
    {
        private readonly ICobroService _cobroService;

        public ConductorController(ICobroService cobroService)
        {
            _cobroService = cobroService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var panel = await _cobroService.ObtenerPanelConductorAsync(ObtenerUsuarioIdActual());
            return View(panel);
        }

        [HttpGet]
        public async Task<IActionResult> CrearCobro(int? cobroId)
        {
            var modelo = new CrearCobroViewModel();
            if (cobroId.HasValue)
            {
                modelo.CobroCreado = await _cobroService.ObtenerCobroPorIdAsync(
                    ObtenerUsuarioIdActual(), cobroId.Value);
            }

            return View(modelo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CrearCobro(CrearCobroViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var resultado = await _cobroService.CrearCobroAsync(
                ObtenerUsuarioIdActual(), modelo.Monto, modelo.Descripcion);

            if (!resultado.Resultado.Exito)
            {
                ModelState.AddModelError(string.Empty, resultado.Resultado.Mensaje ?? "No se pudo crear el cobro.");
                return View(modelo);
            }

            TempData["MensajeExito"] = resultado.Resultado.Mensaje;
            return RedirectToAction(nameof(CrearCobro), new { cobroId = resultado.CobroId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelarCobro(int id, string? origen)
        {
            var resultado = await _cobroService.CancelarCobroAsync(ObtenerUsuarioIdActual(), id);
            TempData[resultado.Exito ? "MensajeExito" : "MensajeError"] = resultado.Mensaje;

            if (origen == "CrearCobro")
            {
                return RedirectToAction(nameof(CrearCobro), new { cobroId = id });
            }

            return RedirectToAction(nameof(MisCobros));
        }

        [HttpGet]
        public async Task<IActionResult> MisCobros(
            EstadoCobro? estado, DateTime? fechaDesde, DateTime? fechaHasta)
        {
            var cobros = await _cobroService.ConsultarCobrosAsync(
                ObtenerUsuarioIdActual(), estado, fechaDesde, fechaHasta);
            var modelo = new MisCobrosViewModel
            {
                Estado = estado,
                FechaDesde = fechaDesde,
                FechaHasta = fechaHasta,
                Cobros = cobros
            };

            return View(modelo);
        }

        private string ObtenerUsuarioIdActual()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        }
    }
}
