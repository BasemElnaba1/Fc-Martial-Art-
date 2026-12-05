using System.Text.Json;
using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Infrastructure.Services;

public sealed class CartService(
    IUnitOfWork unitOfWork,
    IStoreSettingsService settingsService) : ICartService
{
    public async Task<CartDto> GetCartAsync(
        string sessionId,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        var cart = await LoadActiveCartAsync(sessionId, userId, createIfMissing: false, cancellationToken);
        return await BuildCartDtoAsync(cart, sessionId, cancellationToken);
    }

    public async Task<CartOperationResult> AddVariantAsync(
        string sessionId,
        int variantId,
        int quantity = 1,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        quantity = Math.Max(1, quantity);

        var variant = await unitOfWork.Repository<ProductVariant>().Query()
            .Include(v => v.Product)
            .FirstOrDefaultAsync(v => v.Id == variantId && v.IsActive && v.Product.IsActive, cancellationToken);

        if (variant is null)
        {
            var current = await GetCartAsync(sessionId, userId, cancellationToken);
            return new CartOperationResult(false, "Selected product variant is unavailable.", current);
        }

        if (variant.StockQuantity <= 0)
        {
            var current = await GetCartAsync(sessionId, userId, cancellationToken);
            return new CartOperationResult(false, "Selected size/color is out of stock.", current);
        }

        var cart = (await LoadActiveCartAsync(sessionId, userId, createIfMissing: true, cancellationToken))!;
        var existingItem = cart.Items.FirstOrDefault(i => i.ProductVariantId == variantId && i.ProductBundleId is null);

        var unitPrice = variant.PriceOverride ?? variant.Product.BasePrice;
        if (existingItem is null)
        {
            var cappedQty = Math.Min(quantity, variant.StockQuantity);
            cart.Items.Add(new CartItem
            {
                CartId = cart.Id,
                ProductVariantId = variantId,
                Quantity = cappedQty,
                UnitPrice = unitPrice
            });
        }
        else
        {
            var desiredQty = existingItem.Quantity + quantity;
            if (desiredQty > variant.StockQuantity)
            {
                existingItem.Quantity = variant.StockQuantity;
                cart.LastActivityAtUtc = DateTime.UtcNow;
                await unitOfWork.SaveChangesAsync(cancellationToken);
                var cappedDto = await BuildCartDtoAsync(await ReloadCartAsync(cart.Id, cancellationToken), sessionId, cancellationToken);
                return new CartOperationResult(true, "Maximum available quantity added to your bag.", cappedDto);
            }

            existingItem.Quantity = desiredQty;
            existingItem.UnitPrice = unitPrice;
        }

        cart.LastActivityAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = await BuildCartDtoAsync(await ReloadCartAsync(cart.Id, cancellationToken), sessionId, cancellationToken);
        return new CartOperationResult(true, $"{variant.Product.Name} ({variant.Size}) added to bag.", dto);
    }

    public async Task<CartOperationResult> AddBundleAsync(
        string sessionId,
        int bundleId,
        Dictionary<int, int>? selectedVariants = null,
        int quantity = 1,
        string? userId = null,
        CancellationToken cancellationToken = default)
    {
        quantity = Math.Max(1, quantity);

        var bundle = await unitOfWork.Repository<ProductBundle>().Query()
            .Include(b => b.Items)
            .ThenInclude(bi => bi.Product)
            .ThenInclude(p => p.Variants)
            .FirstOrDefaultAsync(b => b.Id == bundleId && b.IsActive, cancellationToken);

        if (bundle is null || !bundle.Items.Any())
        {
            var current = await GetCartAsync(sessionId, userId, cancellationToken);
            return new CartOperationResult(false, "Bundle is unavailable.", current);
        }

        var resolvedMap = new Dictionary<int, int>();
        foreach (var item in bundle.Items)
        {
            ProductVariant? chosen = null;
            if (selectedVariants is not null && selectedVariants.TryGetValue(item.ProductId, out var chosenVariantId))
            {
                chosen = item.Product.Variants.FirstOrDefault(v => v.Id == chosenVariantId && v.IsActive && v.StockQuantity >= item.Quantity * quantity);
            }

            chosen ??= item.Product.Variants.FirstOrDefault(v => v.IsActive && v.StockQuantity >= item.Quantity * quantity);

            if (chosen is null)
            {
                var current = await GetCartAsync(sessionId, userId, cancellationToken);
                return new CartOperationResult(false, $"Insufficient stock for {item.Product.Name} in this bundle.", current);
            }

            resolvedMap[item.ProductId] = chosen.Id;
        }

        var serializedVariants = JsonSerializer.Serialize(resolvedMap);
        var cart = (await LoadActiveCartAsync(sessionId, userId, createIfMissing: true, cancellationToken))!;
        var existingItem = cart.Items.FirstOrDefault(i =>
            i.ProductBundleId == bundleId && i.BundleSelectedVariantsJson == serializedVariants);

        if (existingItem is null)
        {
            cart.Items.Add(new CartItem
            {
                CartId = cart.Id,
                ProductBundleId = bundleId,
                BundleSelectedVariantsJson = serializedVariants,
                Quantity = quantity,
                UnitPrice = bundle.BundlePrice
            });
        }
        else
        {
            existingItem.Quantity += quantity;
            existingItem.UnitPrice = bundle.BundlePrice;
        }

        cart.LastActivityAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = await BuildCartDtoAsync(await ReloadCartAsync(cart.Id, cancellationToken), sessionId, cancellationToken);
        return new CartOperationResult(true, $"{bundle.Name} added to bag.", dto);
    }

    public async Task<CartOperationResult> UpdateItemQuantityAsync(
        string sessionId,
        int cartItemId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        var cart = await LoadActiveCartAsync(sessionId, null, createIfMissing: false, cancellationToken);
        if (cart is null)
        {
            return new CartOperationResult(false, "Cart not found.", await BuildCartDtoAsync(null, sessionId, cancellationToken));
        }

        var item = cart.Items.FirstOrDefault(i => i.Id == cartItemId);
        if (item is null)
        {
            return new CartOperationResult(false, "Item not found in bag.", await BuildCartDtoAsync(cart, sessionId, cancellationToken));
        }

        if (quantity <= 0)
        {
            cart.Items.Remove(item);
            unitOfWork.Repository<CartItem>().Remove(item);
        }
        else if (item.ProductVariant is not null && quantity > item.ProductVariant.StockQuantity)
        {
            item.Quantity = Math.Max(1, item.ProductVariant.StockQuantity);
        }
        else
        {
            item.Quantity = quantity;
        }

        cart.LastActivityAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = await BuildCartDtoAsync(await ReloadCartAsync(cart.Id, cancellationToken), sessionId, cancellationToken);
        return new CartOperationResult(true, "Bag updated.", dto);
    }

    public async Task<CartOperationResult> RemoveItemAsync(
        string sessionId,
        int cartItemId,
        CancellationToken cancellationToken = default)
        => await UpdateItemQuantityAsync(sessionId, cartItemId, 0, cancellationToken);

    public async Task<CartOperationResult> ApplyCouponAsync(
        string sessionId,
        string code,
        CancellationToken cancellationToken = default)
    {
        var normalizedCode = code.Trim().ToUpperInvariant();
        var cart = await LoadActiveCartAsync(sessionId, null, createIfMissing: false, cancellationToken);
        if (cart is null || !cart.Items.Any())
        {
            return new CartOperationResult(false, "Add items to your bag before applying a coupon.", await BuildCartDtoAsync(cart, sessionId, cancellationToken));
        }

        var coupon = await unitOfWork.Repository<Coupon>().Query()
            .FirstOrDefaultAsync(c => c.Code == normalizedCode, cancellationToken);

        var subtotal = cart.Items.Sum(i => i.UnitPrice * i.Quantity);
        var (isValid, error, _) = CouponCalculator.Evaluate(coupon, subtotal);
        if (!isValid || coupon is null)
        {
            return new CartOperationResult(false, error ?? "Invalid coupon code.", await BuildCartDtoAsync(cart, sessionId, cancellationToken));
        }

        cart.CouponId = coupon.Id;
        cart.Coupon = coupon;
        cart.LastActivityAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);

        var dto = await BuildCartDtoAsync(await ReloadCartAsync(cart.Id, cancellationToken), sessionId, cancellationToken);
        return new CartOperationResult(true, $"Coupon {coupon.Code} applied.", dto);
    }

    public async Task<CartOperationResult> RemoveCouponAsync(
        string sessionId,
        CancellationToken cancellationToken = default)
    {
        var cart = await LoadActiveCartAsync(sessionId, null, createIfMissing: false, cancellationToken);
        if (cart is not null)
        {
            cart.CouponId = null;
            cart.Coupon = null;
            cart.LastActivityAtUtc = DateTime.UtcNow;
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        var dto = await BuildCartDtoAsync(cart is null ? null : await ReloadCartAsync(cart.Id, cancellationToken), sessionId, cancellationToken);
        return new CartOperationResult(true, "Coupon removed.", dto);
    }

    public async Task CaptureCheckoutContactAsync(
        string sessionId,
        string? name,
        string? phone,
        string? email,
        CancellationToken cancellationToken = default)
    {
        var cart = await LoadActiveCartAsync(sessionId, null, createIfMissing: false, cancellationToken);
        if (cart is null)
        {
            return;
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            cart.CustomerName = name.Trim();
        }
        if (!string.IsNullOrWhiteSpace(phone))
        {
            cart.CustomerPhone = phone.Trim();
        }
        if (!string.IsNullOrWhiteSpace(email))
        {
            cart.CustomerEmail = email.Trim();
        }

        cart.LastActivityAtUtc = DateTime.UtcNow;
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Cart?> LoadActiveCartAsync(
        string sessionId,
        string? userId,
        bool createIfMissing,
        CancellationToken cancellationToken)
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

        if (cart is null && createIfMissing)
        {
            // Reuse or rotate old converted cart session cleanly
            var oldCart = await unitOfWork.Repository<Cart>().Query()
                .FirstOrDefaultAsync(c => c.SessionId == sessionId, cancellationToken);

            if (oldCart is not null && oldCart.IsConvertedToOrder)
            {
                oldCart.SessionId = $"{oldCart.SessionId}-done-{oldCart.Id}";
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }

            cart = new Cart
            {
                SessionId = sessionId,
                UserId = userId,
                LastActivityAtUtc = DateTime.UtcNow
            };
            await unitOfWork.Repository<Cart>().AddAsync(cart, cancellationToken);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        else if (cart is not null && string.IsNullOrWhiteSpace(cart.UserId) && !string.IsNullOrWhiteSpace(userId))
        {
            cart.UserId = userId;
        }

        return cart;
    }

    private Task<Cart?> ReloadCartAsync(int cartId, CancellationToken cancellationToken)
        => unitOfWork.Repository<Cart>().Query()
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
            .FirstOrDefaultAsync(c => c.Id == cartId, cancellationToken);

    private async Task<CartDto> BuildCartDtoAsync(Cart? cart, string sessionId, CancellationToken cancellationToken)
    {
        var settings = await settingsService.GetAsync(cancellationToken);
        var threshold = settings.FreeShippingThreshold;

        if (cart is null || !cart.Items.Any())
        {
            return new CartDto(
                cart?.Id ?? 0,
                sessionId,
                [],
                0,
                0m,
                0m,
                null,
                threshold,
                threshold,
                0,
                false,
                0m);
        }

        var items = new List<CartItemDto>(cart.Items.Count);
        foreach (var item in cart.Items.OrderBy(i => i.Id))
        {
            if (item.ProductBundle is not null)
            {
                var summary = BuildBundleSummary(item);
                items.Add(new CartItemDto(
                    item.Id,
                    true,
                    null,
                    null,
                    item.ProductBundleId,
                    item.ProductBundle.Name,
                    null,
                    summary,
                    item.ProductBundle.Slug.ToUpperInvariant(),
                    item.ProductBundle.ImageUrl ?? "/images/products/bundle-uniform.svg",
                    item.UnitPrice,
                    item.Quantity,
                    item.UnitPrice * item.Quantity,
                    10));
            }
            else if (item.ProductVariant is not null)
            {
                var product = item.ProductVariant.Product;
                var img = product.Media.FirstOrDefault(m => m.IsPrimary)?.Url
                          ?? product.Media.OrderBy(m => m.DisplayOrder).FirstOrDefault()?.Url
                          ?? "/images/products/hoodie-obsidian-front.svg";

                items.Add(new CartItemDto(
                    item.Id,
                    false,
                    product.Id,
                    item.ProductVariantId,
                    null,
                    product.Name,
                    product.Slug,
                    $"{item.ProductVariant.Size} / {item.ProductVariant.Color}",
                    item.ProductVariant.Sku,
                    img,
                    item.UnitPrice,
                    item.Quantity,
                    item.UnitPrice * item.Quantity,
                    item.ProductVariant.StockQuantity));
            }
        }

        var subtotal = items.Sum(i => i.LineTotal);
        decimal discountAmount = 0m;
        string? appliedCode = null;

        if (cart.Coupon is not null)
        {
            var (valid, _, evaluatedDiscount) = CouponCalculator.Evaluate(cart.Coupon, subtotal);
            if (valid)
            {
                discountAmount = evaluatedDiscount;
                appliedCode = cart.Coupon.Code;
            }
        }

        var discountedSubtotal = Math.Max(0m, subtotal - discountAmount);
        var qualifies = threshold > 0 && discountedSubtotal >= threshold;
        var remaining = threshold <= 0 ? 0m : Math.Max(0m, threshold - discountedSubtotal);
        var progress = threshold <= 0
            ? 100
            : (int)Math.Min(100, Math.Round((discountedSubtotal / threshold) * 100m));

        return new CartDto(
            cart.Id,
            sessionId,
            items,
            items.Sum(i => i.Quantity),
            subtotal,
            discountAmount,
            appliedCode,
            threshold,
            remaining,
            progress,
            qualifies,
            discountedSubtotal);
    }

    private static string BuildBundleSummary(CartItem item)
    {
        if (item.ProductBundle is null)
        {
            return "Bundle";
        }

        Dictionary<int, int>? selected = null;
        if (!string.IsNullOrWhiteSpace(item.BundleSelectedVariantsJson))
        {
            try
            {
                selected = JsonSerializer.Deserialize<Dictionary<int, int>>(item.BundleSelectedVariantsJson);
            }
            catch
            {
                selected = null;
            }
        }

        var parts = new List<string>();
        foreach (var bi in item.ProductBundle.Items)
        {
            if (selected is not null && selected.TryGetValue(bi.ProductId, out var vid))
            {
                var v = bi.Product.Variants.FirstOrDefault(x => x.Id == vid);
                if (v is not null)
                {
                    parts.Add($"{bi.Product.Name.Split(' ')[0]}: {v.Size}");
                    continue;
                }
            }

            parts.Add(bi.Product.Name);
        }

        return string.Join(" • ", parts);
    }
}
