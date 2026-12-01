using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ISB_16_Proyecto2.Services;
using ISB_16_Proyecto2.ViewModels;

namespace ISB_16_Proyecto2.Controllers
{
    [Authorize(Roles = "Conductor")]
    public class ConductorController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
    }
}
