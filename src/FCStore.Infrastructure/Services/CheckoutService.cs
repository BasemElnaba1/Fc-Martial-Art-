using System.Text.Json;
using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using Hangfire;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Infrastructure.Services;

public sealed class CheckoutService(
    IUnitOfWork unitOfWork,
    IStoreSettingsService settingsService,
    IFileStorageService fileStorageService,
    IPaymentGatewayFactory paymentGatewayFactory,
    IBackgroundJobClient backgroundJobClient) : ICheckoutService
{
    public async Task<PlaceOrderResult> PlaceOrderAsync(
        PlaceOrderRequest request,
        string sessionId,
        string? userId,
        CancellationToken cancellationToken = default)
    {
        var cart = await unitOfWork.Repository<Cart>().Query()
            .Include(c => c.Coupon)
            .Include(c => c.Items)
                .ThenInclude(i => i.ProductVariant!)
                    .ThenInclude(v => v.Product)
                        .ThenInclude(p => p.Media)
            .Include(c => c.Items)
                .ThenInclude(i => i.ProductBundle!)
                    .ThenInclude(b => b.Items)
                        .ThenInclude(bi => bi.Product)
                            .ThenInclude(p => p.Variants)
            .FirstOrDefaultAsync(c => c.SessionId == sessionId && !c.IsConvertedToOrder, cancellationToken);

        if (cart is null || !cart.Items.Any())
        {
            return new PlaceOrderResult(false, null, null, "Your shopping bag is empty.");
        }

        var governorate = await unitOfWork.Repository<Governorate>().Query()
            .FirstOrDefaultAsync(g => g.Id == request.GovernorateId && g.IsActive, cancellationToken);

        if (governorate is null)
        {
            return new PlaceOrderResult(false, null, null, "Please select a valid delivery governorate.");
        }

        if (request.PaymentMethod is not (PaymentMethod.CashOnDelivery or PaymentMethod.InstaPay))
        {
            return new PlaceOrderResult(false, null, null, "Selected payment method is not available. Please choose Cash on Delivery or InstaPay.");
        }

        var isManualTransfer = request.PaymentMethod == PaymentMethod.InstaPay;
        if (isManualTransfer && (request.TransferProofStream is null || string.IsNullOrWhiteSpace(request.TransferProofFileName)))
        {
            return new PlaceOrderResult(false, null, null, "Please upload a screenshot of your InstaPay transfer confirmation.");
        }

        var settings = await settingsService.GetAsync(cancellationToken);

        string? transferProofUrl = null;
        if (isManualTransfer && request.TransferProofStream is not null && !string.IsNullOrWhiteSpace(request.TransferProofFileName))
        {
            transferProofUrl = await fileStorageService.SaveFileAsync(
                request.TransferProofStream,
                request.TransferProofFileName,
                "payment-proofs",
                cancellationToken);
        }

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var orderItems = new List<OrderItem>();
            decimal subtotal = 0m;

            foreach (var cartItem in cart.Items)
            {
                if (cartItem.ProductBundle is not null)
                {
                    var bundle = cartItem.ProductBundle;
                    Dictionary<int, int>? selectedMap = null;
                    if (!string.IsNullOrWhiteSpace(cartItem.BundleSelectedVariantsJson))
                    {
                        selectedMap = JsonSerializer.Deserialize<Dictionary<int, int>>(cartItem.BundleSelectedVariantsJson);
                    }

                    var summaryParts = new List<string>();
                    foreach (var bi in bundle.Items)
                    {
                        var needed = bi.Quantity * cartItem.Quantity;
                        ProductVariant? variant = null;
                        if (selectedMap is not null && selectedMap.TryGetValue(bi.ProductId, out var vid))
                        {
                            variant = bi.Product.Variants.FirstOrDefault(v => v.Id == vid && v.IsActive);
                        }
                        variant ??= bi.Product.Variants.FirstOrDefault(v => v.IsActive && v.StockQuantity >= needed);

                        if (variant is null || variant.StockQuantity < needed)
                        {
                            await unitOfWork.RollbackTransactionAsync(cancellationToken);
                            return new PlaceOrderResult(false, null, null, $"Insufficient stock for {bi.Product.Name} in bundle {bundle.Name}.");
                        }

                        variant.StockQuantity -= needed;
                        unitOfWork.Repository<ProductVariant>().Update(variant);
                        summaryParts.Add($"{bi.Product.Name} ({variant.Size})");
                    }

                    var lineTotal = bundle.BundlePrice * cartItem.Quantity;
                    subtotal += lineTotal;
                    orderItems.Add(new OrderItem
                    {
                        ProductBundleId = bundle.Id,
                        ProductNameSnapshot = bundle.Name,
                        VariantSummarySnapshot = string.Join(" + ", summaryParts),
                        SkuSnapshot = bundle.Slug.ToUpperInvariant(),
                        ImageUrlSnapshot = bundle.ImageUrl,
                        UnitPrice = bundle.BundlePrice,
                        Quantity = cartItem.Quantity,
                        LineTotal = lineTotal
                    });
                }
                else if (cartItem.ProductVariant is not null)
                {
                    var variant = cartItem.ProductVariant;
                    if (!variant.IsActive || !variant.Product.IsActive || variant.StockQuantity < cartItem.Quantity)
                    {
                        await unitOfWork.RollbackTransactionAsync(cancellationToken);
                        return new PlaceOrderResult(false, null, null, $"Insufficient stock for {variant.Product.Name} ({variant.Size}).");
                    }

                    variant.StockQuantity -= cartItem.Quantity;
                    unitOfWork.Repository<ProductVariant>().Update(variant);

                    var unitPrice = variant.PriceOverride ?? variant.Product.BasePrice;
                    var lineTotal = unitPrice * cartItem.Quantity;
                    subtotal += lineTotal;

                    var img = variant.Product.Media.FirstOrDefault(m => m.IsPrimary)?.Url
                              ?? variant.Product.Media.OrderBy(m => m.DisplayOrder).FirstOrDefault()?.Url;

                    orderItems.Add(new OrderItem
                    {
                        ProductId = variant.ProductId,
                        ProductVariantId = variant.Id,
                        ProductNameSnapshot = variant.Product.Name,
                        VariantSummarySnapshot = $"{variant.Size} / {variant.Color}",
                        SkuSnapshot = variant.Sku,
                        ImageUrlSnapshot = img,
                        UnitPrice = unitPrice,
                        Quantity = cartItem.Quantity,
                        LineTotal = lineTotal
                    });
                }
            }

            decimal discountAmount = 0m;
            string? couponSnapshot = null;
            int? couponId = null;

            if (cart.Coupon is not null)
            {
                var (isValid, _, evaluatedDiscount) = CouponCalculator.Evaluate(cart.Coupon, subtotal);
                if (isValid)
                {
                    discountAmount = evaluatedDiscount;
                    couponSnapshot = cart.Coupon.Code;
                    couponId = cart.Coupon.Id;
                    cart.Coupon.CurrentUsageCount += 1;
                    unitOfWork.Repository<Coupon>().Update(cart.Coupon);
                }
            }

            var netAfterDiscount = Math.Max(0m, subtotal - discountAmount);
            var isFreeShipping = settings.FreeShippingThreshold > 0 && netAfterDiscount >= settings.FreeShippingThreshold;
            var shippingFee = isFreeShipping ? 0m : governorate.ShippingFee;
            var totalAmount = netAfterDiscount + shippingFee;

            var orderNumber = $"FC-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
            while (await unitOfWork.Repository<Order>().AnyAsync(o => o.OrderNumber == orderNumber, cancellationToken))
            {
                orderNumber = $"FC-{DateTime.UtcNow:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";
            }

            var initialPaymentStatus = request.PaymentMethod == PaymentMethod.InstaPay
                ? PaymentStatus.AwaitingReview
                : PaymentStatus.Pending;

            var initialOrderStatus = request.PaymentMethod == PaymentMethod.CashOnDelivery
                ? OrderStatus.Confirmed
                : OrderStatus.Pending;

            var order = new Order
            {
                OrderNumber = orderNumber,
                UserId = userId,
                CustomerFullName = request.CustomerFullName.Trim(),
                CustomerPhone = request.CustomerPhone.Trim(),
                CustomerSecondaryPhone = request.CustomerSecondaryPhone?.Trim(),
                CustomerEmail = request.CustomerEmail?.Trim(),
                GovernorateId = governorate.Id,
                CityOrArea = request.CityOrArea.Trim(),
                StreetAddress = request.StreetAddress.Trim(),
                BuildingFloorApartment = request.BuildingFloorApartment?.Trim(),
                DeliveryNotes = request.DeliveryNotes?.Trim(),
                Subtotal = subtotal,
                DiscountAmount = discountAmount,
                ShippingFee = shippingFee,
                IsFreeShippingApplied = isFreeShipping,
                TotalAmount = totalAmount,
                CouponId = couponId,
                CouponCodeSnapshot = couponSnapshot,
                PaymentMethod = request.PaymentMethod,
                PaymentStatus = initialPaymentStatus,
                TransferProofImageUrl = transferProofUrl,
                TransferReferenceNote = request.TransferReferenceNote?.Trim(),
                Status = initialOrderStatus,
                ShippingProvider = ShippingProviderType.Manual,
                Items = orderItems
            };

            await unitOfWork.Repository<Order>().AddAsync(order, cancellationToken);

            cart.IsConvertedToOrder = true;
            cart.CustomerName = order.CustomerFullName;
            cart.CustomerPhone = order.CustomerPhone;
            cart.CustomerEmail = order.CustomerEmail;
            unitOfWork.Repository<Cart>().Update(cart);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            string? redirectUrl = null;
            if (request.PaymentMethod is PaymentMethod.PaymobCard or PaymentMethod.KashierCard)
            {
                var gateway = paymentGatewayFactory.GetProvider(request.PaymentMethod);
                var webhookPath = request.PaymentMethod == PaymentMethod.PaymobCard ? "/api/webhooks/paymob" : "/api/webhooks/kashier";
                var intent = await gateway.CreatePaymentIntentAsync(new PaymentIntentRequest(
                    order.OrderNumber,
                    order.TotalAmount,
                    settings.CurrencyCode,
                    order.CustomerFullName,
                    order.CustomerPhone,
                    order.CustomerEmail,
                    request.ReturnUrlBase,
                    $"{request.WebhookUrlBase.TrimEnd('/')}{webhookPath}"),
                    cancellationToken);

                if (!intent.Succeeded || string.IsNullOrWhiteSpace(intent.RedirectUrl))
                {
                    await unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return new PlaceOrderResult(false, null, null, intent.ErrorMessage ?? "Could not initialize online card payment.");
                }

                order.PaymentGatewayName = intent.ProviderName;
                order.PaymentGatewayOrderId = intent.GatewayOrderId;
                unitOfWork.Repository<Order>().Update(order);
                await unitOfWork.SaveChangesAsync(cancellationToken);
                redirectUrl = intent.RedirectUrl;
            }

            await unitOfWork.CommitTransactionAsync(cancellationToken);

            backgroundJobClient.Enqueue<IWhatsAppService>(w => w.SendOrderConfirmationAsync(order.Id, CancellationToken.None));
            backgroundJobClient.Enqueue<IWhatsAppService>(w => w.SendAdminOrderAlertAsync(order.Id, CancellationToken.None));
            backgroundJobClient.Enqueue<IOrderAutomationService>(a => a.RunHousekeepingAsync(CancellationToken.None));
            if (order.Status == OrderStatus.Confirmed)
            {
                backgroundJobClient.Enqueue<IOrderAutomationService>(a => a.TryAutoCreateShipmentAsync(order.Id, CancellationToken.None));
            }

            return new PlaceOrderResult(true, order.OrderNumber, redirectUrl, null);
        }
        catch (DbUpdateConcurrencyException)
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            return new PlaceOrderResult(false, null, null, "Stock changed during checkout. Please review your bag and try again.");
        }
        catch (Exception ex)
        {
            await unitOfWork.RollbackTransactionAsync(cancellationToken);
            return new PlaceOrderResult(false, null, null, $"Checkout error: {ex.Message}");
        }
    }
}
