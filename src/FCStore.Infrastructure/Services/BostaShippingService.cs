using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using FCStore.Application.Interfaces.Services;
using FCStore.Application.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FCStore.Infrastructure.Services;

public sealed class BostaShippingService(
    HttpClient httpClient,
    IOptions<BostaOptions> options,
    ILogger<BostaShippingService> logger) : IShippingProviderService
{
    private readonly BostaOptions _options = options.Value;

    public async Task<CreateShipmentResult> CreateShipmentAsync(
        CreateShipmentRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!_options.IsEnabled || string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            logger.LogInformation("Bosta integration disabled or unconfigured; returning stub shipment for {OrderNumber}", request.OrderNumber);
            var stubTracking = $"BOSTA-STUB-{request.OrderNumber}";
            return new CreateShipmentResult(true, stubTracking, stubTracking, "PendingPickup (Stub)", null);
        }

        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, $"{_options.BaseUrl.TrimEnd('/')}/deliveries");
            message.Headers.Authorization = new AuthenticationHeaderValue(_options.ApiKey);
            message.Content = JsonContent.Create(new
            {
                type = 10,
                specs = new
                {
                    packageDetails = new
                    {
                        itemsCount = Math.Max(1, request.ItemsCount),
                        description = request.PackageDescription
                    }
                },
                notes = request.DeliveryNotes,
                cod = request.CashOnDeliveryAmount,
                dropOffAddress = new
                {
                    city = request.BostaCityCode ?? request.GovernorateName,
                    zone = request.CityOrArea,
                    firstLine = request.StreetAddress,
                    buildingNumber = request.BuildingFloorApartment
                },
                receiver = new
                {
                    firstName = request.CustomerName,
                    phone = request.CustomerPhone,
                    secondPhone = request.SecondaryPhone
                },
                businessReference = request.OrderNumber
            });

            using var response = await httpClient.SendAsync(message, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                logger.LogWarning("Bosta create shipment failed ({Status}): {Body}", response.StatusCode, body);
                return new CreateShipmentResult(false, null, null, null, $"Bosta API error {(int)response.StatusCode}");
            }

            using var doc = JsonDocument.Parse(body);
            var data = doc.RootElement.TryGetProperty("data", out var d) ? d : doc.RootElement;
            var trackingNumber = data.TryGetProperty("trackingNumber", out var tn) ? tn.GetString() : null;
            var shipmentId = data.TryGetProperty("_id", out var id) ? id.GetString() : null;
            var state = data.TryGetProperty("state", out var st) && st.TryGetProperty("value", out var sv)
                ? sv.GetString()
                : "Created";

            return new CreateShipmentResult(true, trackingNumber, shipmentId, state, null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error creating Bosta shipment for {OrderNumber}", request.OrderNumber);
            return new CreateShipmentResult(false, null, null, null, ex.Message);
        }
    }

    public async Task<ShipmentTrackingResult> GetTrackingAsync(
        string trackingNumber,
        CancellationToken cancellationToken = default)
    {
        if (!_options.IsEnabled || string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            return new ShipmentTrackingResult(
                true,
                trackingNumber,
                "In Transit (Stub)",
                null,
                [new ShipmentTrackingEvent(DateTime.UtcNow, "Shipment Created (Stub)", "Cairo Hub")],
                null);
        }

        try
        {
            using var message = new HttpRequestMessage(
                HttpMethod.Get,
                $"{_options.BaseUrl.TrimEnd('/')}/deliveries/business/{Uri.EscapeDataString(trackingNumber)}");
            message.Headers.Authorization = new AuthenticationHeaderValue(_options.ApiKey);

            using var response = await httpClient.SendAsync(message, cancellationToken);
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return new ShipmentTrackingResult(false, trackingNumber, null, null, [], $"Bosta tracking error {(int)response.StatusCode}");
            }

            using var doc = JsonDocument.Parse(body);
            var data = doc.RootElement.TryGetProperty("data", out var d) ? d : doc.RootElement;
            var currentState = data.TryGetProperty("CurrentStatus", out var cs) && cs.TryGetProperty("state", out var sv)
                ? sv.GetString()
                : "Unknown";

            return new ShipmentTrackingResult(true, trackingNumber, currentState, null, [], null);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error fetching Bosta tracking for {TrackingNumber}", trackingNumber);
            return new ShipmentTrackingResult(false, trackingNumber, null, null, [], ex.Message);
        }
    }
}
