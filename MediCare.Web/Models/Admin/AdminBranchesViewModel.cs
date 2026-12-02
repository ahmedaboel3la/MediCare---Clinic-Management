using System.ComponentModel.DataAnnotations;

namespace MediCare.Web.Models.Admin;

/// <summary>Admin → Branches: list (with doctor counts) + the "Add branch" form.</summary>
public class AdminBranchesViewModel
{
    public IReadOnlyList<BranchRow> Branches { get; init; } = [];
    public BranchInput NewBranch { get; init; } = new();
}

public record BranchRow(int Id, string Name, string City, string Address, string? Phone, int DoctorsCount);

public class BranchInput
{
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(100)]
    public string City { get; set; } = string.Empty;

    [Required, StringLength(250)]
    public string Address { get; set; } = string.Empty;

    [StringLength(20), Phone]
    public string? Phone { get; set; }
}
