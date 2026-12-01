namespace MediCare.Services.DTOs.Admin;

public sealed class SpecializationDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public int DoctorsCount { get; set; }
}
