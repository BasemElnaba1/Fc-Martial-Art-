using System.Security.Claims;
using FCStore.Application.Interfaces.Persistence;
using FCStore.Domain.Entities;
using FCStore.Infrastructure.Identity;
using FCStore.Infrastructure.Persistence.Seed;
using FCStore.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Controllers;

public sealed class AccountController(
    UserManager<ApplicationUser> userManager,
    SignInManager<ApplicationUser> signInManager,
    IUnitOfWork unitOfWork) : Controller
{
    [HttpGet("/Account/Login")]
    [HttpGet("/login")]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return User.IsInRole(DbInitializer.AdminRole)
                ? RedirectToAction("Index", "Dashboard", new { area = "Admin" })
                : RedirectToAction(nameof(Orders));
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("/Account/Login")]
    [HttpPost("/login")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var result = await signInManager.PasswordSignInAsync(
            email,
            model.Password,
            model.RememberMe,
            lockoutOnFailure: false);

        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, "Invalid email or password.");
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        var user = await userManager.FindByEmailAsync(email);
        if (user is not null && await userManager.IsInRoleAsync(user, DbInitializer.AdminRole))
        {
            return RedirectToAction("Index", "Dashboard", new { area = "Admin" });
        }

        return RedirectToAction(nameof(Orders));
    }

    [HttpGet("/Account/Register")]
    [HttpGet("/register")]
    public IActionResult Register(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction(nameof(Orders));
        }

        return View(new RegisterViewModel { ReturnUrl = returnUrl });
    }

    [HttpPost("/Account/Register")]
    [HttpPost("/register")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var email = model.Email.Trim();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim(),
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
        {
            foreach (var err in createResult.Errors)
            {
                ModelState.AddModelError(string.Empty, err.Description);
            }
            return View(model);
        }

        await userManager.AddToRoleAsync(user, DbInitializer.CustomerRole);
        await signInManager.SignInAsync(user, isPersistent: false);

        if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
        {
            return LocalRedirect(model.ReturnUrl);
        }

        return RedirectToAction(nameof(Orders));
    }

    [Authorize]
    [HttpGet("/Account/Orders")]
    public async Task<IActionResult> Orders(CancellationToken cancellationToken)
    {
        var user = await userManager.GetUserAsync(User);
        var userId = user?.Id ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        var orders = await unitOfWork.Repository<Order>().Query()
            .AsNoTracking()
            .Include(o => o.Governorate)
            .Include(o => o.Items)
            .Where(o => o.UserId == userId)
            .OrderByDescending(o => o.Id)
            .ToListAsync(cancellationToken);

        ViewBag.ProfileUser = user;
        return View(orders);
    }

    [Authorize]
    [HttpPost("/Account/UpdateProfile")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile(string fullName, string? phoneNumber)
    {
        var user = await userManager.GetUserAsync(User);
        if (user is null) return RedirectToAction(nameof(Login));

        if (!string.IsNullOrWhiteSpace(fullName))
        {
            user.FullName = fullName.Trim();
        }
        user.PhoneNumber = string.IsNullOrWhiteSpace(phoneNumber) ? null : phoneNumber.Trim();

        await userManager.UpdateAsync(user);
        TempData["AccountSuccess"] = "Default contact details updated.";
        return RedirectToAction(nameof(Orders));
    }

    [HttpPost("/Account/Logout")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await signInManager.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }
}
