
using MediCare.Data.Models.Entities;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Services.DTOs.Prescription;
using MediCare.Services.DTOs.PrescriptionItem;
using MediCare.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Services.Implementations;

public class PrescriptionService(IUnitOfWork unitOfWork) : IPrescriptionService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;

    public async Task<PrescriptionDto?> GetPrescriptionByIdAsync(int id)
    {
        var prescription = await GetPrescriptionQuery()
            .FirstOrDefaultAsync(p => p.Id == id);

        return prescription == null ? null : MapToDto(prescription);
    }

    public async Task<PrescriptionDetailsDto?> GetPrescriptionDetailsAsync(int id)
    {
        var prescription = await GetPrescriptionQuery()
            .FirstOrDefaultAsync(p => p.Id == id);

        if (prescription == null)
            return null;

        return new PrescriptionDetailsDto
        {
            Id = prescription.Id,
            PrescriptionNumber = prescription.PrescriptionNumber,
            MedicalRecordId = prescription.MedicalRecordId,
            PatientId = prescription.PatientId,
            PatientName = prescription.Patient.User.FullName,
            DoctorId = prescription.DoctorId,
            DoctorName = prescription.Doctor.User.FullName,
            IssuedDate = prescription.IssuedDate,
            Diagnosis = prescription.Diagnosis,
            Notes = prescription.Notes,
            Items = prescription.Items.Select(MapItemToDto).ToList()
        };
    }

    public async Task<IEnumerable<PrescriptionDto>> GetPatientPrescriptionsAsync(int patientId)
    {
        var prescriptions = await GetPrescriptionQuery()
            .Where(p => p.PatientId == patientId)
            .OrderByDescending(p => p.IssuedDate)
            .ToListAsync();

        return prescriptions.Select(MapToDto);
    }

    public async Task<IEnumerable<PrescriptionDto>> GetDoctorPrescriptionsAsync(int doctorId)
    {
        var prescriptions = await GetPrescriptionQuery()
            .Where(p => p.DoctorId == doctorId)
            .OrderByDescending(p => p.IssuedDate)
            .ToListAsync();

        return prescriptions.Select(MapToDto);
    }

    public async Task<bool> CreatePrescriptionAsync(
        int patientId,
        int doctorId,
        CreatePrescriptionDto dto)
    {
        var medicalRecord = await _unitOfWork.Repository<MedicalRecord>()
            .GetByIdAsync(dto.MedicalRecordId);

        if (medicalRecord == null ||
            medicalRecord.PatientId != patientId ||
            medicalRecord.DoctorId != doctorId)
            return false;

        var prescription = new Prescription
        {
            PrescriptionNumber = $"RX-{Guid.NewGuid():N}"[..30],
            MedicalRecordId = dto.MedicalRecordId,
            PatientId = patientId,
            DoctorId = doctorId,
            IssuedDate = DateTime.UtcNow,
            Diagnosis = dto.Diagnosis,
            Notes = dto.Notes,
            Items = dto.Items.Select(item => new PrescriptionItem
            {
                MedicationName = item.MedicationName,
                Dosage = item.Dosage,
                Frequency = item.Frequency,
                Duration = item.Duration
            }).ToList()
        };

        await _unitOfWork.Repository<Prescription>().AddAsync(prescription);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UpdatePrescriptionAsync(
        int id,
        UpdatePrescriptionDto dto)
    {
        var prescription = await _unitOfWork.Repository<Prescription>()
            .GetByIdAsync(id);

        if (prescription == null)
            return false;

        prescription.Diagnosis = dto.Diagnosis;
        prescription.Notes = dto.Notes;

        _unitOfWork.Repository<Prescription>().Update(prescription);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeletePrescriptionAsync(int id)
    {
        var prescription = await _unitOfWork.Repository<Prescription>()
            .GetByIdAsync(id);

        if (prescription == null)
            return false;

        _unitOfWork.Repository<Prescription>().Remove(prescription);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> AddItemAsync(
        int prescriptionId,
        CreatePrescriptionItemDto dto)
    {
        var prescription = await _unitOfWork.Repository<Prescription>()
            .GetByIdAsync(prescriptionId);

        if (prescription == null)
            return false;

        var item = new PrescriptionItem
        {
            PrescriptionId = prescriptionId,
            MedicationName = dto.MedicationName,
            Dosage = dto.Dosage,
            Frequency = dto.Frequency,
            Duration = dto.Duration
        };

        await _unitOfWork.Repository<PrescriptionItem>().AddAsync(item);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> UpdateItemAsync(
        int itemId,
        UpdatePrescriptionItemDto dto)
    {
        var item = await _unitOfWork.Repository<PrescriptionItem>()
            .GetByIdAsync(itemId);

        if (item == null)
            return false;

        item.MedicationName = dto.MedicationName;
        item.Dosage = dto.Dosage;
        item.Frequency = dto.Frequency;
        item.Duration = dto.Duration;

        _unitOfWork.Repository<PrescriptionItem>().Update(item);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    public async Task<bool> DeleteItemAsync(int itemId)
    {
        var item = await _unitOfWork.Repository<PrescriptionItem>()
            .GetByIdAsync(itemId);

        if (item == null)
            return false;

        _unitOfWork.Repository<PrescriptionItem>().Remove(item);
        await _unitOfWork.SaveChangesAsync();

        return true;
    }

    private IQueryable<Prescription> GetPrescriptionQuery()
    {
        return _unitOfWork.Repository<Prescription>()
            .Query()
            .Include(p => p.Patient)
                .ThenInclude(p => p.User)
            .Include(p => p.Doctor)
                .ThenInclude(d => d.User)
            .Include(p => p.Items);
    }

    private static PrescriptionDto MapToDto(Prescription prescription)
    {
        return new PrescriptionDto
        {
            Id = prescription.Id,
            PrescriptionNumber = prescription.PrescriptionNumber,
            PatientName = prescription.Patient.User.FullName,
            DoctorName = prescription.Doctor.User.FullName,
            IssuedDate = prescription.IssuedDate,
            Diagnosis = prescription.Diagnosis
        };
    }

    private static PrescriptionItemDto MapItemToDto(PrescriptionItem item)
    {
        return new PrescriptionItemDto
        {
            Id = item.Id,
            MedicationName = item.MedicationName,
            Dosage = item.Dosage,
            Frequency = item.Frequency,
            Duration = item.Duration
        };
    }
}
