using FCStore.Application.Interfaces.Persistence;
using FCStore.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class CategoriesController(IUnitOfWork unitOfWork) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var categories = await unitOfWork.Repository<Category>().Query()
            .AsNoTracking()
            .Include(c => c.Products)
            .OrderBy(c => c.DisplayOrder)
            .ToListAsync(cancellationToken);

        return View(categories);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(string name, string? slug, string? description, string? imageUrl, int displayOrder, CancellationToken cancellationToken)
    {
        var finalSlug = string.IsNullOrWhiteSpace(slug)
            ? string.Join("-", name.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries))
            : slug.Trim().ToLowerInvariant();

        await unitOfWork.Repository<Category>().AddAsync(new Category
        {
            Name = name.Trim(),
            Slug = finalSlug,
            Description = description?.Trim(),
            ImageUrl = imageUrl?.Trim(),
            DisplayOrder = displayOrder,
            IsActive = true
        }, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        TempData["AdminSuccess"] = "Category created.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken cancellationToken)
    {
        var cat = await unitOfWork.Repository<Category>().GetByIdAsync(id, cancellationToken);
        if (cat is not null)
        {
            cat.IsActive = !cat.IsActive;
            unitOfWork.Repository<Category>().Update(cat);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var cat = await unitOfWork.Repository<Category>().Query().Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
        if (cat is not null && !cat.Products.Any())
        {
            unitOfWork.Repository<Category>().Remove(cat);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            TempData["AdminSuccess"] = "Category deleted.";
        }
        else
        {
            TempData["AdminError"] = "Cannot delete a category that still has products.";
        }
        return RedirectToAction(nameof(Index));
    }
}
