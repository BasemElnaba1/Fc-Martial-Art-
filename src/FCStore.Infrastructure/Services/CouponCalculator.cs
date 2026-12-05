using FCStore.Domain.Entities;
using FCStore.Domain.Enums;

namespace FCStore.Infrastructure.Services;

internal static class CouponCalculator
{
    public static (bool IsValid, string? Error, decimal DiscountAmount) Evaluate(Coupon? coupon, decimal subtotal)
    {
        if (coupon is null)
        {
            return (false, "Coupon not found.", 0m);
        }

        var now = DateTime.UtcNow;
        if (!coupon.IsActive)
        {
            return (false, "This coupon is inactive.", 0m);
        }

        if (coupon.StartsAtUtc.HasValue && coupon.StartsAtUtc.Value > now)
        {
            return (false, "This coupon is not active yet.", 0m);
        }

        if (coupon.ExpiresAtUtc.HasValue && coupon.ExpiresAtUtc.Value < now)
        {
            return (false, "This coupon has expired.", 0m);
        }

        if (coupon.MaxUsageCount.HasValue && coupon.CurrentUsageCount >= coupon.MaxUsageCount.Value)
        {
            return (false, "This coupon usage limit has been reached.", 0m);
        }

        if (coupon.MinimumOrderAmount.HasValue && subtotal < coupon.MinimumOrderAmount.Value)
        {
            return (false, $"Minimum order of {coupon.MinimumOrderAmount.Value:N0} EGP is required for this coupon.", 0m);
        }

        decimal discount = coupon.DiscountType == DiscountType.Percentage
            ? Math.Round(subtotal * (coupon.DiscountValue / 100m), 2, MidpointRounding.AwayFromZero)
            : coupon.DiscountValue;

        if (coupon.MaximumDiscountAmount.HasValue && discount > coupon.MaximumDiscountAmount.Value)
        {
            discount = coupon.MaximumDiscountAmount.Value;
        }

        discount = Math.Min(discount, subtotal);
        return (true, null, Math.Max(0m, discount));
    }
}
