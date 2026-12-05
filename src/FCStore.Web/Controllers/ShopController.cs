using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using FCStore.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Controllers;

public sealed class ShopController(
    IUnitOfWork unitOfWork,
    IStoreSettingsService settingsService) : Controller
{
    public async Task<IActionResult> Index(
        string? category,
        string? size,
        string? color,
        ProductBadge? badge,
        string? q,
        string? sort,
        CancellationToken cancellationToken)
    {
        var query = unitOfWork.Repository<Product>().Query()
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Media)
            .Include(p => p.Variants)
            .Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(p => p.Category.Slug == category);
        }

        if (badge.HasValue)
        {
            query = query.Where(p => p.Badge == badge.Value);
        }

        if (!string.IsNullOrWhiteSpace(size))
        {
            query = query.Where(p => p.Variants.Any(v => v.IsActive && v.Size == size && v.StockQuantity > 0));
        }

        if (!string.IsNullOrWhiteSpace(color))
        {
            query = query.Where(p => p.Variants.Any(v => v.IsActive && v.Color == color));
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term)
                                     || (p.ShortDescription != null && p.ShortDescription.ToLower().Contains(term)));
        }

        query = sort switch
        {
            "price_asc" => query.OrderBy(p => (double)p.BasePrice),
            "price_desc" => query.OrderByDescending(p => (double)p.BasePrice),
            "newest" => query.OrderByDescending(p => p.Id),
            _ => query.OrderBy(p => p.DisplayOrder).ThenByDescending(p => p.Id)
        };

        var products = await query.ToListAsync(cancellationToken);
        var categories = await unitOfWork.Repository<Category>().Query()
            .AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(cancellationToken);

        var allVariants = await unitOfWork.Repository<ProductVariant>().Query()
            .AsNoTracking()
            .Where(v => v.IsActive)
            .Select(v => new { v.Size, v.Color })
            .ToListAsync(cancellationToken);

        return View(new ShopViewModel
        {
            Products = products,
            Categories = categories,
            SelectedCategorySlug = category,
            SelectedSize = size,
            SelectedColor = color,
            SelectedBadge = badge,
            SearchQuery = q,
            SortBy = sort,
            AvailableSizes = allVariants.Select(v => v.Size).Distinct().ToList(),
            AvailableColors = allVariants.Select(v => v.Color).Distinct().OrderBy(c => c).ToList()
        });
    }

    [HttpGet("/Shop/Product/{slug}")]
    public async Task<IActionResult> Product(string slug, CancellationToken cancellationToken)
    {
        var product = await unitOfWork.Repository<Product>().Query()
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Media.OrderBy(m => m.DisplayOrder))
            .Include(p => p.Variants.Where(v => v.IsActive))
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive, cancellationToken);

        if (product is null)
        {
            return NotFound();
        }

        var related = await unitOfWork.Repository<Product>().Query()
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Media)
            .Include(p => p.Variants)
            .Where(p => p.IsActive && p.Id != product.Id && p.CategoryId == product.CategoryId)
            .Take(4)
            .ToListAsync(cancellationToken);

        var reviews = await unitOfWork.Repository<CustomerReview>().Query()
            .AsNoTracking()
            .Where(r => r.IsApproved && r.ProductId == product.Id)
            .OrderByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

        return View(new ProductDetailsViewModel
        {
            Product = product,
            RelatedProducts = related,
            Reviews = reviews,
            Settings = await settingsService.GetAsync(cancellationToken)
        });
    }

    public async Task<IActionResult> Bundles(CancellationToken cancellationToken)
    {
        var bundles = await unitOfWork.Repository<ProductBundle>().Query()
            .AsNoTracking()
            .Include(b => b.Items)
                .ThenInclude(bi => bi.Product)
                    .ThenInclude(p => p.Media)
            .Include(b => b.Items)
                .ThenInclude(bi => bi.Product)
                    .ThenInclude(p => p.Variants.Where(v => v.IsActive))
            .Where(b => b.IsActive)
            .OrderBy(b => b.DisplayOrder)
            .ToListAsync(cancellationToken);

        return View(new BundlesViewModel { Bundles = bundles });
    }
}
