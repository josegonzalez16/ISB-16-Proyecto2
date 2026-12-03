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
        private readonly IPagoService _pagoService;
        private readonly IReporteService _reporteService;

        public ConductorController(
            ICobroService cobroService,
            IPagoService pagoService,
            IReporteService reporteService)
        {
            _cobroService = cobroService;
            _pagoService = pagoService;
            _reporteService = reporteService;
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

        [HttpGet]
        public async Task<IActionResult> ValidarPago(int id)
        {
            var modelo = await _pagoService.ObtenerCobroParaValidarAsync(ObtenerUsuarioIdActual(), id);
            if (modelo is null)
            {
                TempData["MensajeError"] = "No se encontró el pago solicitado.";
                return RedirectToAction(nameof(MisCobros));
            }

            return View(modelo);
        }

        [HttpGet]
        public async Task<IActionResult> Reportes(
            DateTime? fechaDesde,
            DateTime? fechaHasta,
            AgrupacionPeriodo agrupacion = AgrupacionPeriodo.Dia)
        {
            var modelo = await _reporteService.ObtenerReportesAsync(
                ObtenerUsuarioIdActual(), fechaDesde, fechaHasta, agrupacion);
            return View(modelo);
        }

        [HttpGet]
        public async Task<IActionResult> ExportarCsv(DateTime? fechaDesde, DateTime? fechaHasta)
        {
            var bytesCsv = await _reporteService.GenerarCsvPagosRecibidosAsync(
                ObtenerUsuarioIdActual(), fechaDesde, fechaHasta);
            var nombreArchivo = $"reporte_pagos_{DateTime.Now:yyyyMMdd_HHmm}.csv";
            return File(bytesCsv, "text/csv; charset=utf-8", nombreArchivo);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarValidacion(int id)
        {
            var resultado = await _pagoService.ValidarPagoAsync(ObtenerUsuarioIdActual(), id);
            TempData[resultado.Exito ? "MensajeExito" : "MensajeError"] = resultado.Mensaje;
            return RedirectToAction(nameof(ValidarPago), new { id });
        }

        private string ObtenerUsuarioIdActual()
        {
            return User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        }
    }
}
