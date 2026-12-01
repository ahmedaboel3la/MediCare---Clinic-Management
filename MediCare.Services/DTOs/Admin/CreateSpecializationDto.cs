namespace MediCare.Services.DTOs.Admin;

public sealed class CreateSpecializationDto
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
}
