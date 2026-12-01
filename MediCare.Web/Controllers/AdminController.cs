using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    public class AdminController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}