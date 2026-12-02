namespace MediCare.Web.Models.Home;

/// <summary>Landing page (T08 design): real doctors with their next free slot.</summary>
public class HomeViewModel
{
    public IReadOnlyList<HomeDoctor> Doctors { get; init; } = [];
    public IReadOnlyList<string> Specializations { get; init; } = [];
    public IReadOnlyList<string> Branches { get; init; } = [];
    public DateTime Today { get; init; }

    /// <summary>Doctors with the earliest free slot, for the "Next available" card.</summary>
    public IEnumerable<HomeDoctor> NextAvailable => Doctors
        .Where(d => d.NextSlot is not null)
        .OrderBy(d => d.NextSlot)
        .Take(3);

    public decimal MaxFee => Doctors.Count == 0 ? 0 : Doctors.Max(d => d.Fee);
}

public record HomeDoctor(
    int Id,
    string Name,
    string Specialization,
    string Branch,
    string City,
    int YearsOfExperience,
    decimal Fee,
    string? PhotoPath,
    DateTime? NextSlot,
    IReadOnlyList<DateTime> FreeDays)
{
    public string Initials => string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));
}
