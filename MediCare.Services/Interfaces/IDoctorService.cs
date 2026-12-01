
using MediCare.Services.DTOs.Doctor;

namespace MediCare.Services.Interfaces;

public interface IDoctorService
{
    // Doctor Profile
    Task<DoctorDto?> GetDoctorByIdAsync(int id);
    Task<DoctorDetailsDto?> GetDoctorDetailsAsync(int id);
    Task<IEnumerable<DoctorDto>> GetAllDoctorsAsync();
    Task<bool> CreateDoctorAsync(string userId, CreateDoctorDto dto);
    Task<bool> UpdateDoctorAsync(int id, UpdateDoctorDto dto);

    // Doctor Search
    Task<IEnumerable<DoctorDto>> SearchDoctorsAsync(DoctorSearchDto searchDto);

    // Doctor Schedule
    Task<IEnumerable<DoctorScheduleDto>> GetDoctorSchedulesAsync(int doctorId);
    Task<bool> AddDoctorScheduleAsync(int doctorId, CreateDoctorScheduleDto dto);
    Task<bool> UpdateDoctorScheduleAsync(int scheduleId, UpdateDoctorScheduleDto dto);
    Task<bool> DeleteDoctorScheduleAsync(int scheduleId);

    // Doctor Vacations
    Task<IEnumerable<DoctorVacationDto>> GetDoctorVacationsAsync(int doctorId);
    Task<bool> AddDoctorVacationAsync(int doctorId, CreateDoctorVacationDto dto);
    Task<bool> DeleteDoctorVacationAsync(int vacationId);

    // Doctor Approval (Admin)
    Task<bool> ApproveOrRejectDoctorAsync(int doctorId, DoctorApprovalDto dto);


    Task<IEnumerable<DoctorSlotDto>> GetAvailableSlotsAsync(
        int doctorId,
        DateTime start,
        DateTime end);

}
