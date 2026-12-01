
using MediCare.Data.Models.Entities;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.MedicalDocument;
using MediCare.Services.DTOs.MedicalRecord;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations;

public class MedicalRecordService(IUnitOfWork unitOfWork) : IMedicalRecordService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<MedicalRecordDto?> GetMedicalRecordByIdAsync(int id)
    {
        var record = await _unitOfWork.Repository<MedicalRecord>()
            .Query()
            .Include(m => m.Patient)
                .ThenInclude(p => p.User)
            .Include(m => m.Doctor)
                .ThenInclude(d => d.User)
            .FirstOrDefaultAsync(m => m.Id == id);

        return record == null ? null : MapToDto(record);
    }

    public async Task<MedicalRecordDetailsDto?> GetMedicalRecordDetailsAsync(int id)
    {
        var record = await _unitOfWork.Repository<MedicalRecord>()
            .Query()
            .Include(m => m.Patient)
                .ThenInclude(p => p.User)
            .Include(m => m.Doctor)
                .ThenInclude(d => d.User)
            .Include(m => m.Documents)
            .FirstOrDefaultAsync(m => m.Id == id);

        if (record == null)
            return null;

        return new MedicalRecordDetailsDto
        {
            Id = record.Id,
            PatientId = record.PatientId,
            PatientName = record.Patient.User.FullName,
            DoctorId = record.DoctorId,
            DoctorName = record.Doctor.User.FullName,
            AppointmentId = record.AppointmentId,
            VisitDate = record.VisitDate,
            Symptoms = record.Symptoms,
            Diagnosis = record.Diagnosis,
            TreatmentNotes = record.TreatmentNotes,
            Documents = record.Documents.Select(d => new MedicalDocumentDto
            {
                Id = d.Id,
                FileName = d.FileName,
                ContentType = d.ContentType,
                DocumentType = d.DocumentType,
                UploadedAt = d.UploadedAt
            }).ToList()
        };
    }

    public async Task<IEnumerable<MedicalRecordDto>> GetPatientMedicalRecordsAsync(int patientId)
    {
        var records = await _unitOfWork.Repository<MedicalRecord>()
            .Query()
            .Include(m => m.Patient)
                .ThenInclude(p => p.User)
            .Include(m => m.Doctor)
                .ThenInclude(d => d.User)
            .Where(m => m.PatientId == patientId)
            .OrderByDescending(m => m.VisitDate)
            .ToListAsync();

        return records.Select(MapToDto);
    }

    public async Task<IEnumerable<MedicalRecordDto>> GetDoctorMedicalRecordsAsync(int doctorId)
    {
        var records = await _unitOfWork.Repository<MedicalRecord>()
            .Query()
            .Include(m => m.Patient)
                .ThenInclude(p => p.User)
            .Include(m => m.Doctor)
                .ThenInclude(d => d.User)
            .Where(m => m.DoctorId == doctorId)
            .OrderByDescending(m => m.VisitDate)
            .ToListAsync();

        return records.Select(MapToDto);
    }

    public async Task<bool> CreateMedicalRecordAsync(
        int patientId,
        int doctorId,
        CreateMedicalRecordDto dto)
    {
        var patient = await _unitOfWork.Patients.GetByIdAsync(patientId);
        var doctor = await _unitOfWork.Doctors.GetByIdAsync(doctorId);

        if (patient == null || doctor == null)
            return false;

        if (dto.AppointmentId.HasValue)
        {
            var appointment = await _unitOfWork.Appointments
                .GetByIdAsync(dto.AppointmentId.Value);

            if (appointment == null ||
                appointment.PatientId != patientId ||
                appointment.DoctorId != doctorId)
                return false;
        }

        var record = new MedicalRecord
        {
            PatientId = patientId,
            DoctorId = doctorId,
            AppointmentId = dto.AppointmentId,
            VisitDate = DateTime.UtcNow,
            Symptoms = dto.Symptoms,
            Diagnosis = dto.Diagnosis,
            TreatmentNotes = dto.TreatmentNotes
        };

        await _unitOfWork.Repository<MedicalRecord>().AddAsync(record);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UpdateMedicalRecordAsync(
        int id,
        UpdateMedicalRecordDto dto)
    {
        var record = await _unitOfWork.Repository<MedicalRecord>()
            .GetByIdAsync(id);

        if (record == null)
            return false;

        record.Symptoms = dto.Symptoms;
        record.Diagnosis = dto.Diagnosis;
        record.TreatmentNotes = dto.TreatmentNotes;

        _unitOfWork.Repository<MedicalRecord>().Update(record);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeleteMedicalRecordAsync(int id)
    {
        var record = await _unitOfWork.Repository<MedicalRecord>()
            .GetByIdAsync(id);

        if (record == null)
            return false;

        _unitOfWork.Repository<MedicalRecord>().Remove(record);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    private static MedicalRecordDto MapToDto(MedicalRecord record)
    {
        return new MedicalRecordDto
        {
            Id = record.Id,
            PatientName = record.Patient.User.FullName,
            DoctorName = record.Doctor.User.FullName,
            VisitDate = record.VisitDate,
            Diagnosis = record.Diagnosis
        };
    }
}
