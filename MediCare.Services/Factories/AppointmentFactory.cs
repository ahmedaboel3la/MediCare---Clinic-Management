using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Appointment;

namespace MediCare.Services.Factories;

public class AppointmentFactory : IAppointmentFactory
{
    // Business rule (assumption): a follow-up costs the same as a normal visit.
    // Change this ratio if the clinic gives a discount (e.g. 0.5m = half price, 0m = free).
    public const decimal FollowUpFeeRatio = 1.0m;

    public const string DefaultFollowUpReason = "Follow-up visit";

    public Appointment Create(CreateAppointmentDto dto, int patientId, Doctor doctor, DateTime date, TimeSpan endTime)
    {
        return dto.Type switch
        {
            AppointmentType.Clinic => CreateInClinic(dto, patientId, doctor, date, endTime),
            AppointmentType.Video => CreateVideo(dto, patientId, doctor, date, endTime),
            AppointmentType.FollowUp => CreateFollowUp(dto, patientId, doctor, date, endTime),
            _ => throw new ArgumentOutOfRangeException(nameof(dto), dto.Type, "Unknown appointment type.")
        };
    }

    // "InClinic" = AppointmentType.Clinic
    private static Appointment CreateInClinic(CreateAppointmentDto dto, int patientId, Doctor doctor, DateTime date, TimeSpan endTime)
        => Build(dto, patientId, doctor, date, endTime,
            AppointmentType.Clinic,
            fee: doctor.ConsultationFee,
            reason: dto.ReasonForVisit);

    private static Appointment CreateVideo(CreateAppointmentDto dto, int patientId, Doctor doctor, DateTime date, TimeSpan endTime)
        => Build(dto, patientId, doctor, date, endTime,
            AppointmentType.Video,
            fee: doctor.ConsultationFee,
            reason: dto.ReasonForVisit);

    private static Appointment CreateFollowUp(CreateAppointmentDto dto, int patientId, Doctor doctor, DateTime date, TimeSpan endTime)
        => Build(dto, patientId, doctor, date, endTime,
            AppointmentType.FollowUp,
            fee: Math.Round(doctor.ConsultationFee * FollowUpFeeRatio, 2),
            reason: string.IsNullOrWhiteSpace(dto.ReasonForVisit) ? DefaultFollowUpReason : dto.ReasonForVisit);

    private static Appointment Build(
        CreateAppointmentDto dto, int patientId, Doctor doctor, DateTime date, TimeSpan endTime,
        AppointmentType type, decimal fee, string? reason)
        => new()
        {
            PatientId = patientId,
            DoctorId = doctor.Id,
            AppointmentDate = date.Date,          // date only; the time lives in StartTime / EndTime
            StartTime = dto.StartTime,
            EndTime = endTime,
            Type = type,
            Status = AppointmentStatus.Pending,   // the doctor confirms or rejects later
            ReasonForVisit = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
            Fee = fee,                            // snapshot of the fee at booking time
            RemindBySms = dto.RemindBySms,
            RemindByEmail = dto.RemindByEmail
        };
}
