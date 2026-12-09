using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Application.Options;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FCStore.Infrastructure.Services;

public sealed class OrderAutomationService(
    IUnitOfWork unitOfWork,
    IShippingProviderService shippingProvider,
    IOptions<BostaOptions> bostaOptions,
    ILogger<OrderAutomationService> logger) : IOrderAutomationService
{
    private readonly BostaOptions _bostaOptions = bostaOptions.Value;

    public async Task<OrderTransitionResult> ApplyStatusTransitionAsync(
        int orderId,
        OrderStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        var order = await unitOfWork.Repository<Order>().Query()
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null)
        {
            return new OrderTransitionResult(false, false, false, "Order not found.");
        }

        var oldStatus = order.Status;
        var isUnverifiedInstaPay = order.PaymentMethod == PaymentMethod.InstaPay
            && order.PaymentStatus is not (PaymentStatus.Approved or PaymentStatus.Paid);

        if (isUnverifiedInstaPay
            && newStatus is OrderStatus.Confirmed or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.OutForDelivery or OrderStatus.Delivered)
        {
            return new OrderTransitionResult(
                false,
                false,
                false,
                $"Cannot mark InstaPay order {order.OrderNumber} as {newStatus} until the transfer payment is verified and approved.");
        }

        var wasRestockedState = oldStatus is OrderStatus.Cancelled or OrderStatus.Returned;
        var isNowRestockedState = newStatus is OrderStatus.Cancelled or OrderStatus.Returned;

        var stockRestored = false;
        var paymentMarkedPaid = false;

        if (!wasRestockedState && isNowRestockedState)
        {
            stockRestored = await RestoreOrderStockInternalAsync(order, cancellationToken);
        }

        order.Status = newStatus;

        if (newStatus == OrderStatus.Shipped && !order.ShippedAtUtc.HasValue)
        {
            order.ShippedAtUtc = DateTime.UtcNow;
        }

        if (newStatus == OrderStatus.Delivered)
        {
            order.DeliveredAtUtc ??= DateTime.UtcNow;
            if (order.PaymentMethod == PaymentMethod.CashOnDelivery && order.PaymentStatus == PaymentStatus.Pending)
            {
                order.PaymentStatus = PaymentStatus.Paid;
                paymentMarkedPaid = true;
            }
        }

        if (newStatus == OrderStatus.Returned && order.PaymentStatus == PaymentStatus.Paid)
        {
            order.PaymentStatus = PaymentStatus.Refunded;
        }

        unitOfWork.Repository<Order>().Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        await SyncProductSoldOutBadgesAsync(cancellationToken);

        var notes = new List<string> { $"Order {order.OrderNumber} updated to {newStatus}." };
        if (stockRestored) notes.Add("Inventory automatically restocked.");
        if (paymentMarkedPaid) notes.Add("COD payment automatically marked Paid.");

        return new OrderTransitionResult(true, stockRestored, paymentMarkedPaid, string.Join(" ", notes));
    }

    public async Task TryAutoCreateShipmentAsync(int orderId, CancellationToken cancellationToken = default)
    {
        if (!_bostaOptions.IsEnabled || string.IsNullOrWhiteSpace(_bostaOptions.ApiKey))
        {
            return;
        }

        var order = await unitOfWork.Repository<Order>().Query()
            .Include(o => o.Governorate)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.Id == orderId, cancellationToken);

        if (order is null
            || order.Status != OrderStatus.Confirmed
            || (order.PaymentMethod == PaymentMethod.InstaPay && order.PaymentStatus is not (PaymentStatus.Approved or PaymentStatus.Paid))
            || !string.IsNullOrWhiteSpace(order.TrackingNumber))
        {
            return;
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
            logger.LogWarning("Auto-Bosta shipment skipped for {OrderNumber}: {Error}", order.OrderNumber, result.ErrorMessage);
            return;
        }

        order.ShippingProvider = ShippingProviderType.Bosta;
        order.TrackingNumber = result.TrackingNumber;
        order.ExternalShipmentId = result.ExternalShipmentId;
        order.TrackingStatus = result.Status;
        order.Status = OrderStatus.Shipped;
        order.ShippedAtUtc ??= DateTime.UtcNow;

        unitOfWork.Repository<Order>().Update(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Auto-created Bosta shipment {Tracking} for order {OrderNumber}", order.TrackingNumber, order.OrderNumber);
    }

    public async Task SyncActiveShipmentsAsync(CancellationToken cancellationToken = default)
    {
        if (!_bostaOptions.IsEnabled || string.IsNullOrWhiteSpace(_bostaOptions.ApiKey))
        {
            return;
        }

        var activeShipments = await unitOfWork.Repository<Order>().Query()
            .Where(o => (o.Status == OrderStatus.Shipped || o.Status == OrderStatus.OutForDelivery)
                        && !string.IsNullOrWhiteSpace(o.TrackingNumber))
            .ToListAsync(cancellationToken);

        foreach (var order in activeShipments)
        {
            try
            {
                var tracking = await shippingProvider.GetTrackingAsync(order.TrackingNumber!, cancellationToken);
                if (!tracking.Succeeded || string.IsNullOrWhiteSpace(tracking.CurrentStatus))
                {
                    continue;
                }

                order.TrackingStatus = tracking.CurrentStatus;
                unitOfWork.Repository<Order>().Update(order);
                await unitOfWork.SaveChangesAsync(cancellationToken);

                var state = tracking.CurrentStatus.ToLowerInvariant();
                if (state.Contains("delivered"))
                {
                    await ApplyStatusTransitionAsync(order.Id, OrderStatus.Delivered, cancellationToken);
                }
                else if (state.Contains("return"))
                {
                    await ApplyStatusTransitionAsync(order.Id, OrderStatus.Returned, cancellationToken);
                }
                else if (state.Contains("out for delivery") && order.Status != OrderStatus.OutForDelivery)
                {
                    await ApplyStatusTransitionAsync(order.Id, OrderStatus.OutForDelivery, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to sync tracking for order {OrderNumber}", order.OrderNumber);
            }
        }
    }

    public async Task RunHousekeepingAsync(CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        // 1. Auto-deactivate expired coupons
        var expiredCoupons = await unitOfWork.Repository<Coupon>().Query()
            .Where(c => c.IsActive && c.ExpiresAtUtc.HasValue && c.ExpiresAtUtc.Value < now)
            .ToListAsync(cancellationToken);

        if (expiredCoupons.Count > 0)
        {
            foreach (var coupon in expiredCoupons)
            {
                coupon.IsActive = false;
                unitOfWork.Repository<Coupon>().Update(coupon);
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Auto-deactivated {Count} expired coupons.", expiredCoupons.Count);
        }

        // 2. Fix delivered COD orders still marked Pending (cash was collected on delivery)
        var deliveredUnpaid = await unitOfWork.Repository<Order>().Query()
            .Where(o => o.Status == OrderStatus.Delivered
                        && o.PaymentMethod == PaymentMethod.CashOnDelivery
                        && o.PaymentStatus == PaymentStatus.Pending)
            .ToListAsync(cancellationToken);

        if (deliveredUnpaid.Count > 0)
        {
            foreach (var order in deliveredUnpaid)
            {
                order.PaymentStatus = PaymentStatus.Paid;
                order.DeliveredAtUtc ??= now;
                unitOfWork.Repository<Order>().Update(order);
            }
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Marked {Count} delivered COD orders as Paid.", deliveredUnpaid.Count);
        }

        // 3. Auto-sync SoldOut / Restocked badges based on variant stock
        await SyncProductSoldOutBadgesAsync(cancellationToken);
    }

    private async Task<bool> RestoreOrderStockInternalAsync(Order order, CancellationToken cancellationToken)
    {
        var variantIds = order.Items
            .Where(i => i.ProductVariantId.HasValue)
            .Select(i => i.ProductVariantId!.Value)
            .Distinct()
            .ToList();

        if (variantIds.Count == 0)
        {
            return false;
        }

        var variants = await unitOfWork.Repository<ProductVariant>().Query()
            .Where(v => variantIds.Contains(v.Id))
            .ToDictionaryAsync(v => v.Id, cancellationToken);

        var restoredAny = false;
        foreach (var item in order.Items)
        {
            if (item.ProductVariantId.HasValue && variants.TryGetValue(item.ProductVariantId.Value, out var variant))
            {
                variant.StockQuantity += item.Quantity;
                unitOfWork.Repository<ProductVariant>().Update(variant);
                restoredAny = true;
            }
        }

        return restoredAny;
    }

    private async Task SyncProductSoldOutBadgesAsync(CancellationToken cancellationToken)
    {
        var products = await unitOfWork.Repository<Product>().Query()
            .Include(p => p.Variants)
            .Where(p => p.IsActive && p.Variants.Any(v => v.IsActive))
            .ToListAsync(cancellationToken);

        var changed = false;
        foreach (var product in products)
        {
            var totalStock = product.Variants.Where(v => v.IsActive).Sum(v => v.StockQuantity);
            if (totalStock <= 0 && product.Badge != ProductBadge.SoldOut)
            {
                product.Badge = ProductBadge.SoldOut;
                unitOfWork.Repository<Product>().Update(product);
                changed = true;
            }
            else if (totalStock > 0 && product.Badge == ProductBadge.SoldOut)
            {
                product.Badge = ProductBadge.Restocked;
                unitOfWork.Repository<Product>().Update(product);
                changed = true;
            }
        }

        if (changed)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
