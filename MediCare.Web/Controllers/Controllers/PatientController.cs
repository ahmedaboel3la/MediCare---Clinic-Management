using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers.Controllers
{
    public class PatientController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
