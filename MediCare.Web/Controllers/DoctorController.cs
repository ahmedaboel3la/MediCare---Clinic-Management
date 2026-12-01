using MediCare.Data.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    // T12: only signed-in doctors can open this page.
    [Authorize(Roles = Roles.Doctor)]
    public class DoctorController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}