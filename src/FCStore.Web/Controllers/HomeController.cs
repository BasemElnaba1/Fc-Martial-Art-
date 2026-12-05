using System.Diagnostics;
using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using FCStore.Web.Models;
using FCStore.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Controllers;

public sealed class HomeController(
    IUnitOfWork unitOfWork,
    IStoreSettingsService settingsService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var settings = await settingsService.GetAsync(cancellationToken);

        var featuredProducts = await unitOfWork.Repository<Product>().Query()
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Media)
            .Include(p => p.Variants)
            .Where(p => p.IsActive && p.IsFeatured)
            .OrderBy(p => p.DisplayOrder)
            .ThenByDescending(p => p.Id)
            .Take(8)
            .ToListAsync(cancellationToken);

        var bundles = await unitOfWork.Repository<ProductBundle>().Query()
            .AsNoTracking()
            .Include(b => b.Items)
            .ThenInclude(bi => bi.Product)
            .Where(b => b.IsActive)
            .OrderBy(b => b.DisplayOrder)
            .Take(2)
            .ToListAsync(cancellationToken);

        var reviews = await unitOfWork.Repository<CustomerReview>().Query()
            .AsNoTracking()
            .Include(r => r.Product)
            .Where(r => r.IsApproved && r.IsFeaturedOnHome)
            .OrderByDescending(r => r.Id)
            .Take(6)
            .ToListAsync(cancellationToken);

        return View(new HomeViewModel
        {
            Settings = settings,
            FeaturedProducts = featuredProducts,
            Bundles = bundles,
            Reviews = reviews
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubmitReview(
        int? productId,
        string customerName,
        string? customerCity,
        int rating,
        string? title,
        string comment,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(customerName) || string.IsNullOrWhiteSpace(comment))
        {
            TempData["ReviewError"] = "Name and review comment are required.";
            return LocalRedirect(returnUrl ?? "/");
        }

        await unitOfWork.Repository<CustomerReview>().AddAsync(new CustomerReview
        {
            ProductId = productId,
            CustomerName = customerName.Trim(),
            CustomerCity = customerCity?.Trim(),
            Rating = Math.Clamp(rating, 1, 5),
            Title = title?.Trim(),
            Comment = comment.Trim(),
            IsApproved = false,
            IsFeaturedOnHome = false
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        TempData["ReviewSuccess"] = "Thank you! Your review has been submitted and is pending moderation.";
        return LocalRedirect(returnUrl ?? "/");
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
        => View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
