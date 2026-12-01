namespace MediCare.Services.DTOs.Admin;

public sealed class ClinicSettingDto
{
    public int Id { get; set; }
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
}
