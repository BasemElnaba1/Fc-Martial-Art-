using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using FCStore.Infrastructure.Identity;
using FCStore.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Controllers;

public sealed class PagesController(
    IUnitOfWork unitOfWork,
    IStoreSettingsService settingsService,
    UserManager<ApplicationUser> userManager) : Controller
{
    [HttpGet("/about")]
    public async Task<IActionResult> About(CancellationToken cancellationToken)
        => View(await settingsService.GetAsync(cancellationToken));

    [HttpGet("/contact")]
    public async Task<IActionResult> Contact(CancellationToken cancellationToken)
    {
        var model = new ContactViewModel { Settings = await settingsService.GetAsync(cancellationToken) };
        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await userManager.GetUserAsync(User);
            if (user is not null)
            {
                model.FullName = user.FullName ?? string.Empty;
                model.Email = user.Email ?? string.Empty;
                model.Phone = user.PhoneNumber;
            }
        }

        return View(model);
    }

    [HttpPost("/contact")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Contact(ContactViewModel model, CancellationToken cancellationToken)
    {
        model.Settings = await settingsService.GetAsync(cancellationToken);
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await unitOfWork.Repository<ContactInquiry>().AddAsync(new ContactInquiry
        {
            FullName = model.FullName.Trim(),
            Email = model.Email.Trim(),
            Phone = model.Phone?.Trim(),
            Subject = model.Subject.Trim(),
            Message = model.Message.Trim()
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return View(new ContactViewModel { Submitted = true, Settings = model.Settings });
    }

    [HttpGet("/faq")]
    public async Task<IActionResult> Faq(CancellationToken cancellationToken)
        => View(await settingsService.GetAsync(cancellationToken));

    [HttpGet("/shipping-returns")]
    public async Task<IActionResult> ShippingReturns(CancellationToken cancellationToken)
    {
        var governorates = await unitOfWork.Repository<Governorate>().Query()
            .AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.DisplayOrder)
            .ToListAsync(cancellationToken);

        ViewBag.Settings = await settingsService.GetAsync(cancellationToken);
        return View(governorates);
    }

    [HttpGet("/terms")]
    public async Task<IActionResult> Terms(CancellationToken cancellationToken)
        => View(await settingsService.GetAsync(cancellationToken));
}
