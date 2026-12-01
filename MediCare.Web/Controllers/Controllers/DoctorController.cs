using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers.Controllers
{
    public class DoctorController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}