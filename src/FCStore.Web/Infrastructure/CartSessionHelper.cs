namespace FCStore.Web.Infrastructure;

public static class CartSessionHelper
{
    public const string CookieName = ".FCStore.CartId";

    public static string GetOrCreateSessionId(HttpContext context)
    {
        if (context.Request.Cookies.TryGetValue(CookieName, out var existing) && !string.IsNullOrWhiteSpace(existing))
        {
            return existing;
        }

        var sessionId = Guid.NewGuid().ToString("N");
        context.Response.Cookies.Append(CookieName, sessionId, new CookieOptions
        {
            HttpOnly = true,
            IsEssential = true,
            SameSite = SameSiteMode.Lax,
            Expires = DateTimeOffset.UtcNow.AddDays(30)
        });

        return sessionId;
    }
}
