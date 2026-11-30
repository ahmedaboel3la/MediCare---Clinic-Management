using Microsoft.AspNetCore.Mvc;

namespace Web_caree.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}