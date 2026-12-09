using FoodBridge.Web.Models;
using FoodBridge.Web.Services;
using FoodBridge.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace FoodBridge.Web.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager) : Controller
{
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToRoleHome();

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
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

        if (!user.IsActive)
        {
            ModelState.AddModelError(string.Empty, "This account has been suspended by an administrator.");
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(user, model.Password, model.RememberMe, lockoutOnFailure: true);
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
            return Redirect(model.ReturnUrl);

        return RedirectToRoleHome(user.Role);
    }

    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToRoleHome();

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (model.Role == UserRole.Admin)
        {
            ModelState.AddModelError(nameof(model.Role), "Administrator accounts cannot be self-registered.");
        }

        if (!ModelState.IsValid)
            return View(model);

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            Role = model.Role,
            OrganizationName = string.IsNullOrWhiteSpace(model.OrganizationName) ? null : model.OrganizationName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim(),
            Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim(),
            DefaultLocation = (model.Latitude.HasValue && model.Longitude.HasValue)
                ? GeospatialService.CreatePoint(model.Latitude.Value, model.Longitude.Value)
                : null,
            IsVerified = false,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var error in createResult.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            return View(model);
        }

        await userManager.AddToRoleAsync(user, user.Role.ToString());
        await signInManager.SignInAsync(user, isPersistent: false);

        TempData["SuccessMessage"] = $"Welcome to FoodBridge, {user.FullName}! Your {user.Role} account is ready.";
        return RedirectToRoleHome(user.Role);
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        return View(new ProfileViewModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Role = user.Role,
            IsVerified = user.IsVerified,
            OrganizationName = user.OrganizationName,
            PhoneNumber = user.PhoneNumber,
            Address = user.Address,
            Latitude = user.Latitude,
            Longitude = user.Longitude
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Profile(ProfileViewModel model)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        model.Email = user.Email ?? string.Empty;
        model.Role = user.Role;
        model.IsVerified = user.IsVerified;

        if (!ModelState.IsValid)
            return View(model);

        user.FullName = model.FullName.Trim();
        user.OrganizationName = string.IsNullOrWhiteSpace(model.OrganizationName) ? null : model.OrganizationName.Trim();
        user.PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim();
        user.Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim();

        if (model.Latitude.HasValue && model.Longitude.HasValue)
        {
            user.DefaultLocation = GeospatialService.CreatePoint(model.Latitude.Value, model.Longitude.Value);
        }

        await userManager.UpdateAsync(user);
        TempData["SuccessMessage"] = "Profile updated successfully.";
        return RedirectToAction(nameof(Profile));
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectToRoleHome(UserRole? explicitRole = null)
    {
        if (explicitRole == UserRole.Donor || User.IsInRole(nameof(UserRole.Donor)))
            return RedirectToAction("Dashboard", "Donor");
        if (explicitRole == UserRole.Recipient || User.IsInRole(nameof(UserRole.Recipient)))
            return RedirectToAction("Discover", "Recipient");
        if (explicitRole == UserRole.Volunteer || User.IsInRole(nameof(UserRole.Volunteer)))
            return RedirectToAction("Tasks", "Volunteer");
        if (explicitRole == UserRole.Admin || User.IsInRole(nameof(UserRole.Admin)))
            return RedirectToAction("Dashboard", "Admin");

        return RedirectToAction("Index", "Home");
    }
}
