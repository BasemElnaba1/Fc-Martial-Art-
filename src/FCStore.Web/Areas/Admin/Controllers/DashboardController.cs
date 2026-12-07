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

        var todayUtc = DateTime.UtcNow.Date;

        var activeOrders = orders
            .Where(o => o.Status != OrderStatus.Cancelled && o.Status != OrderStatus.Returned)
            .ToList();

        var collectedOrders = activeOrders
            .Where(o => o.PaymentStatus is PaymentStatus.Paid or PaymentStatus.Approved)
            .ToList();

        var pendingIncomeOrders = activeOrders
            .Where(o => o.PaymentStatus is not (PaymentStatus.Paid or PaymentStatus.Approved))
            .ToList();

        var returnedOrders = orders.Where(o => o.Status == OrderStatus.Returned).ToList();

        var model = new AdminDashboardViewModel
        {
            NetIncome = collectedOrders.Sum(o => o.TotalAmount),
            TodayIncome = activeOrders.Where(o => o.CreatedAtUtc.Date == todayUtc).Sum(o => o.TotalAmount),
            PendingIncome = pendingIncomeOrders.Sum(o => o.TotalAmount),
            ReturnedAmount = returnedOrders.Sum(o => o.TotalAmount),
            ReturnedOrdersCount = returnedOrders.Count,
            CancelledOrdersCount = orders.Count(o => o.Status == OrderStatus.Cancelled),
            DeliveredOrdersCount = orders.Count(o => o.Status == OrderStatus.Delivered),
            TotalOrders = orders.Count,
            PendingManualPayments = orders.Count(o => o.PaymentStatus == PaymentStatus.AwaitingReview),
            LowStockVariantsCount = lowStock.Count,
            AbandonedCartsRecovered = recoveredCount,
            OpenInquiriesCount = openInquiries,
            RecentOrders = orders.Take(10).ToList(),
            ReturnedOrders = returnedOrders.Take(6).ToList(),
            LowStockVariants = lowStock
        };

        return View(model);
    }
}
