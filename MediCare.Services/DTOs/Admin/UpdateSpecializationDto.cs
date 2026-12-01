namespace MediCare.Services.DTOs.Admin;

public sealed class UpdateSpecializationDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
}
