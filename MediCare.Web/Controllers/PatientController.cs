using MediCare.Data.Models.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers
{
    // T12: only signed-in patients can open this page.
    [Authorize(Roles = Roles.Patient)]
    public class PatientController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
