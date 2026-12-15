using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;
using SmashBook.Web.ViewModels;

namespace SmashBook.Web.Controllers;

/// <summary>Rejestracja, logowanie i wylogowanie (ASP.NET Core Identity).</summary>
public class AccountController(
    SignInManager<AppUser> signInManager,
    UserManager<AppUser> userManager,
    TimeProvider clock,
    ILogger<AccountController> logger) : Controller
{
    [HttpGet]
    [AllowAnonymous]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToLocal(returnUrl);
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var result = await signInManager.PasswordSignInAsync(model.Email.Trim(), model.Password, model.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            logger.LogInformation("Użytkownik {Email} zalogował się.", model.Email);

            if (string.IsNullOrEmpty(model.ReturnUrl))
            {
                var user = await userManager.FindByEmailAsync(model.Email.Trim());
                if (user is not null && await userManager.IsInRoleAsync(user, AppRoles.Admin))
                {
                    return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
                }
            }

            return RedirectToLocal(model.ReturnUrl);
        }

        ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Konto zostało tymczasowo zablokowane po kilku nieudanych próbach. Spróbuj ponownie za 5 minut."
            : "Nieprawidłowy e-mail lub hasło.");

        return View(model);
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    [HttpPost]
    [AllowAnonymous]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FirstName = model.FirstName.Trim(),
            LastName = model.LastName.Trim(),
            PhoneNumber = string.IsNullOrWhiteSpace(model.PhoneNumber) ? null : model.PhoneNumber.Trim(),
            CreatedAt = clock.GetLocalNow().DateTime
        };

        var result = await userManager.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, AppRoles.User);
            await signInManager.SignInAsync(user, isPersistent: false);
            logger.LogInformation("Zarejestrowano nowe konto {Email}.", email);

            TempData[TempDataKeys.Success] = $"Witaj w klubie, {user.FirstName}! Wybierz usługę i zarezerwuj pierwszy termin.";
            return RedirectToAction("Index", "Services");
        }

        // Nazwa użytkownika = e-mail, więc błąd duplikatu nazwy powielałby błąd duplikatu adresu.
        foreach (var error in result.Errors.Where(e => e.Code != nameof(IdentityErrorDescriber.DuplicateUserName)))
        {
            var field = error.Code.StartsWith("Password", StringComparison.Ordinal) ? nameof(model.Password)
                : error.Code.Contains("Email", StringComparison.Ordinal) ? nameof(model.Email)
                : string.Empty;
            ModelState.AddModelError(field, error.Description);
        }

        return View(model);
    }

    [HttpPost]
    [Authorize]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        TempData[TempDataKeys.Success] = "Wylogowano. Do zobaczenia na korcie!";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    [AllowAnonymous]
    public IActionResult AccessDenied() => View();

    private IActionResult RedirectToLocal(string? returnUrl) =>
        !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl)
            ? LocalRedirect(returnUrl)
            : RedirectToAction("Index", "Home");
}
