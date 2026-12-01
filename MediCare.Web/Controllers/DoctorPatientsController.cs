using MediCare.Data.Models.Enums;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.Clinical;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MediCare.Web.Controllers;

// T25: the doctor's patient list and a patient's file (details, visits, records).
// A doctor only sees patients who booked with them or have a record written by them.
[Authorize(Roles = Roles.Doctor)]
public class DoctorPatientsController(IPortalQueries portal, IPatientService patientService) : Controller
{
    public async Task<IActionResult> Index(string? search)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();

        var patients = await portal.GetDoctorPatientsAsync(doctorId);
        if (!string.IsNullOrWhiteSpace(search))
            patients = patients.Where(p => p.FullName.Contains(search.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

        return View(new DoctorPatientsViewModel { Search = search, Patients = patients });
    }

    public async Task<IActionResult> Details(int id)
    {
        if (await portal.GetDoctorIdAsync(User) is not int doctorId)
            return Forbid();
        if (!await portal.DoctorKnowsPatientAsync(doctorId, id))
            return NotFound();

        var patient = await patientService.GetPatientDetailsAsync(id);
        if (patient is null)
            return NotFound();

        return View(new PatientFileViewModel
        {
            Patient = patient,
            Records = await portal.GetDoctorRecordsAsync(doctorId, id),
            Appointments = await portal.GetPatientAppointmentsWithDoctorAsync(doctorId, id),
            Now = ClinicClock.Now
        });
    }
}
