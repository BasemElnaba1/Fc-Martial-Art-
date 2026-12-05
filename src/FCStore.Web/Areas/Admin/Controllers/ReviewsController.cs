using FCStore.Application.Interfaces.Persistence;
using FCStore.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class ReviewsController(IUnitOfWork unitOfWork) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var reviews = await unitOfWork.Repository<CustomerReview>().Query()
            .AsNoTracking()
            .Include(r => r.Product)
            .OrderByDescending(r => r.Id)
            .ToListAsync(cancellationToken);

        return View(reviews);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleApprove(int id, CancellationToken cancellationToken)
    {
        var review = await unitOfWork.Repository<CustomerReview>().GetByIdAsync(id, cancellationToken);
        if (review is not null)
        {
            review.IsApproved = !review.IsApproved;
            unitOfWork.Repository<CustomerReview>().Update(review);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleFeatured(int id, CancellationToken cancellationToken)
    {
        var review = await unitOfWork.Repository<CustomerReview>().GetByIdAsync(id, cancellationToken);
        if (review is not null)
        {
            review.IsFeaturedOnHome = !review.IsFeaturedOnHome;
            unitOfWork.Repository<CustomerReview>().Update(review);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var review = await unitOfWork.Repository<CustomerReview>().GetByIdAsync(id, cancellationToken);
        if (review is not null)
        {
            unitOfWork.Repository<CustomerReview>().Remove(review);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }
}
