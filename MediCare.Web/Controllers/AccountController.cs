using MediCare.Data.Models;
using MediCare.Data.Models.Enums;
using MediCare.Services.DTOs.Account;
using MediCare.Services.DTOs.Doctor;
using MediCare.Services.DTOs.Patient;
using MediCare.Services.Interfaces;
using MediCare.Web.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MediCare.Web.Infrastructure.Localization;
using Microsoft.Extensions.Localization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MediCare.Web.Controllers;

public class AccountController(
    IAccountService accountService,
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IWebHostEnvironment environment,
    IActionDescriptorCollectionProvider actionDescriptors,
    ILogger<AccountController> logger,
    IStringLocalizer<SharedResource> L) : Controller
{
    private static readonly string[] AllowedPhotoExtensions = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB

    // ---------- Login ----------

    [HttpGet, AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToLocal(returnUrl) ?? RedirectToRoleHome();

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var user = await userManager.FindByEmailAsync(model.Email);
        if (user is null)
        {
            ModelState.AddModelError(string.Empty, L["Invalid email or password."]);
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            user, model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            logger.LogInformation("User {UserId} signed in.", user.Id);
            var roles = await userManager.GetRolesAsync(user);
            return RedirectToLocal(model.ReturnUrl) ?? RedirectToRoleHome(roles);
        }

        if (result.IsNotAllowed)
        {
            // Password was correct, but ApprovedUserConfirmation refused the sign-in.
            var message = await accountService.GetAccessAsync(user) switch
            {
                AccountAccess.PendingApproval => L["Your account is waiting for admin approval."],
                AccountAccess.Rejected => L["Your registration was rejected. Please contact the clinic."],
                _ => L["This account has been deactivated. Please contact the clinic."]
            };
            ModelState.AddModelError(string.Empty, message);
        }
        else if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, L["Too many failed attempts. Try again in 15 minutes."]);
        }
        else
        {
            ModelState.AddModelError(string.Empty, L["Invalid email or password."]);
        }

        return View(model);
    }

    // ---------- Register: Patient ----------

    [HttpGet, AllowAnonymous]
    public IActionResult RegisterPatient() => View(new RegisterPatientViewModel());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterPatient(RegisterPatientViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var result = await accountService.RegisterPatientAsync(ToUserDto(model), new CreatePatientDto
        {
            DateOfBirth = model.DateOfBirth!.Value,
            Gender = model.Gender!.Value
        });

        if (!result.Succeeded)
        {
            AddErrors(result);
            return View(model);
        }

        logger.LogInformation("Registered patient {UserId}.", result.User!.Id);
        await signInManager.SignInAsync(result.User!, isPersistent: false);
        return RedirectToRoleHome([Roles.Patient]);
    }

    // ---------- Register: Doctor ----------

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> RegisterDoctor()
    {
        var model = new RegisterDoctorViewModel();
        await FillLookupsAsync(model);
        return View(model);
    }

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterDoctor(RegisterDoctorViewModel model)
    {
        ValidatePhoto(model.Photo);
        if (!ModelState.IsValid)
        {
            await FillLookupsAsync(model);
            return View(model);
        }

        var photoPath = await SavePhotoAsync(model.Photo);

        var result = await accountService.RegisterDoctorAsync(ToUserDto(model), new CreateDoctorDto
        {
            SpecializationId = model.SpecializationId!.Value,
            BranchId = model.BranchId!.Value,
            LicenseNumber = model.LicenseNumber,
            ConsultationFee = model.ConsultationFee!.Value,
            YearsOfExperience = model.YearsOfExperience,
            Bio = model.Bio
        }, photoPath);

        if (!result.Succeeded)
        {
            DeletePhoto(photoPath);
            AddErrors(result);
            await FillLookupsAsync(model);
            return View(model);
        }

        // Not signed in: the doctor waits for admin approval (T27).
        logger.LogInformation("Registered doctor {UserId} (pending approval).", result.User!.Id);
        TempData["StatusMessage"] = L["Registration received. You can sign in after an admin approves your account."].Value;
        return RedirectToAction(nameof(Login));
    }

    // ---------- Logout / Access denied ----------

    [HttpPost, Authorize, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [HttpGet, AllowAnonymous]
    public IActionResult AccessDenied() => View();

    // ---------- Helpers ----------

    private static RegisterUserDto ToUserDto(RegisterViewModelBase model) => new()
    {
        FullName = model.FullName,
        Email = model.Email,
        PhoneNumber = model.PhoneNumber,
        Password = model.Password
    };

    private void AddErrors(RegistrationResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(error.Field ?? string.Empty, L.Translate(error.Message));
    }

    private async Task FillLookupsAsync(RegisterDoctorViewModel model)
    {
        var lookups = await accountService.GetRegistrationLookupsAsync();
        model.Specializations = lookups.Specializations.Select(s => new SelectListItem(L[s.Name], s.Id.ToString()));
        model.Branches = lookups.Branches.Select(b => new SelectListItem(TranslatePlace(b.Name), b.Id.ToString()));
    }

    // Photos are stored under wwwroot/uploads/doctors for now; T24/T29 move files to Blob Storage.
    private void ValidatePhoto(IFormFile? photo)
    {
        if (photo is null || photo.Length == 0)
            return;

        if (!AllowedPhotoExtensions.Contains(Path.GetExtension(photo.FileName).ToLowerInvariant()))
            ModelState.AddModelError(nameof(RegisterDoctorViewModel.Photo), L["Photo must be JPG, PNG or WEBP."]);
        else if (photo.Length > MaxPhotoBytes)
            ModelState.AddModelError(nameof(RegisterDoctorViewModel.Photo), L["Photo must be 2 MB or smaller."]);
    }

    // WebRootPath is null when the wwwroot folder doesn't exist yet.
    private string WebRoot => environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");

    private async Task<string?> SavePhotoAsync(IFormFile? photo)
    {
        if (photo is null || photo.Length == 0)
            return null;

        var folder = Path.Combine(WebRoot, "uploads", "doctors");
        Directory.CreateDirectory(folder);

        // Random file name: never trust the uploaded name.
        var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(photo.FileName).ToLowerInvariant()}";
        await using (var stream = System.IO.File.Create(Path.Combine(folder, fileName)))
            await photo.CopyToAsync(stream);

        return $"/uploads/doctors/{fileName}";
    }

    private void DeletePhoto(string? webPath)
    {
        if (webPath is null)
            return;

        var fullPath = Path.Combine(WebRoot, webPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(fullPath))
            System.IO.File.Delete(fullPath);
    }

    // "Downtown - Cairo" -> each part translated.
    private string TranslatePlace(string name) => string.Join(" - ", name.Split(" - ").Select(p => L[p].Value));

    private IActionResult? RedirectToLocal(string? returnUrl)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : null;

    private IActionResult RedirectToRoleHome(IEnumerable<string>? roles = null)
    {
        roles ??= new[] { Roles.Admin, Roles.Doctor, Roles.Patient }.Where(User.IsInRole);

        var target = roles.Contains(Roles.Admin) ? "AdminDashboard"   // T31
            : roles.Contains(Roles.Doctor) ? "DoctorDashboard"
            : roles.Contains(Roles.Patient) ? "Patient"
            : "Home";

        // Doctor → DoctorDashboard (T21), Admin → AdminDashboard (T31). Patient's page arrives with T19/T30; until a MediCare controller with an
        // Index action is merged, that role lands on Home instead of a 404.
        if (!HasIndexAction(target))
            target = "Home";

        return RedirectToAction("Index", target);
    }

    private bool HasIndexAction(string controller) =>
        actionDescriptors.ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Any(a => a.ControllerName == controller
                      && a.ActionName == "Index"
                      && a.ControllerTypeInfo.Namespace == typeof(AccountController).Namespace);
}
