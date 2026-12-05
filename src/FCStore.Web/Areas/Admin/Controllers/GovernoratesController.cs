using FCStore.Application.Interfaces.Persistence;
using FCStore.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class GovernoratesController(IUnitOfWork unitOfWork) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var govs = await unitOfWork.Repository<Governorate>().Query()
            .AsNoTracking()
            .OrderBy(g => g.DisplayOrder)
            .ToListAsync(cancellationToken);

        return View(govs);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateFee(int id, decimal shippingFee, string estimatedDeliveryTime, string? bostaCityCode, CancellationToken cancellationToken)
    {
        var gov = await unitOfWork.Repository<Governorate>().GetByIdAsync(id, cancellationToken);
        if (gov is null) return NotFound();

        gov.ShippingFee = Math.Max(0m, shippingFee);
        gov.EstimatedDeliveryTime = estimatedDeliveryTime.Trim();
        gov.BostaCityCode = bostaCityCode?.Trim();

        unitOfWork.Repository<Governorate>().Update(gov);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        TempData["AdminSuccess"] = $"Updated {gov.NameEn} shipping rate.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken cancellationToken)
    {
        var gov = await unitOfWork.Repository<Governorate>().GetByIdAsync(id, cancellationToken);
        if (gov is not null)
        {
            gov.IsActive = !gov.IsActive;
            unitOfWork.Repository<Governorate>().Update(gov);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }
}
