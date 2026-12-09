namespace FCStore.Application.Interfaces.Services;

public interface IWhatsAppService
{
    Task<bool> SendOrderConfirmationAsync(int orderId, CancellationToken cancellationToken = default);
    Task<bool> SendAdminOrderAlertAsync(int orderId, CancellationToken cancellationToken = default);
    Task<bool> SendAbandonedCartRecoveryAsync(int cartId, string recoveryCouponCode, decimal discountPercent, CancellationToken cancellationToken = default);
    Task<bool> SendPaymentStatusUpdateAsync(int orderId, bool approved, string? note = null, CancellationToken cancellationToken = default);
}
