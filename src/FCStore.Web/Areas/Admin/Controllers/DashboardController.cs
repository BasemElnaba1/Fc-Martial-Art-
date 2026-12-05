using FCStore.Application.Interfaces.Persistence;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using FCStore.Web.Areas.Admin.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class DashboardController(IUnitOfWork unitOfWork) : Controller
{
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var orders = await unitOfWork.Repository<Order>().Query()
            .AsNoTracking()
            .Include(o => o.Governorate)
            .OrderByDescending(o => o.Id)
            .ToListAsync(cancellationToken);

        var lowStock = await unitOfWork.Repository<ProductVariant>().Query()
            .AsNoTracking()
            .Include(v => v.Product)
            .Where(v => v.IsActive && v.StockQuantity <= 5)
            .OrderBy(v => v.StockQuantity)
            .Take(10)
            .ToListAsync(cancellationToken);

        var recoveredCount = await unitOfWork.Repository<Cart>().Query()
            .CountAsync(c => c.AbandonedRecoverySent && c.IsConvertedToOrder, cancellationToken);

        var openInquiries = await unitOfWork.Repository<ContactInquiry>().Query()
            .CountAsync(i => !i.IsResolved, cancellationToken);

        var model = new AdminDashboardViewModel
        {
            TotalRevenue = orders.Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Returned).Sum(o => o.TotalAmount),
            TotalOrders = orders.Count,
            PendingManualPayments = orders.Count(o => o.PaymentStatus == PaymentStatus.AwaitingReview),
            LowStockVariantsCount = lowStock.Count,
            AbandonedCartsRecovered = recoveredCount,
            OpenInquiriesCount = openInquiries,
            RecentOrders = orders.Take(10).ToList(),
            LowStockVariants = lowStock
        };

        return View(model);
    }
}
