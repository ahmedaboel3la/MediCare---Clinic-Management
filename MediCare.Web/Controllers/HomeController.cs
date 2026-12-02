using System.Diagnostics;
using MediCare.Data.Models.Entities;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Doctor;
using MediCare.Services.Interfaces;
using MediCare.Web.Models;
using MediCare.Web.Models.Home;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

public class HomeController(IDoctorService doctorService, IUnitOfWork unitOfWork) : Controller
{
    private const int MaxDoctors = 12;
    private const int LookAheadDays = 14;

    // Landing page (T08 design by Omnia): approved doctors with their real next free slot (T16 slots).
    public async Task<IActionResult> Index()
    {
        var now = ClinicClock.Now;
        var today = now.Date;

        var doctors = await doctorService.SearchDoctorsAsync(new DoctorSearchDto { PageNumber = 1, PageSize = MaxDoctors });

        var cards = new List<HomeDoctor>();
        foreach (var d in doctors)
        {
            var slots = (await doctorService.GetAvailableSlotsAsync(d.Id, today, today.AddDays(LookAheadDays)))
                .Where(s => s.IsAvailable && s.Start > now)
                .ToList();

            cards.Add(new HomeDoctor(d.Id, d.FullName, d.SpecializationName, d.BranchName, d.BranchCity,
                d.YearsOfExperience, d.ConsultationFee, d.ProfileImagePath,
                slots.Count == 0 ? null : slots.Min(s => s.Start),
                slots.Select(s => s.Start.Date).Distinct().ToList()));
        }

        return View(new HomeViewModel
        {
            Doctors = cards.OrderBy(c => c.NextSlot ?? DateTime.MaxValue).ToList(),
            Specializations = await unitOfWork.Repository<Specialization>().Query().AsNoTracking()
                .Where(s => s.IsActive).OrderBy(s => s.Name).Select(s => s.Name).ToListAsync(),
            Branches = await unitOfWork.Repository<Branch>().Query().AsNoTracking()
                .OrderBy(b => b.Name).Select(b => b.Name).ToListAsync(),
            Today = today
        });
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
