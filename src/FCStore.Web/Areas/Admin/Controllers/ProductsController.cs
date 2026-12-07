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
public sealed class ProductsController(
    IUnitOfWork unitOfWork,
    IFileStorageService fileStorageService) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var products = await unitOfWork.Repository<Product>().Query()
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Variants)
            .Include(p => p.Media)
            .OrderBy(p => p.DisplayOrder)
            .ThenByDescending(p => p.Id)
            .ToListAsync(cancellationToken);

        return View(products);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken cancellationToken)
    {
        var categories = await LoadCategoriesAsync(cancellationToken);
        return View("Edit", new ProductFormViewModel { Categories = categories, IsActive = true });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken cancellationToken)
    {
        var product = await unitOfWork.Repository<Product>().Query()
            .Include(p => p.Variants)
            .Include(p => p.Media.OrderBy(m => m.DisplayOrder))
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null) return NotFound();

        return View(new ProductFormViewModel
        {
            Id = product.Id,
            CategoryId = product.CategoryId,
            Name = product.Name,
            Slug = product.Slug,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            FabricAndCare = product.FabricAndCare,
            SizeGuideHtml = product.SizeGuideHtml,
            BasePrice = product.BasePrice,
            CompareAtPrice = product.CompareAtPrice,
            Badge = product.Badge,
            PromoVideoUrl = product.PromoVideoUrl,
            IsFeatured = product.IsFeatured,
            IsActive = product.IsActive,
            DisplayOrder = product.DisplayOrder,
            Categories = await LoadCategoriesAsync(cancellationToken),
            Variants = product.Variants.ToList(),
            Media = product.Media.ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(52428800)]
    [RequestFormLimits(MultipartBodyLengthLimit = 52428800)]
    public async Task<IActionResult> Save(ProductFormViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            model.Categories = await LoadCategoriesAsync(cancellationToken);
            return View("Edit", model);
        }

        var repo = unitOfWork.Repository<Product>();
        var baseSlug = Slugify(model.Name);
        if (string.IsNullOrWhiteSpace(baseSlug)) baseSlug = "product";
        var slug = baseSlug;
        var suffix = 2;
        while (await repo.AnyAsync(p => p.Slug == slug && p.Id != model.Id, cancellationToken))
        {
            slug = $"{baseSlug}-{suffix++}";
        }

        string? videoUrl = model.PromoVideoUrl;
        if (model.PromoVideoFile is { Length: > 0 })
        {
            await using var stream = model.PromoVideoFile.OpenReadStream();
            videoUrl = await fileStorageService.SaveFileAsync(stream, model.PromoVideoFile.FileName, "videos", cancellationToken);
        }

        if (model.Id == 0)
        {
            var entity = new Product
            {
                CategoryId = model.CategoryId,
                Name = model.Name.Trim(),
                Slug = slug,
                ShortDescription = model.ShortDescription?.Trim(),
                Description = model.Description?.Trim(),
                FabricAndCare = model.FabricAndCare?.Trim(),
                SizeGuideHtml = model.SizeGuideHtml,
                BasePrice = model.BasePrice,
                CompareAtPrice = model.CompareAtPrice,
                Badge = model.Badge,
                PromoVideoUrl = videoUrl,
                IsFeatured = model.IsFeatured,
                IsActive = model.IsActive,
                DisplayOrder = model.DisplayOrder
            };
            await repo.AddAsync(entity, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            TempData["AdminSuccess"] = "Product created. Now add size/color variants and images below.";
            return RedirectToAction(nameof(Edit), new { id = entity.Id });
        }

        var existing = await repo.GetByIdAsync(model.Id, cancellationToken);
        if (existing is null) return NotFound();

        existing.CategoryId = model.CategoryId;
        existing.Name = model.Name.Trim();
        existing.Slug = slug;
        existing.ShortDescription = model.ShortDescription?.Trim();
        existing.Description = model.Description?.Trim();
        existing.FabricAndCare = model.FabricAndCare?.Trim();
        existing.SizeGuideHtml = model.SizeGuideHtml;
        existing.BasePrice = model.BasePrice;
        existing.CompareAtPrice = model.CompareAtPrice;
        existing.Badge = model.Badge;
        existing.PromoVideoUrl = videoUrl;
        existing.IsFeatured = model.IsFeatured;
        existing.IsActive = model.IsActive;
        existing.DisplayOrder = model.DisplayOrder;

        repo.Update(existing);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        TempData["AdminSuccess"] = "Product saved.";
        return RedirectToAction(nameof(Edit), new { id = existing.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var product = await unitOfWork.Repository<Product>().Query()
            .Include(p => p.Media)
            .Include(p => p.Variants)
            .Include(p => p.BundleItems)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
        {
            return RedirectToAction(nameof(Index));
        }

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            if (product.BundleItems.Any())
            {
                unitOfWork.Repository<BundleItem>().RemoveRange(product.BundleItems);
            }

            var variantIds = product.Variants.Select(v => v.Id).ToList();
            if (variantIds.Any())
            {
                var cartItems = await unitOfWork.Repository<CartItem>().Query()
                    .Where(ci => ci.ProductVariantId != null && variantIds.Contains(ci.ProductVariantId.Value))
                    .ToListAsync(cancellationToken);

                if (cartItems.Any())
                {
                    unitOfWork.Repository<CartItem>().RemoveRange(cartItems);
                }
            }

            foreach (var media in product.Media)
            {
                await fileStorageService.DeleteFileAsync(media.Url, cancellationToken);
            }

            unitOfWork.Repository<Product>().Remove(product);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitTransactionAsync(cancellationToken);

            TempData["AdminSuccess"] = $"Product '{product.Name}' deleted.";
        }
        catch (DbUpdateException)
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            TempData["AdminError"] = $"Could not delete '{product.Name}' because it is still referenced by existing records.";
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddVariant(int productId, string? sku, string size, string color, string? colorHex, decimal? priceOverride, int stockQuantity, CancellationToken cancellationToken)
    {
        var variantRepo = unitOfWork.Repository<ProductVariant>();
        var normalizedSize = (size ?? string.Empty).Trim();
        var normalizedColor = (color ?? string.Empty).Trim();

        string normalizedSku;
        if (string.IsNullOrWhiteSpace(sku))
        {
            var product = await unitOfWork.Repository<Product>().GetByIdAsync(productId, cancellationToken);
            var prefix = Slugify(product?.Slug ?? $"prod-{productId}").ToUpperInvariant();
            var sizePart = Slugify(normalizedSize).ToUpperInvariant();
            var colorPart = Slugify(normalizedColor).ToUpperInvariant();
            var baseSku = string.Join("-", new[] { prefix, sizePart, colorPart }.Where(s => !string.IsNullOrWhiteSpace(s)));
            if (string.IsNullOrWhiteSpace(baseSku)) baseSku = $"FC-{productId}";

            normalizedSku = baseSku;
            var suffix = 2;
            while (await variantRepo.AnyAsync(v => v.Sku == normalizedSku, cancellationToken))
            {
                normalizedSku = $"{baseSku}-{suffix++}";
            }
        }
        else
        {
            normalizedSku = sku.Trim().ToUpperInvariant();
            if (await variantRepo.AnyAsync(v => v.Sku == normalizedSku, cancellationToken))
            {
                TempData["AdminError"] = $"SKU '{normalizedSku}' already exists. Use a unique SKU (e.g. {normalizedSku}-{Slugify(normalizedSize).ToUpperInvariant()}) or leave SKU blank to auto-generate.";
                return RedirectToAction(nameof(Edit), new { id = productId });
            }
        }

        try
        {
            await variantRepo.AddAsync(new ProductVariant
            {
                ProductId = productId,
                Sku = normalizedSku,
                Size = normalizedSize,
                Color = normalizedColor,
                ColorHex = colorHex?.Trim(),
                PriceOverride = priceOverride,
                StockQuantity = Math.Max(0, stockQuantity),
                IsActive = true
            }, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            TempData["AdminSuccess"] = $"Variant {normalizedSku} ({normalizedSize} / {normalizedColor}) added.";
        }
        catch (DbUpdateException)
        {
            TempData["AdminError"] = $"Could not add variant with SKU '{normalizedSku}'. Please make sure the SKU is unique.";
        }

        return RedirectToAction(nameof(Edit), new { id = productId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateVariantStock(int variantId, int productId, int stockQuantity, CancellationToken cancellationToken)
    {
        var variant = await unitOfWork.Repository<ProductVariant>().GetByIdAsync(variantId, cancellationToken);
        if (variant is not null)
        {
            variant.StockQuantity = Math.Max(0, stockQuantity);
            unitOfWork.Repository<ProductVariant>().Update(variant);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            TempData["AdminSuccess"] = $"Updated stock for {variant.Sku} to {variant.StockQuantity}.";
        }
        return RedirectToAction(nameof(Edit), new { id = productId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteVariant(int variantId, int productId, CancellationToken cancellationToken)
    {
        var variant = await unitOfWork.Repository<ProductVariant>().GetByIdAsync(variantId, cancellationToken);
        if (variant is not null)
        {
            try
            {
                var cartItems = await unitOfWork.Repository<CartItem>().Query()
                    .Where(ci => ci.ProductVariantId == variantId)
                    .ToListAsync(cancellationToken);

                if (cartItems.Any())
                {
                    unitOfWork.Repository<CartItem>().RemoveRange(cartItems);
                }

                unitOfWork.Repository<ProductVariant>().Remove(variant);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                TempData["AdminSuccess"] = "Variant deleted.";
            }
            catch (DbUpdateException)
            {
                TempData["AdminError"] = "Could not delete this variant because it is referenced by existing records.";
            }
        }
        return RedirectToAction(nameof(Edit), new { id = productId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(52428800)]
    [RequestFormLimits(MultipartBodyLengthLimit = 52428800)]
    public async Task<IActionResult> AddMedia(int productId, IFormFile? imageFile, bool isPrimary, bool isHoverImage, CancellationToken cancellationToken)
    {
        if (imageFile is not { Length: > 0 })
        {
            TempData["AdminError"] = "Please select an image file to upload.";
            return RedirectToAction(nameof(Edit), new { id = productId });
        }

        await using var stream = imageFile.OpenReadStream();
        var finalUrl = await fileStorageService.SaveFileAsync(stream, imageFile.FileName, "products", cancellationToken);

        var existingMedia = await unitOfWork.Repository<ProductMedia>().FindAsync(m => m.ProductId == productId, cancellationToken);
        if (isPrimary)
        {
            foreach (var m in existingMedia.Where(x => x.IsPrimary))
            {
                m.IsPrimary = false;
                unitOfWork.Repository<ProductMedia>().Update(m);
            }
        }
        if (isHoverImage)
        {
            foreach (var m in existingMedia.Where(x => x.IsHoverImage))
            {
                m.IsHoverImage = false;
                unitOfWork.Repository<ProductMedia>().Update(m);
            }
        }

        await unitOfWork.Repository<ProductMedia>().AddAsync(new ProductMedia
        {
            ProductId = productId,
            Url = finalUrl,
            IsPrimary = isPrimary,
            IsHoverImage = isHoverImage,
            DisplayOrder = existingMedia.Count + 1
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        TempData["AdminSuccess"] = "Media added.";
        return RedirectToAction(nameof(Edit), new { id = productId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMedia(int mediaId, int productId, CancellationToken cancellationToken)
    {
        var media = await unitOfWork.Repository<ProductMedia>().GetByIdAsync(mediaId, cancellationToken);
        if (media is not null)
        {
            await fileStorageService.DeleteFileAsync(media.Url, cancellationToken);
            unitOfWork.Repository<ProductMedia>().Remove(media);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            TempData["AdminSuccess"] = "Media removed.";
        }
        return RedirectToAction(nameof(Edit), new { id = productId });
    }

    private async Task<IReadOnlyList<Category>> LoadCategoriesAsync(CancellationToken cancellationToken)
        => await unitOfWork.Repository<Category>().Query().AsNoTracking().OrderBy(c => c.DisplayOrder).ToListAsync(cancellationToken);

    private static string Slugify(string value)
        => string.Join("-", value.Trim().ToLowerInvariant().Split([' ', '_', '/'], StringSplitOptions.RemoveEmptyEntries));
}
