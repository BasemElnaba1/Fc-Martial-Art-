namespace FCStore.Application.Options;

public sealed class KashierOptions
{
    public const string SectionName = "Kashier";
    public string BaseUrl { get; set; } = "https://checkout.kashier.io";
    public string MerchantId { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;
    public string Mode { get; set; } = "test";
}
