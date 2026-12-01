using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    public class DoctorController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}