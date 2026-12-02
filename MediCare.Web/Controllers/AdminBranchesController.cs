using MediCare.Data.Models.Entities;
using MediCare.Data.Models.Enums;
using MediCare.Data.Repositories.Interfaces;
using MediCare.Web.Models.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;
using Microsoft.EntityFrameworkCore;

namespace MediCare.Web.Controllers;

/// <summary>
/// Admin → Branches (closes the "branches have no admin screen" gap).
/// Same look and flow as AdminDashboard → Specializations. URLs live under /AdminDashboard/Branches.
/// A branch with doctors can be edited but not deleted (Doctor → Branch is Restrict in the database).
/// </summary>
[Authorize(Roles = Roles.Admin)]
[Route("AdminDashboard/Branches")]
public class AdminBranchesController(IUnitOfWork unitOfWork, IStringLocalizer<SharedResource> L) : Controller
{
    private IGenericRepository<Branch> Branches => unitOfWork.Repository<Branch>();

    [HttpGet("")]
    public async Task<IActionResult> Index() => View(new AdminBranchesViewModel { Branches = await LoadAsync() });

    [HttpPost("Create"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(Prefix = "NewBranch")] BranchInput input)
    {
        if (!ModelState.IsValid)
            return View(nameof(Index), new AdminBranchesViewModel { Branches = await LoadAsync(), NewBranch = input });

        if (await Branches.AnyAsync(b => b.Name == input.Name.Trim() && b.City == input.City.Trim()))
            return Flash("Error", L["A branch called \"{0}\" already exists in {1}.", input.Name.Trim(), input.City.Trim()]);

        var branch = new Branch();
        Apply(branch, input);
        await Branches.AddAsync(branch);
        await unitOfWork.SaveChangesAsync();

        return Flash("Success", L["Branch \"{0}\" added. Doctors can now choose it when they register.", branch.Name]);
    }

    [HttpPost("{id:int}/Update"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(int id, BranchInput input)
    {
        if (!ModelState.IsValid)
            return Flash("Error", L["Name, city and address are required (phone is optional)."]);

        var branch = await Branches.GetByIdAsync(id);
        if (branch is null)
            return NotFound();

        Apply(branch, input);
        await unitOfWork.SaveChangesAsync();
        return Flash("Success", L["Branch updated."]);
    }

    [HttpPost("{id:int}/Delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var branch = await Branches.GetByIdAsync(id);
        if (branch is null)
            return NotFound();

        if (await unitOfWork.Doctors.AnyAsync(d => d.BranchId == id))
            return Flash("Error", L["This branch still has doctors, so it can't be deleted."]);

        Branches.Remove(branch);
        await unitOfWork.SaveChangesAsync();
        return Flash("Success", L["Branch \"{0}\" deleted.", branch.Name]);
    }

    private async Task<IReadOnlyList<BranchRow>> LoadAsync()
        => await Branches.Query()
            .AsNoTracking()
            .OrderBy(b => b.City).ThenBy(b => b.Name)
            .Select(b => new BranchRow(b.Id, b.Name, b.City, b.Address, b.Phone, b.Doctors.Count))
            .ToListAsync();

    private static void Apply(Branch branch, BranchInput input)
    {
        branch.Name = input.Name.Trim();
        branch.City = input.City.Trim();
        branch.Address = input.Address.Trim();
        branch.Phone = string.IsNullOrWhiteSpace(input.Phone) ? null : input.Phone.Trim();
    }

    private IActionResult Flash(string key, string message)
    {
        TempData[key] = message;
        return RedirectToAction(nameof(Index));
    }
}
