using FCStore.Application.Interfaces.Persistence;
using FCStore.Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class InquiriesController(IUnitOfWork unitOfWork) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var inquiries = await unitOfWork.Repository<ContactInquiry>().Query()
            .AsNoTracking()
            .OrderBy(i => i.IsResolved)
            .ThenByDescending(i => i.Id)
            .ToListAsync(cancellationToken);

        return View(inquiries);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleResolved(int id, CancellationToken cancellationToken)
    {
        var inquiry = await unitOfWork.Repository<ContactInquiry>().GetByIdAsync(id, cancellationToken);
        if (inquiry is not null)
        {
            inquiry.IsResolved = !inquiry.IsResolved;
            unitOfWork.Repository<ContactInquiry>().Update(inquiry);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var inquiry = await unitOfWork.Repository<ContactInquiry>().GetByIdAsync(id, cancellationToken);
        if (inquiry is not null)
        {
            unitOfWork.Repository<ContactInquiry>().Remove(inquiry);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        return RedirectToAction(nameof(Index));
    }
}
