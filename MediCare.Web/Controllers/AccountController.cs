using MediCare.Data.Entities;
using MediCare.Data.Enums;
using MediCare.Data.Identity;
using MediCare.Web.Models.Account;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace MediCare.Web.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IActionDescriptorCollectionProvider actionDescriptors,
    ILogger<AccountController> logger) : Controller
{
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
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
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
            // ApprovedUserConfirmation blocks everyone who is not Active.
            ModelState.AddModelError(string.Empty, user.Status == AccountStatus.Rejected
                ? "Your registration was rejected. Please contact the clinic."
                : "Your account is waiting for admin approval.");
        }
        else if (result.IsLockedOut)
        {
            ModelState.AddModelError(string.Empty, "This account is locked. Try again later or contact the clinic.");
        }
        else
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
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

        var user = NewUser(model, AccountStatus.Active);
        if (!await CreateUserInRoleAsync(user, model.Password, AppRoles.Patient))
            return View(model);

        // TODO(T06/T11): create the Patient profile row (DateOfBirth, medical history, ...)
        // through PatientService once the Patient entity exists.

        await signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToRoleHome([AppRoles.Patient]);
    }

    // ---------- Register: Doctor ----------

    [HttpGet, AllowAnonymous]
    public IActionResult RegisterDoctor() => View(new RegisterDoctorViewModel());

    [HttpPost, AllowAnonymous, ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterDoctor(RegisterDoctorViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        // Doctors are not signed in: they stay Pending until an admin approves them.
        var user = NewUser(model, AccountStatus.Pending);
        if (!await CreateUserInRoleAsync(user, model.Password, AppRoles.Doctor))
            return View(model);

        // TODO(T06/T11): create the Doctor profile row (SpecializationId, LicenseNumber,
        // ConsultationFee, photo upload) through DoctorService once the Doctor entity exists.

        TempData["StatusMessage"] = "Registration received. You can sign in after an admin approves your account.";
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

    private static ApplicationUser NewUser(RegisterViewModelBase model, AccountStatus status) => new()
    {
        UserName = model.Email,
        Email = model.Email,
        PhoneNumber = model.PhoneNumber,
        FullName = model.FullName.Trim(),
        Status = status
    };

    /// <summary>Creates the user and adds the role; deletes the user if the role step fails.</summary>
    private async Task<bool> CreateUserInRoleAsync(ApplicationUser user, string password, string role)
    {
        var created = await userManager.CreateAsync(user, password);
        if (!created.Succeeded)
        {
            AddErrors(created);
            return false;
        }

        var addedToRole = await userManager.AddToRoleAsync(user, role);
        if (!addedToRole.Succeeded)
        {
            await userManager.DeleteAsync(user);
            AddErrors(addedToRole);
            return false;
        }

        logger.LogInformation("Registered user {UserId} as {Role}.", user.Id, role);
        return true;
    }

    private void AddErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
            ModelState.AddModelError(string.Empty, error.Description);
    }

    private IActionResult? RedirectToLocal(string? returnUrl)
        => !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl) : null;

    private IActionResult RedirectToRoleHome(IEnumerable<string>? roles = null)
    {
        roles ??= AppRoles.All.Where(User.IsInRole);

        var target = roles.Contains(AppRoles.Admin) ? "Admin"
            : roles.Contains(AppRoles.Doctor) ? "DoctorDashboard"
            : roles.Contains(AppRoles.Patient) ? "Patient"
            : "Home";

        // The role dashboards arrive later (T19/T21/T31); until a controller with an
        // Index action is merged, that role lands on Home instead of a 404.
        if (!HasIndexAction(target))
            target = "Home";

        return RedirectToAction("Index", target);
    }

    private bool HasIndexAction(string controller) =>
        actionDescriptors.ActionDescriptors.Items
            .OfType<ControllerActionDescriptor>()
            .Any(a => a.ControllerName == controller && a.ActionName == "Index");
}
