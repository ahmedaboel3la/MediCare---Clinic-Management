using Microsoft.AspNetCore.Mvc;

namespace Web_caree.Controllers
{
    public class PatientController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
