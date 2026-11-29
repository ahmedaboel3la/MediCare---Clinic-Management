using Microsoft.AspNetCore.Mvc;

namespace Web_caree.Controllers
{
    public class DoctorController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}