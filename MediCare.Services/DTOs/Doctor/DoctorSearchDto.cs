
namespace MediCare.Services.DTOs.Doctor;

public class DoctorSearchDto
{
    public string? SearchTerm { get; set; }

    public int? SpecializationId { get; set; }

    public int? BranchId { get; set; }

    public decimal? MinFee { get; set; }

    public decimal? MaxFee { get; set; }

    public int? MinYearsOfExperience { get; set; }

    public DateTime? AvailableDate { get; set; }

    public TimeSpan? AvailableTime { get; set; }

    public int PageNumber { get; set; } = 1;

    public int PageSize { get; set; } = 10;
}
