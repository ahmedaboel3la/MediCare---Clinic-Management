using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// T09: serves the static doctor dashboard layout at /DoctorDashboard.
// T12 will add [Authorize(Roles = "Doctor")]; T21 will load real data from the services layer.
public class DoctorDashboardController : Controller
{
    public IActionResult Index()
    {
        return View();
    }
}
