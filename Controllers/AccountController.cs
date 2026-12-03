using JanmaSewa.Data;
using JanmaSewa.Models;
using JanmaSewa.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace JanmaSewa.Controllers;

public class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    ApplicationDbContext dbContext,
    ILogger<AccountController> logger) : Controller
{
    [AllowAnonymous]
    [HttpGet]
    public IActionResult Register(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        if (await userManager.FindByEmailAsync(email) is not null)
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
            return View(model);
        }

        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            UserName = email,
            Email = email,
            PhoneNumber = model.PhoneNumber.Trim()
        };

        await using var transaction = await dbContext.Database.BeginTransactionAsync();
        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            AddFriendlyIdentityErrors(createResult);
            return View(model);
        }

        var roleResult = await userManager.AddToRoleAsync(user, RoleNames.Citizen);
        if (!roleResult.Succeeded)
        {
            await transaction.RollbackAsync();
            logger.LogError("Could not assign the Citizen role to newly registered user {UserId}.", user.Id);
            ModelState.AddModelError(string.Empty, "We could not complete your registration. Please try again later.");
            return View(model);
        }

        await transaction.CommitAsync();
        await signInManager.SignInAsync(user, isPersistent: false);
        return RedirectToLocal(returnUrl, "/Citizen");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [AllowAnonymous]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(
            model.Email.Trim(),
            model.Password,
            model.RememberMe,
            lockoutOnFailure: true);

        if (result.Succeeded)
        {
            var user = await userManager.FindByEmailAsync(model.Email.Trim());
            var dashboard = user is null ? "/" : await GetDashboardPathAsync(user);
            return RedirectToLocal(returnUrl, dashboard);
        }

        ModelState.AddModelError(
            string.Empty,
            result.IsLockedOut
                ? "This account is temporarily locked after too many failed attempts. Please try again later."
                : "The email or password is incorrect.");
        return View(model);
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult ForgotPassword()
    {
        return View();
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction(nameof(HomeController.Index), "Home");
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    private IActionResult RedirectToLocal(string? returnUrl, string fallback)
    {
        return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl!) : Redirect(fallback);
    }

    private async Task<string> GetDashboardPathAsync(ApplicationUser user)
    {
        if (await userManager.IsInRoleAsync(user, RoleNames.Administrator))
        {
            return "/Administrator";
        }

        if (await userManager.IsInRoleAsync(user, RoleNames.WardOfficial))
        {
            return "/WardOfficial";
        }

        return "/Citizen";
    }

    private void AddFriendlyIdentityErrors(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            var message = error.Code switch
            {
                "DuplicateEmail" or "DuplicateUserName" => "An account with this email already exists.",
                "PasswordTooShort" => "Choose a password with at least 8 characters.",
                "PasswordRequiresDigit" => "Include at least one number in your password.",
                "PasswordRequiresLower" => "Include at least one lowercase letter in your password.",
                "PasswordRequiresUpper" => "Include at least one uppercase letter in your password.",
                "PasswordRequiresNonAlphanumeric" => "Include at least one symbol in your password.",
                _ => "Please review the information and try again."
            };

            ModelState.AddModelError(string.Empty, message);
        }
    }
}
