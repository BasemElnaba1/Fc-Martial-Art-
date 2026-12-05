using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class WhatsAppLogsController(
    IUnitOfWork unitOfWork,
    IBackgroundJobClient backgroundJobClient) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var logs = await unitOfWork.Repository<WhatsAppLog>().Query()
            .AsNoTracking()
            .OrderByDescending(l => l.Id)
            .Take(100)
            .ToListAsync(cancellationToken);

        return View(logs);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult TriggerAbandonedCartJob()
    {
        backgroundJobClient.Enqueue<IAbandonedCartJob>(job => job.ProcessAbandonedCartsAsync(CancellationToken.None));
        TempData["AdminSuccess"] = "Abandoned cart WhatsApp recovery job queued in Hangfire.";
        return RedirectToAction(nameof(Index));
    }
}
