using FCStore.Domain.Enums;

namespace FCStore.Application.Interfaces.Services;

public interface ICheckoutService
{
    Task<PlaceOrderResult> PlaceOrderAsync(
        PlaceOrderRequest request,
        string sessionId,
        string? userId,
        CancellationToken cancellationToken = default);
}

public sealed record PlaceOrderRequest(
    string CustomerFullName,
    string CustomerPhone,
    string? CustomerSecondaryPhone,
    string? CustomerEmail,
    int GovernorateId,
    string CityOrArea,
    string StreetAddress,
    string? BuildingFloorApartment,
    string? DeliveryNotes,
    PaymentMethod PaymentMethod,
    string? TransferReferenceNote,
    Stream? TransferProofStream,
    string? TransferProofFileName,
    string ReturnUrlBase,
    string WebhookUrlBase);

public sealed record PlaceOrderResult(
    bool Succeeded,
    string? OrderNumber,
    string? RedirectUrl,
    string? ErrorMessage);
