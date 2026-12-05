using System.ComponentModel.DataAnnotations;
using FCStore.Application.Interfaces.Services;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace FCStore.Web.ViewModels;

public sealed class HomeViewModel
{
    public StoreSetting Settings { get; set; } = new();
    public IReadOnlyList<Product> FeaturedProducts { get; set; } = [];
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public IReadOnlyList<ProductBundle> Bundles { get; set; } = [];
    public IReadOnlyList<CustomerReview> Reviews { get; set; } = [];
}

public sealed class ShopViewModel
{
    public IReadOnlyList<Product> Products { get; set; } = [];
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public string? SelectedCategorySlug { get; set; }
    public string? SelectedSize { get; set; }
    public string? SelectedColor { get; set; }
    public ProductBadge? SelectedBadge { get; set; }
    public string? SearchQuery { get; set; }
    public string? SortBy { get; set; }
    public IReadOnlyList<string> AvailableSizes { get; set; } = [];
    public IReadOnlyList<string> AvailableColors { get; set; } = [];
}

public sealed class ProductDetailsViewModel
{
    public Product Product { get; set; } = null!;
    public IReadOnlyList<Product> RelatedProducts { get; set; } = [];
    public IReadOnlyList<CustomerReview> Reviews { get; set; } = [];
    public StoreSetting Settings { get; set; } = new();
}

public sealed class BundlesViewModel
{
    public IReadOnlyList<ProductBundle> Bundles { get; set; } = [];
}

public sealed class CheckoutViewModel
{
    [ValidateNever]
    public CartDto Cart { get; set; } = null!;

    [ValidateNever]
    public StoreSetting Settings { get; set; } = new();

    [ValidateNever]
    public IReadOnlyList<Governorate> Governorates { get; set; } = [];

    [Required(ErrorMessage = "Full name is required.")]
    [MaxLength(160)]
    public string CustomerFullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Egyptian mobile number is required.")]
    [MaxLength(32)]
    public string CustomerPhone { get; set; } = string.Empty;

    [MaxLength(32)]
    public string? CustomerSecondaryPhone { get; set; }

    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [MaxLength(200)]
    public string? CustomerEmail { get; set; }

    [Required(ErrorMessage = "Please choose your Governorate.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please choose your Governorate.")]
    public int GovernorateId { get; set; }

    [Required(ErrorMessage = "City or District is required.")]
    [MaxLength(150)]
    public string CityOrArea { get; set; } = string.Empty;

    [Required(ErrorMessage = "Street address is required.")]
    [MaxLength(400)]
    public string StreetAddress { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? BuildingFloorApartment { get; set; }

    [MaxLength(500)]
    public string? DeliveryNotes { get; set; }

    [Required]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.CashOnDelivery;

    [MaxLength(200)]
    public string? TransferReferenceNote { get; set; }

    public IFormFile? TransferProofFile { get; set; }
}

public sealed class OrderConfirmationViewModel
{
    public Order Order { get; set; } = null!;
    public StoreSetting Settings { get; set; } = new();
}

public sealed class ContactViewModel
{
    [Required]
    [MaxLength(150)]
    public string FullName { get; set; } = string.Empty;

    [Required, EmailAddress]
    [MaxLength(200)]
    public string Email { get; set; } = string.Empty;

    [MaxLength(32)]
    public string? Phone { get; set; }

    [Required]
    [MaxLength(200)]
    public string Subject { get; set; } = string.Empty;

    [Required]
    [MaxLength(3000)]
    public string Message { get; set; } = string.Empty;

    public bool Submitted { get; set; }

    [ValidateNever]
    public StoreSetting Settings { get; set; } = new();
}
