
using Microsoft.EntityFrameworkCore;
using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Doctor;
using MediCare.Services.Interfaces;

namespace MediCare.Services.Services;

public class DoctorService : IDoctorService
{
    private readonly IUnitOfWork _unitOfWork;

    public DoctorService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    // Get doctor by ID
    public async Task<DoctorDto?> GetDoctorByIdAsync(int id)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdWithDetailsAsync(id);

        return doctor == null ? null : MapToDto(doctor);
    }

    // Get doctor details
    public async Task<DoctorDetailsDto?> GetDoctorDetailsAsync(int id)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdWithDetailsAsync(id);

        if (doctor == null)
            return null;

        return new DoctorDetailsDto
        {
            Id = doctor.Id,
            FullName = doctor.User.FullName,
            ProfileImagePath = doctor.ProfileImagePath,
            LicenseNumber = doctor.LicenseNumber,
            SpecializationName = doctor.Specialization.Name,
            BranchName = doctor.Branch.Name,
            BranchCity = doctor.Branch.City,
            BranchAddress = doctor.Branch.Address,
            BranchPhone = doctor.Branch.Phone,
            ConsultationFee = doctor.ConsultationFee,
            YearsOfExperience = doctor.YearsOfExperience,
            Bio = doctor.Bio
        };
    }

    // Get all doctors
    public async Task<IEnumerable<DoctorDto>> GetAllDoctorsAsync()
    {
        var result = await _unitOfWork.Doctors.SearchAsync(
            searchTerm: null,
            specializationId: null,
            branchId: null,
            minFee: null,
            maxFee: null,
            minYearsOfExperience: null,
            approvedOnly: true,
            pageNumber: 1,
            pageSize: 100);

        return result.Items.Select(MapToDto);
    }

    // Create doctor
    public async Task<bool> CreateDoctorAsync(string userId, CreateDoctorDto dto)
    {
        if (await _unitOfWork.Doctors.IsLicenseNumberTakenAsync(dto.LicenseNumber))
            return false;

        var doctor = new Doctor
        {
            UserId = userId,
            SpecializationId = dto.SpecializationId,
            BranchId = dto.BranchId,
            LicenseNumber = dto.LicenseNumber,
            ConsultationFee = dto.ConsultationFee,
            YearsOfExperience = dto.YearsOfExperience,
            Bio = dto.Bio,
            ApprovalStatus = ApprovalStatus.Pending,
            SubmittedAt = DateTime.UtcNow
        };

        await _unitOfWork.Doctors.AddAsync(doctor);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Update doctor
    public async Task<bool> UpdateDoctorAsync(int id, UpdateDoctorDto dto)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(id);

        if (doctor == null)
            return false;

        doctor.SpecializationId = dto.SpecializationId;
        doctor.BranchId = dto.BranchId;
        doctor.ConsultationFee = dto.ConsultationFee;
        doctor.YearsOfExperience = dto.YearsOfExperience;
        doctor.Bio = dto.Bio;

        _unitOfWork.Doctors.Update(doctor);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Search doctors
    public async Task<IEnumerable<DoctorDto>> SearchDoctorsAsync(DoctorSearchDto searchDto)
    {
        if (searchDto.AvailableDate.HasValue != searchDto.AvailableTime.HasValue)
            throw new ArgumentException(
                "AvailableDate and AvailableTime must be provided together.");

        var result = await _unitOfWork.Doctors.SearchAsync(
            searchTerm: searchDto.SearchTerm,
            specializationId: searchDto.SpecializationId,
            branchId: searchDto.BranchId,
            minFee: searchDto.MinFee,
            maxFee: searchDto.MaxFee,
            minYearsOfExperience: searchDto.MinYearsOfExperience,
            availableDate: searchDto.AvailableDate,
            availableTime: searchDto.AvailableTime,
            approvedOnly: true,
            pageNumber: searchDto.PageNumber,
            pageSize: searchDto.PageSize);

        return result.Items.Select(MapToDto);
    }

    // Get doctor schedules
    public async Task<IEnumerable<DoctorScheduleDto>> GetDoctorSchedulesAsync(int doctorId)
    {
        var schedules = await _unitOfWork.Repository<DoctorSchedule>()
            .Query()
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId)
            .OrderBy(s => s.DayOfWeek)
            .ToListAsync();

        return schedules.Select(s => new DoctorScheduleDto
        {
            Id = s.Id,
            DayOfWeek = s.DayOfWeek,
            StartTime = s.StartTime,
            EndTime = s.EndTime,
            SlotDurationMinutes = s.SlotDurationMinutes,
            IsDayOff = s.IsDayOff
        });
    }

    // Add doctor schedule
    public async Task<bool> AddDoctorScheduleAsync(
        int doctorId, CreateDoctorScheduleDto dto)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId);

        if (doctor == null)
            return false;

        if (!dto.IsDayOff && dto.EndTime <= dto.StartTime)
            return false;

        var schedule = new DoctorSchedule
        {
            DoctorId = doctorId,
            DayOfWeek = dto.DayOfWeek,
            StartTime = dto.StartTime,
            EndTime = dto.EndTime,
            SlotDurationMinutes = dto.SlotDurationMinutes,
            IsDayOff = dto.IsDayOff
        };

        await _unitOfWork.Repository<DoctorSchedule>().AddAsync(schedule);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Update doctor schedule
    public async Task<bool> UpdateDoctorScheduleAsync(
        int scheduleId, UpdateDoctorScheduleDto dto)
    {
        var schedule = await _unitOfWork.Repository<DoctorSchedule>()
            .GetByIdAsync(scheduleId);

        if (schedule == null)
            return false;

        if (!dto.IsDayOff && dto.EndTime <= dto.StartTime)
            return false;

        schedule.DayOfWeek = dto.DayOfWeek;
        schedule.StartTime = dto.StartTime;
        schedule.EndTime = dto.EndTime;
        schedule.SlotDurationMinutes = dto.SlotDurationMinutes;
        schedule.IsDayOff = dto.IsDayOff;

        _unitOfWork.Repository<DoctorSchedule>().Update(schedule);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Delete doctor schedule
    public async Task<bool> DeleteDoctorScheduleAsync(int scheduleId)
    {
        var schedule = await _unitOfWork.Repository<DoctorSchedule>()
            .GetByIdAsync(scheduleId);

        if (schedule == null)
            return false;

        _unitOfWork.Repository<DoctorSchedule>().Remove(schedule);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Get doctor vacations
    public async Task<IEnumerable<DoctorVacationDto>> GetDoctorVacationsAsync(int doctorId)
    {
        var vacations = await _unitOfWork.Repository<DoctorVacation>()
            .Query()
            .AsNoTracking()
            .Where(v => v.DoctorId == doctorId)
            .OrderBy(v => v.StartDate)
            .ToListAsync();

        return vacations.Select(v => new DoctorVacationDto
        {
            Id = v.Id,
            StartDate = v.StartDate,
            EndDate = v.EndDate,
            Reason = v.Reason
        });
    }

    // Add doctor vacation
    public async Task<bool> AddDoctorVacationAsync(
        int doctorId, CreateDoctorVacationDto dto)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId);

        if (doctor == null)
            return false;

        if (dto.EndDate.Date < dto.StartDate.Date)
            return false;

        var vacation = new DoctorVacation
        {
            DoctorId = doctorId,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            Reason = dto.Reason
        };

        await _unitOfWork.Repository<DoctorVacation>().AddAsync(vacation);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Delete doctor vacation
    public async Task<bool> DeleteDoctorVacationAsync(int vacationId)
    {
        var vacation = await _unitOfWork.Repository<DoctorVacation>()
            .GetByIdAsync(vacationId);

        if (vacation == null)
            return false;

        _unitOfWork.Repository<DoctorVacation>().Remove(vacation);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Approve or reject doctor
    public async Task<bool> ApproveOrRejectDoctorAsync(
        int doctorId, DoctorApprovalDto dto)
    {
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId);

        if (doctor == null)
            return false;

        doctor.ApprovalStatus = dto.Status;

        doctor.ApprovedAt = dto.Status == ApprovalStatus.Approved
            ? DateTime.UtcNow
            : null;

        _unitOfWork.Doctors.Update(doctor);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    // Get available slots for a doctor

    public async Task<IEnumerable<DoctorSlotDto>> GetAvailableSlotsAsync(
        int doctorId,
        DateTime start,
        DateTime end)
    {
        if (end <= start)
            throw new ArgumentException("End date must be after start date.");

        // Check if doctor exists
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId);

        if (doctor == null)
            return Enumerable.Empty<DoctorSlotDto>();

        var firstDate = start.Date;
        var lastDate = end.Date;

        // Get doctor's working hours
        var schedules = await _unitOfWork.Repository<DoctorSchedule>()
            .Query()
            .AsNoTracking()
            .Where(s => s.DoctorId == doctorId && !s.IsDayOff)
            .ToListAsync();

        // Get doctor's vacations
        var vacations = await _unitOfWork.Repository<DoctorVacation>()
            .Query()
            .AsNoTracking()
            .Where(v => v.DoctorId == doctorId &&
                        v.StartDate < end &&
                        v.EndDate >= firstDate)
            .ToListAsync();

        // Get existing appointments
        var appointments = await _unitOfWork.Repository<Appointment>()
            .Query()
            .AsNoTracking()
            .Where(a =>
                a.DoctorId == doctorId &&
                a.AppointmentDate >= firstDate &&
                a.AppointmentDate < end &&
                (a.Status == AppointmentStatus.Pending ||
                 a.Status == AppointmentStatus.Confirmed))
            .ToListAsync();

        var availableSlots = new List<DoctorSlotDto>();

        // Generate slots for each date in the requested range
        for (var date = firstDate; date < end; date = date.AddDays(1))
        {
            // Skip dates that overlap with a vacation
            bool isVacation = vacations.Any(v =>
                v.StartDate.Date <= date &&
                v.EndDate.Date >= date);

            if (isVacation)
                continue;

            // Get working schedules for this day
            var dailySchedules = schedules
                .Where(s => s.DayOfWeek == date.DayOfWeek);

            foreach (var schedule in dailySchedules)
            {
                var slotDuration = schedule.SlotDurationMinutes;

                if (slotDuration <= 0)
                    continue;

                var slotStart = date.Add(schedule.StartTime);
                var workingEnd = date.Add(schedule.EndTime);

                while (slotStart.AddMinutes(slotDuration) <= workingEnd)
                {
                    var slotEnd = slotStart.AddMinutes(slotDuration);

                    // Skip slots outside the requested date/time range
                    if (slotStart >= start && slotEnd <= end)
                    {
                        var hasConflict = appointments.Any(a =>
                            a.AppointmentDate.Date == date &&
                            a.StartTime < slotEnd.TimeOfDay &&
                            a.EndTime > slotStart.TimeOfDay);

                        if (!hasConflict)
                        {
                            availableSlots.Add(new DoctorSlotDto
                            {
                                Title = "Available",
                                Start = slotStart,
                                End = slotEnd,
                                IsAvailable = true
                            });
                        }
                    }

                    slotStart = slotEnd;
                }
            }
        }

        return availableSlots
            .OrderBy(s => s.Start)
            .ToList();
    }


    // Mapping
    private static DoctorDto MapToDto(Doctor doctor)
    {
        return new DoctorDto
        {
            Id = doctor.Id,
            FullName = doctor.User.FullName,
            ProfileImagePath = doctor.ProfileImagePath,
            SpecializationName = doctor.Specialization.Name,
            BranchName = doctor.Branch.Name,
            BranchCity = doctor.Branch.City,
            ConsultationFee = doctor.ConsultationFee,
            YearsOfExperience = doctor.YearsOfExperience,
            Bio = doctor.Bio
        };
    }
}
