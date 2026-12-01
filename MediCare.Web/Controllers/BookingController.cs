
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    public class BookingController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
