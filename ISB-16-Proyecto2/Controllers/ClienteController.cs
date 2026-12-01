using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using ISB_16_Proyecto2.Services;
using ISB_16_Proyecto2.ViewModels;

namespace ISB_16_Proyecto2.Controllers
{
    [Authorize(Roles = "Cliente")]
    public class ClienteController : Controller
    {
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }
    }

}
