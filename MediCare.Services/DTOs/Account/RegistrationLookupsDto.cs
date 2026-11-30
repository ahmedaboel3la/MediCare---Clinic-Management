namespace MediCare.Services.DTOs.Account;

public record LookupItemDto(int Id, string Name);

/// <summary>Dropdown data for the doctor registration form.</summary>
public class RegistrationLookupsDto
{
    public List<LookupItemDto> Specializations { get; init; } = [];
    public List<LookupItemDto> Branches { get; init; } = [];
}
