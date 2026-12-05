namespace FCStore.Application.Interfaces.Services;

public interface IShippingProviderService
{
    Task<CreateShipmentResult> CreateShipmentAsync(CreateShipmentRequest request, CancellationToken cancellationToken = default);
    Task<ShipmentTrackingResult> GetTrackingAsync(string trackingNumber, CancellationToken cancellationToken = default);
}

public sealed record CreateShipmentRequest(
    string OrderNumber,
    string CustomerName,
    string CustomerPhone,
    string? SecondaryPhone,
    string GovernorateName,
    string? BostaCityCode,
    string CityOrArea,
    string StreetAddress,
    string? BuildingFloorApartment,
    string? DeliveryNotes,
    decimal CashOnDeliveryAmount,
    int ItemsCount,
    string PackageDescription);

public sealed record CreateShipmentResult(
    bool Succeeded,
    string? TrackingNumber,
    string? ExternalShipmentId,
    string? Status,
    string? ErrorMessage);

public sealed record ShipmentTrackingResult(
    bool Succeeded,
    string TrackingNumber,
    string? CurrentStatus,
    string? EstimatedDelivery,
    IReadOnlyList<ShipmentTrackingEvent> Events,
    string? ErrorMessage);

public sealed record ShipmentTrackingEvent(
    DateTime TimestampUtc,
    string State,
    string? HubName);
