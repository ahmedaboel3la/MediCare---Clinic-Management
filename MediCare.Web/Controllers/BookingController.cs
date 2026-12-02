using System.Security.Claims;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Appointment;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.Booking;
using MediCare.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MediCare.Web.Infrastructure.Localization;
using Microsoft.Extensions.Localization;

namespace MediCare.Web.Controllers;

/// <summary>
/// T13 (page design) + T20 (real data): a patient picks a free slot of one doctor and books it.
/// The slots come from GET /api/doctors/{id}/slots (T16); the booking goes through IAppointmentService
/// (T15 rules: working hours, vacations, no double booking), which also notifies the doctor (T22).
/// </summary>
[Authorize(Roles = Roles.Patient)]
public class BookingController(
    IDoctorService doctorService,
    IAppointmentService appointmentService,
    IUnitOfWork unitOfWork,
    IStringLocalizer<SharedResource> L) : Controller
{
    // GET /Booking?doctorId=5
    [HttpGet]
    public async Task<IActionResult> Index(int? doctorId)
    {
        if (doctorId is null)
            return RedirectToAction("Index", "Doctors");

        var doctor = await doctorService.GetDoctorDetailsAsync(doctorId.Value);
        if (doctor is null)
            return NotFound();

        return View(new BookingViewModel { Doctor = doctor, Today = ClinicClock.Today });
    }

    // GET /Booking/Reschedule/12 — same page, but the request moves this appointment.
    [HttpGet]
    public async Task<IActionResult> Reschedule(int id)
    {
        var appointment = await appointmentService.GetAppointmentByIdAsync(id);
        if (appointment is null || appointment.PatientId != await CurrentPatientIdAsync())
            return NotFound();

        var doctor = await doctorService.GetDoctorDetailsAsync(appointment.DoctorId);
        if (doctor is null)
            return NotFound();

        return View(nameof(Index), new BookingViewModel
        {
            Doctor = doctor,
            Today = ClinicClock.Today,
            Reschedule = new RescheduleInfo(appointment.Id, appointment.AppointmentDate.Date + appointment.StartTime)
        });
    }

    // POST /Booking/Create  (JSON from the page)
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([FromBody] BookingRequest request)
    {
        if (!ModelState.IsValid)
            return BadRequest(new { ok = false, error = L["Please choose a date and a time."].Value });

        if (await CurrentPatientIdAsync() is not int patientId)
            return Forbid();

        if (request.RescheduleAppointmentId is int appointmentId)
            return await RescheduleAsync(patientId, appointmentId, request);

        var result = await appointmentService.CreateAppointmentAsync(patientId, new CreateAppointmentDto
        {
            DoctorId = request.DoctorId,
            AppointmentDate = request.Date.Date,
            StartTime = request.StartTime,
            Type = request.Type,
            ReasonForVisit = string.IsNullOrWhiteSpace(request.Reason) ? null : request.Reason.Trim(),
            RemindBySms = request.RemindBySms,
            RemindByEmail = request.RemindByEmail
        });

        if (!result.Succeeded)
            return Ok(new { ok = false, error = L.Translate(result.Error) });

        TempData["StatusMessage"] = L["Appointment requested. You'll get a notification once the doctor confirms."].Value;
        return Ok(new { ok = true, appointmentId = result.Data, redirectUrl = Url.Action("Index", "Patient") });
    }

    private async Task<IActionResult> RescheduleAsync(int patientId, int appointmentId, BookingRequest request)
    {
        var appointment = await appointmentService.GetAppointmentByIdAsync(appointmentId);
        if (appointment is null || appointment.PatientId != patientId)
            return NotFound(new { ok = false, error = L["Appointment not found."].Value });

        var result = await appointmentService.RescheduleAppointmentAsync(appointmentId, new RescheduleAppointmentDto
        {
            AppointmentDate = request.Date.Date,
            StartTime = request.StartTime
        });

        if (!result.Succeeded)
            return Ok(new { ok = false, error = L.Translate(result.Error) });

        TempData["StatusMessage"] = L["Appointment moved. The doctor needs to confirm the new time."].Value;
        return Ok(new { ok = true, appointmentId, redirectUrl = Url.Action("Index", "Patient") });
    }

    private async Task<int?> CurrentPatientIdAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return userId is null ? null : (await unitOfWork.Patients.GetByUserIdAsync(userId))?.Id;
    }
}
