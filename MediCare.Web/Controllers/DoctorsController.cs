using MediCare.Services.DTOs.Doctor;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.Doctors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Controllers;

/// <summary>Public doctors listing (search + filters) and doctor profile. T14.</summary>
[AllowAnonymous]
public class DoctorsController(IDoctorService doctorService, IAccountService accountService) : Controller
{
    private const int DefaultPageSize = 9;

    // GET /Doctors?SearchTerm=..&SpecializationId=..&BranchId=..&MaxFee=..&PageNumber=..
    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] DoctorSearchDto filters)
    {
        // Never trust paging values from the query string.
        filters.PageNumber = Math.Max(filters.PageNumber, 1);
        filters.PageSize = DefaultPageSize;
        if (filters.MinFee > filters.MaxFee)
            (filters.MinFee, filters.MaxFee) = (filters.MaxFee, filters.MinFee);

        var doctors = await doctorService.SearchDoctorsAsync(filters);
        var lookups = await accountService.GetRegistrationLookupsAsync();

        return View(new DoctorsIndexViewModel
        {
            Filters = filters,
            Doctors = doctors.ToList(),
            Specializations = lookups.Specializations.Select(s =>
                new SelectListItem(s.Name, s.Id.ToString(), s.Id == filters.SpecializationId)),
            Branches = lookups.Branches.Select(b =>
                new SelectListItem(b.Name, b.Id.ToString(), b.Id == filters.BranchId))
        });
    }

    // GET /Doctors/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var doctor = await doctorService.GetDoctorDetailsAsync(id);
        return doctor is null ? NotFound() : View(doctor);
    }
}
