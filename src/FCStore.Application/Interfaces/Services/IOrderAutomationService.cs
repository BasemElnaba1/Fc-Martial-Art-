using FCStore.Domain.Enums;

namespace FCStore.Application.Interfaces.Services;

public interface IOrderAutomationService
{
    Task<OrderTransitionResult> ApplyStatusTransitionAsync(int orderId, OrderStatus newStatus, CancellationToken cancellationToken = default);
    Task TryAutoCreateShipmentAsync(int orderId, CancellationToken cancellationToken = default);
    Task SyncActiveShipmentsAsync(CancellationToken cancellationToken = default);
    Task RunHousekeepingAsync(CancellationToken cancellationToken = default);
}

public sealed record OrderTransitionResult(
    bool Succeeded,
    bool StockRestored,
    bool PaymentMarkedPaid,
    string Message);
