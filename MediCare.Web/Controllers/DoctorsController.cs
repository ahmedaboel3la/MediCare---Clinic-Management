using MediCare.Services.DTOs.Doctor;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.Doctors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Localization;

namespace MediCare.Web.Controllers;

/// <summary>Public doctors listing (search + filters) and doctor profile. T14.</summary>
[AllowAnonymous]
public class DoctorsController(IDoctorService doctorService, IAccountService accountService,
    IStringLocalizer<SharedResource> L) : Controller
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
                new SelectListItem(L[s.Name], s.Id.ToString(), s.Id == filters.SpecializationId)),
            Branches = lookups.Branches.Select(b =>
                new SelectListItem(string.Join(" - ", b.Name.Split(" - ").Select(p => L[p].Value)), b.Id.ToString(), b.Id == filters.BranchId))
        });
    }

    // GET /Doctors/Details/5
    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var doctor = await doctorService.GetDoctorDetailsAsync(id);
        return doctor is null ? NotFound() : View(doctor);
    }


    // GET /api/doctors/{id}/slots?start=2026-12-01&end=2026-12-08
    [HttpGet("/api/doctors/{id:int}/slots")]
    [AllowAnonymous]
    public async Task<IActionResult> GetAvailableSlots(
        int id,
        [FromQuery] DateTime start,
        [FromQuery] DateTime end)
    {
        if (start == default || end == default)
            return BadRequest("Start and end dates are required.");

        if (end <= start)
            return BadRequest("End date must be after start date.");

        var slots = await doctorService.GetAvailableSlotsAsync(
            id, start, end);

        return Ok(slots);
    }

}
