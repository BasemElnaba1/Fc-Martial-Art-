namespace FCStore.Application.Interfaces.Services;

public interface ICartService
{
    Task<CartDto> GetCartAsync(string sessionId, string? userId = null, CancellationToken cancellationToken = default);
    Task<CartOperationResult> AddVariantAsync(string sessionId, int variantId, int quantity = 1, string? userId = null, CancellationToken cancellationToken = default);
    Task<CartOperationResult> AddBundleAsync(string sessionId, int bundleId, Dictionary<int, int>? selectedVariants = null, int quantity = 1, string? userId = null, CancellationToken cancellationToken = default);
    Task<CartOperationResult> UpdateItemQuantityAsync(string sessionId, int cartItemId, int quantity, CancellationToken cancellationToken = default);
    Task<CartOperationResult> RemoveItemAsync(string sessionId, int cartItemId, CancellationToken cancellationToken = default);
    Task<CartOperationResult> ApplyCouponAsync(string sessionId, string code, CancellationToken cancellationToken = default);
    Task<CartOperationResult> RemoveCouponAsync(string sessionId, CancellationToken cancellationToken = default);
    Task CaptureCheckoutContactAsync(string sessionId, string? name, string? phone, string? email, CancellationToken cancellationToken = default);
}

public sealed record CartDto(
    int CartId,
    string SessionId,
    IReadOnlyList<CartItemDto> Items,
    int TotalItems,
    decimal Subtotal,
    decimal DiscountAmount,
    string? AppliedCouponCode,
    decimal FreeShippingThreshold,
    decimal RemainingForFreeShipping,
    int FreeShippingProgressPercent,
    bool QualifiesForFreeShipping,
    decimal EstimatedTotalBeforeShipping);

public sealed record CartItemDto(
    int Id,
    bool IsBundle,
    int? ProductId,
    int? ProductVariantId,
    int? ProductBundleId,
    string Name,
    string? ProductSlug,
    string? VariantSummary,
    string? Sku,
    string? ImageUrl,
    decimal UnitPrice,
    int Quantity,
    decimal LineTotal,
    int MaxAvailableStock);

public sealed record CartOperationResult(
    bool Succeeded,
    string Message,
    CartDto Cart);
