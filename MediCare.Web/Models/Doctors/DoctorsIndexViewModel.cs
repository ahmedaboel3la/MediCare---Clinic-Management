using MediCare.Services.DTOs.Doctor;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Models.Doctors;

/// <summary>Doctors listing page: the current filters, the results and the dropdown options.</summary>
public class DoctorsIndexViewModel
{
    public DoctorSearchDto Filters { get; init; } = new();
    public IReadOnlyList<DoctorDto> Doctors { get; init; } = [];

    public IEnumerable<SelectListItem> Specializations { get; init; } = [];
    public IEnumerable<SelectListItem> Branches { get; init; } = [];

    public bool HasPreviousPage => Filters.PageNumber > 1;

    // IDoctorService returns one page without a total count, so a full page means "maybe more".
    public bool HasNextPage => Doctors.Count == Filters.PageSize;
}
