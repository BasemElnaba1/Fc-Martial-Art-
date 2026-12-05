namespace FCStore.Application.Options;

public sealed class AdminSeedOptions
{
    public const string SectionName = "AdminSeed";
    public string Email { get; set; } = "admin@fcstore.eg";
    public string Password { get; set; } = "FcAdmin@2026!";
    public string FullName { get; set; } = "FC Store Administrator";
}
