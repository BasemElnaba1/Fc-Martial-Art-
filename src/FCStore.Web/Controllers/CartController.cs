using System.Security.Claims;
using FCStore.Application.Interfaces.Services;
using FCStore.Web.Infrastructure;
using Microsoft.AspNetCore.Mvc;

namespace FCStore.Web.Controllers;

public sealed class CartController(ICartService cartService) : Controller
{
    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    [HttpGet]
    public async Task<IActionResult> Drawer(CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var cart = await cartService.GetCartAsync(sessionId, CurrentUserId, cancellationToken);
        return Json(cart);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add([FromBody] AddCartVariantRequest request, CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var result = await cartService.AddVariantAsync(sessionId, request.VariantId, request.Quantity, CurrentUserId, cancellationToken);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddBundle([FromBody] AddCartBundleRequest request, CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var result = await cartService.AddBundleAsync(sessionId, request.BundleId, request.SelectedVariants, request.Quantity, CurrentUserId, cancellationToken);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update([FromBody] UpdateCartItemRequest request, CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var result = await cartService.UpdateItemQuantityAsync(sessionId, request.CartItemId, request.Quantity, cancellationToken);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Remove([FromBody] RemoveCartItemRequest request, CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var result = await cartService.RemoveItemAsync(sessionId, request.CartItemId, cancellationToken);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyCoupon([FromBody] ApplyCouponRequest request, CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var result = await cartService.ApplyCouponAsync(sessionId, request.Code ?? string.Empty, cancellationToken);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveCoupon(CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var result = await cartService.RemoveCouponAsync(sessionId, cancellationToken);
        return Json(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CaptureContact([FromBody] CaptureContactRequest request, CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        await cartService.CaptureCheckoutContactAsync(sessionId, request.Name, request.Phone, request.Email, cancellationToken);
        return Ok(new { saved = true });
    }

    public sealed record AddCartVariantRequest(int VariantId, int Quantity = 1);
    public sealed record AddCartBundleRequest(int BundleId, Dictionary<int, int>? SelectedVariants, int Quantity = 1);
    public sealed record UpdateCartItemRequest(int CartItemId, int Quantity);
    public sealed record RemoveCartItemRequest(int CartItemId);
    public sealed record ApplyCouponRequest(string? Code);
    public sealed record CaptureContactRequest(string? Name, string? Phone, string? Email);
}
