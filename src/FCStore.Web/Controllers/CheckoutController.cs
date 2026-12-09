using System.Security.Claims;
using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using FCStore.Infrastructure.Identity;
using FCStore.Web.Infrastructure;
using FCStore.Web.ViewModels;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FCStore.Web.Controllers;

public sealed class CheckoutController(
    ICartService cartService,
    ICheckoutService checkoutService,
    IStoreSettingsService settingsService,
    IUnitOfWork unitOfWork,
    UserManager<ApplicationUser> userManager) : Controller
{
    private static readonly HashSet<string> AllowedProofExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var cart = await cartService.GetCartAsync(sessionId, User.FindFirstValue(ClaimTypes.NameIdentifier), cancellationToken);

        if (!cart.Items.Any())
        {
            TempData["CartNotice"] = "Your shopping bag is empty. Add items before checking out.";
            return RedirectToAction("Index", "Shop");
        }

        var settings = await settingsService.GetAsync(cancellationToken);
        var governorates = await unitOfWork.Repository<Governorate>().Query()
            .AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.DisplayOrder)
            .ToListAsync(cancellationToken);

        var model = new CheckoutViewModel
        {
            Cart = cart,
            Settings = settings,
            Governorates = governorates,
            GovernorateId = 0
        };

        if (User.Identity?.IsAuthenticated == true)
        {
            var user = await userManager.GetUserAsync(User);
            var lastOrder = user is null
                ? null
                : await unitOfWork.Repository<Order>().Query()
                    .AsNoTracking()
                    .Where(o => o.UserId == user.Id)
                    .OrderByDescending(o => o.Id)
                    .FirstOrDefaultAsync(cancellationToken);

            model.CustomerFullName = !string.IsNullOrWhiteSpace(user?.FullName)
                ? user.FullName
                : lastOrder?.CustomerFullName ?? string.Empty;
            model.CustomerPhone = !string.IsNullOrWhiteSpace(user?.PhoneNumber)
                ? user.PhoneNumber
                : lastOrder?.CustomerPhone ?? string.Empty;
            model.CustomerSecondaryPhone = lastOrder?.CustomerSecondaryPhone;
            model.CustomerEmail = !string.IsNullOrWhiteSpace(user?.Email)
                ? user.Email
                : lastOrder?.CustomerEmail;

            if (lastOrder is not null)
            {
                if (governorates.Any(g => g.Id == lastOrder.GovernorateId))
                {
                    model.GovernorateId = lastOrder.GovernorateId;
                }
                model.CityOrArea = lastOrder.CityOrArea;
                model.StreetAddress = lastOrder.StreetAddress;
                model.BuildingFloorApartment = lastOrder.BuildingFloorApartment;
            }
        }

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel model, CancellationToken cancellationToken)
    {
        var sessionId = CartSessionHelper.GetOrCreateSessionId(HttpContext);
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var cart = await cartService.GetCartAsync(sessionId, userId, cancellationToken);
        var settings = await settingsService.GetAsync(cancellationToken);
        var governorates = await unitOfWork.Repository<Governorate>().Query()
            .AsNoTracking()
            .Where(g => g.IsActive)
            .OrderBy(g => g.DisplayOrder)
            .ToListAsync(cancellationToken);

        model.Cart = cart;
        model.Settings = settings;
        model.Governorates = governorates;

        var selectedGov = governorates.FirstOrDefault(g => g.Id == model.GovernorateId);
        if (selectedGov is null)
        {
            ModelState.AddModelError(nameof(model.GovernorateId), "Please choose your Governorate.");
        }
        else
        {
            var detectedGov = DetectMentionedGovernorate(model.CityOrArea, governorates)
                ?? DetectMentionedGovernorate(model.StreetAddress, governorates);

            if (detectedGov is not null && detectedGov.Id != selectedGov.Id)
            {
                ModelState.AddModelError(
                    nameof(model.GovernorateId),
                    $"Your address mentions {detectedGov.NameEn} ({detectedGov.NameAr}), but {selectedGov.NameEn} is selected. Please select {detectedGov.NameEn} so shipping is calculated accurately.");
            }
        }

        if (model.PaymentMethod is not (PaymentMethod.CashOnDelivery or PaymentMethod.InstaPay))
        {
            ModelState.AddModelError(nameof(model.PaymentMethod), "Please select Cash on Delivery or InstaPay.");
        }

        var isManualTransfer = model.PaymentMethod == PaymentMethod.InstaPay;
        if (isManualTransfer)
        {
            if (model.TransferProofFile is null || model.TransferProofFile.Length == 0)
            {
                ModelState.AddModelError(nameof(model.TransferProofFile), "Please upload a screenshot of your InstaPay transfer receipt.");
            }
            else
            {
                var ext = Path.GetExtension(model.TransferProofFile.FileName);
                if (!AllowedProofExtensions.Contains(ext))
                {
                    ModelState.AddModelError(nameof(model.TransferProofFile), "Only JPG, PNG, or WEBP images are allowed.");
                }
                else if (model.TransferProofFile.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(nameof(model.TransferProofFile), "Screenshot size must be 5 MB or less.");
                }
            }
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        await using var proofStream = model.TransferProofFile?.OpenReadStream();
        var baseUrl = $"{Request.Scheme}://{Request.Host}";
        var result = await checkoutService.PlaceOrderAsync(new PlaceOrderRequest(
            model.CustomerFullName,
            model.CustomerPhone,
            model.CustomerSecondaryPhone,
            model.CustomerEmail,
            model.GovernorateId,
            model.CityOrArea,
            model.StreetAddress,
            model.BuildingFloorApartment,
            model.DeliveryNotes,
            model.PaymentMethod,
            model.TransferReferenceNote,
            proofStream,
            model.TransferProofFile?.FileName,
            $"{baseUrl}/Checkout/GatewayReturn",
            baseUrl),
            sessionId,
            userId,
            cancellationToken);

        if (!result.Succeeded || string.IsNullOrWhiteSpace(result.OrderNumber))
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Could not place order.");
            return View(model);
        }

        if (!string.IsNullOrWhiteSpace(result.RedirectUrl))
        {
            return Redirect(result.RedirectUrl);
        }

        return RedirectToAction(nameof(Confirmation), new { orderNumber = result.OrderNumber });
    }

    [HttpGet("/Checkout/Confirmation/{orderNumber}")]
    public async Task<IActionResult> Confirmation(string orderNumber, CancellationToken cancellationToken)
    {
        var order = await unitOfWork.Repository<Order>().Query()
            .AsNoTracking()
            .Include(o => o.Governorate)
            .Include(o => o.Items)
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken);

        if (order is null)
        {
            return NotFound();
        }

        return View(new OrderConfirmationViewModel
        {
            Order = order,
            Settings = await settingsService.GetAsync(cancellationToken)
        });
    }

    [HttpGet("/Checkout/GatewayReturn")]
    public async Task<IActionResult> GatewayReturn(string orderNumber, string? provider, bool stub = false, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            return RedirectToAction("Index", "Home");
        }

        var order = await unitOfWork.Repository<Order>().Query()
            .FirstOrDefaultAsync(o => o.OrderNumber == orderNumber, cancellationToken);

        if (order is not null && stub && order.PaymentStatus == PaymentStatus.Pending)
        {
            order.PaymentStatus = PaymentStatus.Paid;
            order.Status = OrderStatus.Confirmed;
            order.PaymentGatewayName ??= provider;
            order.PaymentGatewayTransactionId = $"STUB-TXN-{Guid.NewGuid().ToString("N")[..8].ToUpperInvariant()}";
            unitOfWork.Repository<Order>().Update(order);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        return RedirectToAction(nameof(Confirmation), new { orderNumber });
    }

    private static Governorate? DetectMentionedGovernorate(string? text, IReadOnlyList<Governorate> governorates)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var normalized = NormalizeLocationText(text);
        if (string.IsNullOrEmpty(normalized))
        {
            return null;
        }

        var aliasToGovernorate = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["portsaid"] = "Port Said",
            ["بورسعيد"] = "Port Said",
            ["portfouad"] = "Port Said",
            ["portfoad"] = "Port Said",
            ["بورفؤاد"] = "Port Said",
            ["بورفواد"] = "Port Said",
            ["القاهره"] = "Cairo",
            ["cairo"] = "Cairo",
            ["newcairo"] = "Cairo",
            ["nasrcity"] = "Cairo",
            ["maadi"] = "Cairo",
            ["heliopolis"] = "Cairo",
            ["التجمع"] = "Cairo",
            ["المعادي"] = "Cairo",
            ["مدينهنصر"] = "Cairo",
            ["الجيزه"] = "Giza",
            ["giza"] = "Giza",
            ["sheikhzayed"] = "Giza",
            ["الشيخزايد"] = "Giza",
            ["october"] = "Giza",
            ["اكتوبر"] = "Giza",
            ["الاسكندريه"] = "Alexandria",
            ["اسكندريه"] = "Alexandria",
            ["alexandria"] = "Alexandria",
            ["alex"] = "Alexandria",
            ["الغردقه"] = "Red Sea",
            ["hurghada"] = "Red Sea",
            ["شرمالشيخ"] = "South Sinai",
            ["sharm"] = "South Sinai",
            ["المنصوره"] = "Dakahlia",
            ["mansoura"] = "Dakahlia",
            ["طنطا"] = "Gharbia",
            ["tanta"] = "Gharbia",
            ["الزقازيق"] = "Sharqia",
            ["zagazig"] = "Sharqia"
        };

        foreach (var gov in governorates)
        {
            var enNorm = NormalizeLocationText(gov.NameEn);
            var arNorm = NormalizeLocationText(gov.NameAr);
            if ((!string.IsNullOrEmpty(enNorm) && normalized.Contains(enNorm, StringComparison.Ordinal))
                || (!string.IsNullOrEmpty(arNorm) && normalized.Contains(arNorm, StringComparison.Ordinal)))
            {
                return gov;
            }
        }

        foreach (var (alias, govNameEn) in aliasToGovernorate)
        {
            if (normalized.Contains(alias, StringComparison.Ordinal))
            {
                return governorates.FirstOrDefault(g => string.Equals(g.NameEn, govNameEn, StringComparison.OrdinalIgnoreCase));
            }
        }

        return null;
    }

    private static string NormalizeLocationText(string input)
    {
        var chars = input.Trim().ToLowerInvariant()
            .Replace('أ', 'ا')
            .Replace('إ', 'ا')
            .Replace('آ', 'ا')
            .Replace('ة', 'ه')
            .Replace('ى', 'ي')
            .Replace('ؤ', 'و')
            .Replace('ئ', 'ي')
            .Where(char.IsLetterOrDigit)
            .ToArray();

        return new string(chars);
    }
}
