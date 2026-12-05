using FCStore.Application.Interfaces.Persistence;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class CouponsController(IUnitOfWork unitOfWork) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var coupons = await unitOfWork.Repository<Coupon>().Query()
            .AsNoTracking()
            .OrderByDescending(c => c.Id)
            .ToListAsync(cancellationToken);

        return View(coupons);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        string code,
        string? description,
        DiscountType discountType,
        decimal discountValue,
        decimal? minimumOrderAmount,
        decimal? maximumDiscountAmount,
        int? maxUsageCount,
        DateTime? expiresAtUtc,
        CancellationToken cancellationToken)
    {
        var normalized = code.Trim().ToUpperInvariant();
        if (await unitOfWork.Repository<Coupon>().AnyAsync(c => c.Code == normalized, cancellationToken))
        {
            TempData["AdminError"] = $"Coupon '{normalized}' already exists.";
            return RedirectToAction(nameof(Index));
        }

        await unitOfWork.Repository<Coupon>().AddAsync(new Coupon
        {
            Code = normalized,
            Description = description?.Trim(),
            DiscountType = discountType,
            DiscountValue = discountValue,
            MinimumOrderAmount = minimumOrderAmount,
            MaximumDiscountAmount = maximumDiscountAmount,
            MaxUsageCount = maxUsageCount,
            ExpiresAtUtc = expiresAtUtc,
            IsActive = true
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        TempData["AdminSuccess"] = $"Coupon '{normalized}' created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken cancellationToken)
    {
        var coupon = await unitOfWork.Repository<Coupon>().GetByIdAsync(id, cancellationToken);
        if (coupon is not null)
        {
            coupon.IsActive = !coupon.IsActive;
            unitOfWork.Repository<Coupon>().Update(coupon);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var coupon = await unitOfWork.Repository<Coupon>().GetByIdAsync(id, cancellationToken);
        if (coupon is not null)
        {
            unitOfWork.Repository<Coupon>().Remove(coupon);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            TempData["AdminSuccess"] = "Coupon deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
