namespace FCStore.Application.Options;

public sealed class BostaOptions
{
    public const string SectionName = "Bosta";
    public string BaseUrl { get; set; } = "https://app.bosta.co/api/v2";
    public string ApiKey { get; set; } = string.Empty;
    public string WebhookSecret { get; set; } = string.Empty;
    public bool IsEnabled { get; set; }
}
