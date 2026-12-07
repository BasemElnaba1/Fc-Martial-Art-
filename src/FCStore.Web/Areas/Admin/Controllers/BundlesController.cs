using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using FCStore.Web.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class BundlesController(
    IUnitOfWork unitOfWork,
    IFileStorageService fileStorageService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var bundles = await unitOfWork.Repository<ProductBundle>().Query()
            .AsNoTracking()
            .Include(b => b.Items)
            .ThenInclude(bi => bi.Product)
            .OrderBy(b => b.DisplayOrder)
            .ToListAsync(cancellationToken);

        return View(bundles);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var products = await unitOfWork.Repository<Product>().Query().AsNoTracking().Where(p => p.IsActive).ToListAsync(cancellationToken);
        return View("Edit", new BundleFormViewModel { AllProducts = products });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var bundle = await unitOfWork.Repository<ProductBundle>().Query()
            .Include(b => b.Items)
            .FirstOrDefaultAsync(b => b.Id == id, cancellationToken);
        if (bundle is null) return NotFound();

        var products = await unitOfWork.Repository<Product>().Query().AsNoTracking().Where(p => p.IsActive).ToListAsync(cancellationToken);
        return View(new BundleFormViewModel
        {
            Id = bundle.Id,
            Name = bundle.Name,
            Slug = bundle.Slug,
            Description = bundle.Description,
            ImageUrl = bundle.ImageUrl,
            BundlePrice = bundle.BundlePrice,
            CompareAtPrice = bundle.CompareAtPrice,
            IsActive = bundle.IsActive,
            DisplayOrder = bundle.DisplayOrder,
            SelectedProductIds = bundle.Items.Select(i => i.ProductId).ToList(),
            AllProducts = products
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Save(BundleFormViewModel model, CancellationToken cancellationToken)
    {
        var bundleRepo = unitOfWork.Repository<ProductBundle>();
        var baseSlug = string.Join("-", model.Name.Trim().ToLowerInvariant().Split([' ', '_', '/'], StringSplitOptions.RemoveEmptyEntries));
        if (string.IsNullOrWhiteSpace(baseSlug)) baseSlug = "bundle";
        var slug = baseSlug;
        var suffix = 2;
        while (await bundleRepo.AnyAsync(b => b.Slug == slug && b.Id != model.Id, cancellationToken))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        var imageUrl = model.ImageUrl;
        if (model.ImageFile is { Length: > 0 })
        {
            await using var stream = model.ImageFile.OpenReadStream();
            imageUrl = await fileStorageService.SaveFileAsync(stream, model.ImageFile.FileName, "bundles", cancellationToken);
        }

        if (model.Id == 0)
        {
            var bundle = new ProductBundle
            {
                Name = model.Name.Trim(),
                Slug = slug,
                Description = model.Description?.Trim(),
                ImageUrl = imageUrl,
                BundlePrice = model.BundlePrice,
                CompareAtPrice = model.CompareAtPrice,
                IsActive = model.IsActive,
                DisplayOrder = model.DisplayOrder,
                Items = model.SelectedProductIds.Distinct().Select(pid => new BundleItem { ProductId = pid, Quantity = 1 }).ToList()
            };
            await unitOfWork.Repository<ProductBundle>().AddAsync(bundle, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            TempData["AdminSuccess"] = "Bundle created.";
            return RedirectToAction(nameof(Index));
        }

        var existing = await unitOfWork.Repository<ProductBundle>().Query().Include(b => b.Items).FirstOrDefaultAsync(b => b.Id == model.Id, cancellationToken);
        if (existing is null) return NotFound();

        existing.Name = model.Name.Trim();
        existing.Slug = slug;
        existing.Description = model.Description?.Trim();
        existing.ImageUrl = imageUrl;
        existing.BundlePrice = model.BundlePrice;
        existing.CompareAtPrice = model.CompareAtPrice;
        existing.IsActive = model.IsActive;
        existing.DisplayOrder = model.DisplayOrder;
        existing.Items.Clear();
        foreach (var pid in model.SelectedProductIds.Distinct())
        {
            existing.Items.Add(new BundleItem { ProductId = pid, Quantity = 1 });
        }

        unitOfWork.Repository<ProductBundle>().Update(existing);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        TempData["AdminSuccess"] = "Bundle updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var bundle = await unitOfWork.Repository<ProductBundle>().GetByIdAsync(id, cancellationToken);
        if (bundle is not null)
        {
            unitOfWork.Repository<ProductBundle>().Remove(bundle);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            TempData["AdminSuccess"] = "Bundle deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
