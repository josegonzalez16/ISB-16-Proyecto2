using ISB_16_Proyecto2.Services;
using ISB_16_Proyecto2.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISB_16_Proyecto2.Controllers
{
    public class CuentaController : Controller
    {
        private readonly IAuthService _authService;

        public CuentaController(IAuthService authService)
        {
            _authService = authService;
        }

        [HttpGet]
        public IActionResult Login()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirigirSegunRolActual();
            }

            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var resultado = await _authService.IniciarSesionAsync(modelo);
            if (!resultado.Exito)
            {
                foreach (var error in resultado.Errores)
                {
                    ModelState.AddModelError(string.Empty, error);
                }
                return View(modelo);
            }

            return RedirigirSegunRol(resultado.Rol);
        }


        [HttpGet]
        public IActionResult Registro()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirigirSegunRolActual();
            }

            return View(new RegistroViewModel());
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Registro(RegistroViewModel modelo)
        {
            if (!ModelState.IsValid)
            {
                return View(modelo);
            }

            var resultado = await _authService.RegistrarUsuarioAsync(modelo);
            if (!resultado.Exito)
            {
                foreach (var error in resultado.Errores)
                {
                    ModelState.AddModelError(string.Empty, error);
                }
                return View(modelo);
            }

            return RedirigirSegunRol(resultado.Rol);
        }


        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize]

        public async Task<IActionResult> Logout()
        {
            await _authService.CerrarSesionAsync();
            return RedirectToAction(nameof(Login));
        }


        [HttpGet]
        public IActionResult AccesoDenegado()
        {
            return View();
        }

        private IActionResult RedirigirSegunRol(string? rol)
        {
            return rol switch
            {
                "Cliente" => RedirectToAction("Index", "Cliente"),
                "Conductor" => RedirectToAction("Index", "Conductor"),
                _ => RedirectToAction(nameof(AccesoDenegado))
            };
        }

        private IActionResult RedirigirSegunRolActual()
        {
            if (User.IsInRole("Cliente"))
            {
                return RedirectToAction("Index", "Cliente");
            }

            return User.IsInRole("Conductor")
                ? RedirectToAction("Index", "Conductor")
                : RedirectToAction(nameof(AccesoDenegado));
        }
    }
}