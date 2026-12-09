using System.Security.Claims;
using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using Hangfire;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public sealed class OrdersController(
    IUnitOfWork unitOfWork,
    IShippingProviderService shippingProvider,
    IOrderAutomationService orderAutomation,
    IBackgroundJobClient backgroundJobClient) : Controller
{
    public async Task<IActionResult> Index(OrderStatus? status, PaymentStatus? paymentStatus, CancellationToken cancellationToken)
    {
        var query = unitOfWork.Repository<Order>().Query()
            .AsNoTracking()
            .Include(o => o.Governorate)
            .Include(o => o.Items)
            .AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(o => o.Status == status.Value);
        }

        if (paymentStatus.HasValue)
        {
            query = query.Where(o => o.PaymentStatus == paymentStatus.Value);
        }

        var orders = await query.OrderByDescending(o => o.Id).ToListAsync(cancellationToken);
        ViewBag.SelectedStatus = status;
        ViewBag.SelectedPaymentStatus = paymentStatus;
        return View(orders);
    }

    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        var order = await unitOfWork.Repository<Order>().Query()
            .Include(o => o.Governorate)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        return order is null ? NotFound() : View(order);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, OrderStatus status, CancellationToken cancellationToken)
    {
        var result = await orderAutomation.ApplyStatusTransitionAsync(id, status, cancellationToken);
        if (!result.Succeeded)
        {
            if (result.Message == "Order not found.") return NotFound();
            TempData["AdminError"] = result.Message;
            return RedirectToAction(nameof(Details), new { id });
        }

        if (status == OrderStatus.Confirmed)
        {
            backgroundJobClient.Enqueue<IOrderAutomationService>(a => a.TryAutoCreateShipmentAsync(id, CancellationToken.None));
        }

        TempData["AdminSuccess"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApprovePayment(int id, CancellationToken cancellationToken)
    {
        var order = await unitOfWork.Repository<Order>().GetByIdAsync(id, cancellationToken);
        if (order is null) return NotFound();

        order.PaymentStatus = PaymentStatus.Approved;
        if (order.Status == OrderStatus.Pending) order.Status = OrderStatus.Confirmed;
        order.PaymentReviewedByAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        order.PaymentReviewedAtUtc = DateTime.UtcNow;
        order.PaymentRejectionReason = null;

        unitOfWork.Repository<Order>().Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        backgroundJobClient.Enqueue<IWhatsAppService>(w => w.SendPaymentStatusUpdateAsync(order.Id, true, null, CancellationToken.None));
        backgroundJobClient.Enqueue<IOrderAutomationService>(a => a.TryAutoCreateShipmentAsync(order.Id, CancellationToken.None));
        TempData["AdminSuccess"] = $"Manual transfer approved for {order.OrderNumber}. WhatsApp update & auto-dispatch queued.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RejectPayment(int id, string? reason, CancellationToken cancellationToken)
    {
        var order = await unitOfWork.Repository<Order>().GetByIdAsync(id, cancellationToken);
        if (order is null) return NotFound();

        if (order.PaymentMethod == PaymentMethod.InstaPay
            && order.PaymentStatus is not (PaymentStatus.Approved or PaymentStatus.Paid))
        {
            TempData["AdminError"] = "Cannot create a Bosta shipment for an InstaPay order until the transfer payment is verified and approved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        order.PaymentStatus = PaymentStatus.Rejected;
        order.PaymentReviewedByAdminId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        order.PaymentReviewedAtUtc = DateTime.UtcNow;
        order.PaymentRejectionReason = string.IsNullOrWhiteSpace(reason) ? "Transfer proof could not be verified." : reason.Trim();

        unitOfWork.Repository<Order>().Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var transition = await orderAutomation.ApplyStatusTransitionAsync(id, OrderStatus.Cancelled, cancellationToken);

        backgroundJobClient.Enqueue<IWhatsAppService>(w => w.SendPaymentStatusUpdateAsync(order.Id, false, order.PaymentRejectionReason, CancellationToken.None));
        TempData["AdminSuccess"] = $"Payment rejected for {order.OrderNumber}. {(transition.StockRestored ? "Inventory restocked. " : "")}Customer notified via WhatsApp.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateBostaShipment(int id, CancellationToken cancellationToken)
    {
        var order = await unitOfWork.Repository<Order>().Query()
            .Include(o => o.Governorate)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null) return NotFound();

        if (order.PaymentMethod == PaymentMethod.InstaPay
            && order.PaymentStatus is not (PaymentStatus.Approved or PaymentStatus.Paid))
        {
            TempData["AdminError"] = "Cannot create a Bosta shipment for an InstaPay order until the transfer payment is verified and approved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var codAmount = order.PaymentMethod == PaymentMethod.CashOnDelivery ? order.TotalAmount : 0m;
        var result = await shippingProvider.CreateShipmentAsync(new CreateShipmentRequest(
            order.OrderNumber,
            order.CustomerFullName,
            order.CustomerPhone,
            order.CustomerSecondaryPhone,
            order.Governorate.NameEn,
            order.Governorate.BostaCityCode,
            order.CityOrArea,
            order.StreetAddress,
            order.BuildingFloorApartment,
            order.DeliveryNotes,
            codAmount,
            order.Items.Sum(i => i.Quantity),
            $"FC Apparel Order {order.OrderNumber}"),
            cancellationToken);

        if (!result.Succeeded)
        {
            TempData["AdminError"] = result.ErrorMessage ?? "Failed to create Bosta shipment.";
            return RedirectToAction(nameof(Details), new { id });
        }

        order.ShippingProvider = ShippingProviderType.Bosta;
        order.TrackingNumber = result.TrackingNumber;
        order.ExternalShipmentId = result.ExternalShipmentId;
        order.TrackingStatus = result.Status;
        if (order.Status is OrderStatus.Pending or OrderStatus.Confirmed or OrderStatus.Processing)
        {
            order.Status = OrderStatus.Shipped;
            order.ShippedAtUtc = DateTime.UtcNow;
        }

        unitOfWork.Repository<Order>().Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        TempData["AdminSuccess"] = $"Bosta shipment created. Tracking #: {order.TrackingNumber}";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RefreshTracking(int id, CancellationToken cancellationToken)
    {
        var order = await unitOfWork.Repository<Order>().GetByIdAsync(id, cancellationToken);
        if (order is null) return NotFound();

        if (order.PaymentMethod == PaymentMethod.InstaPay
            && order.PaymentStatus is not (PaymentStatus.Approved or PaymentStatus.Paid))
        {
            TempData["AdminError"] = "Cannot create a Bosta shipment for an InstaPay order until the transfer payment is verified and approved.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (string.IsNullOrWhiteSpace(order.TrackingNumber))
        {
            TempData["AdminError"] = "No tracking number assigned yet.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var tracking = await shippingProvider.GetTrackingAsync(order.TrackingNumber, cancellationToken);
        if (!tracking.Succeeded)
        {
            TempData["AdminError"] = tracking.ErrorMessage ?? "Tracking lookup failed.";
            return RedirectToAction(nameof(Details), new { id });
        }

        order.TrackingStatus = tracking.CurrentStatus;
        unitOfWork.Repository<Order>().Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        TempData["AdminSuccess"] = $"Tracking refreshed: {order.TrackingStatus}";
        return RedirectToAction(nameof(Details), new { id });
    }
}
