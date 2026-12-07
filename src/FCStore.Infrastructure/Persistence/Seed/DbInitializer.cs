using FCStore.Application.Options;
using FCStore.Domain.Entities;
using FCStore.Domain.Enums;
using FCStore.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace FCStore.Infrastructure.Persistence.Seed;

public static class DbInitializer
{
    public const string AdminRole = "Admin";
    public const string CustomerRole = "Customer";

    public static async Task SeedAsync(IServiceProvider serviceProvider, CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var dbContext = services.GetRequiredService<AppDbContext>();
        await dbContext.Database.MigrateAsync(cancellationToken);

        await SeedRolesAndAdminAsync(services);
        await SeedStoreSettingsAsync(dbContext, cancellationToken);
        await SeedGovernoratesAsync(dbContext, cancellationToken);
        await SeedDemoCatalogAsync(dbContext, cancellationToken);
    }

    private static async Task SeedRolesAndAdminAsync(IServiceProvider services)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var adminOptions = services.GetRequiredService<IOptions<AdminSeedOptions>>().Value;

        foreach (var roleName in new[] { AdminRole, CustomerRole })
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        var adminUser = await userManager.FindByEmailAsync(adminOptions.Email);
        if (adminUser is null)
        {
            adminUser = new ApplicationUser
            {
                UserName = adminOptions.Email,
                Email = adminOptions.Email,
                EmailConfirmed = true,
                FullName = adminOptions.FullName
            };

            var createResult = await userManager.CreateAsync(adminUser, adminOptions.Password);
            if (createResult.Succeeded)
            {
                await userManager.AddToRoleAsync(adminUser, AdminRole);
            }
        }
        else if (!await userManager.IsInRoleAsync(adminUser, AdminRole))
        {
            await userManager.AddToRoleAsync(adminUser, AdminRole);
        }
    }

    private static async Task SeedStoreSettingsAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.StoreSettings.AnyAsync(cancellationToken))
        {
            return;
        }

        dbContext.StoreSettings.Add(new StoreSetting
        {
            StoreName = "FCMartialArt",
            BrandTagline = "CAIRO STREETWEAR CULTURE",
            CurrencyCode = "EGP",
            FreeShippingThreshold = 2500m,
            AnnouncementBarTemplate = "FREE SHIPPING ON ORDERS OVER {threshold} EGP",
            IsAnnouncementBarEnabled = true,
            HeroHeadline = "BUILT IN THE DARK",
            HeroSubheadline = "HEAVYWEIGHT EGYPTIAN COTTON. LIMITED SEASONAL DROPS.",
            HeroCtaText = "SHOP DROP 01",
            HeroCtaUrl = "/Shop",
            HeroBackgroundImageUrl = "/images/hero-poster.svg",
            HeroBackgroundVideoUrl = "/videos/hero-bg.mp4",
            InstaPayHandle = "fcstore@instapay",
            InstaPayAccountName = "FC Apparel Egypt",
            VodafoneCashNumber = "01000000000",
            VodafoneCashAccountName = "FC Apparel Egypt",
            ManualPaymentInstructions = "Transfer the exact order total and upload a clear screenshot of the confirmation receipt. Your order is confirmed once verified by our team.",
            WhatsAppSupportNumber = "+201000000000",
            SupportEmail = "support@fcstore.eg",
            InstagramUrl = "https://instagram.com/fcstore.eg",
            TikTokUrl = "https://tiktok.com/@fcstore.eg",
            EnableAbandonedCartRecovery = true,
            AbandonedCartDelayMinutes = 120,
            AbandonedCartDiscountPercent = 10m,
            AbandonedCartCouponExpiryHours = 24
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedGovernoratesAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.Governorates.AnyAsync(cancellationToken))
        {
            return;
        }

        var governorates = new List<Governorate>
        {
            new() { NameEn = "Cairo", NameAr = "القاهرة", BostaCityCode = "EG-01", ShippingFee = 65m, EstimatedDeliveryTime = "1-2 Business Days", DisplayOrder = 1 },
            new() { NameEn = "Giza", NameAr = "الجيزة", BostaCityCode = "EG-02", ShippingFee = 65m, EstimatedDeliveryTime = "1-2 Business Days", DisplayOrder = 2 },
            new() { NameEn = "Alexandria", NameAr = "الإسكندرية", BostaCityCode = "EG-03", ShippingFee = 75m, EstimatedDeliveryTime = "2-3 Business Days", DisplayOrder = 3 },
            new() { NameEn = "Qalyubia", NameAr = "القليوبية", BostaCityCode = "EG-04", ShippingFee = 75m, EstimatedDeliveryTime = "2-3 Business Days", DisplayOrder = 4 },
            new() { NameEn = "Sharqia", NameAr = "الشرقية", BostaCityCode = "EG-05", ShippingFee = 85m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 5 },
            new() { NameEn = "Dakahlia", NameAr = "الدقهلية", BostaCityCode = "EG-06", ShippingFee = 85m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 6 },
            new() { NameEn = "Gharbia", NameAr = "الغربية", BostaCityCode = "EG-07", ShippingFee = 85m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 7 },
            new() { NameEn = "Monufia", NameAr = "المنوفية", BostaCityCode = "EG-08", ShippingFee = 85m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 8 },
            new() { NameEn = "Beheira", NameAr = "البحيرة", BostaCityCode = "EG-09", ShippingFee = 85m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 9 },
            new() { NameEn = "Kafr El Sheikh", NameAr = "كفر الشيخ", BostaCityCode = "EG-10", ShippingFee = 90m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 10 },
            new() { NameEn = "Damietta", NameAr = "دمياط", BostaCityCode = "EG-11", ShippingFee = 90m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 11 },
            new() { NameEn = "Port Said", NameAr = "بورسعيد", BostaCityCode = "EG-12", ShippingFee = 90m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 12 },
            new() { NameEn = "Ismailia", NameAr = "الإسماعيلية", BostaCityCode = "EG-13", ShippingFee = 85m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 13 },
            new() { NameEn = "Suez", NameAr = "السويس", BostaCityCode = "EG-14", ShippingFee = 85m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 14 },
            new() { NameEn = "Fayoum", NameAr = "الفيوم", BostaCityCode = "EG-15", ShippingFee = 90m, EstimatedDeliveryTime = "2-4 Business Days", DisplayOrder = 15 },
            new() { NameEn = "Beni Suef", NameAr = "بني سويف", BostaCityCode = "EG-16", ShippingFee = 95m, EstimatedDeliveryTime = "3-5 Business Days", DisplayOrder = 16 },
            new() { NameEn = "Minya", NameAr = "المنيا", BostaCityCode = "EG-17", ShippingFee = 95m, EstimatedDeliveryTime = "3-5 Business Days", DisplayOrder = 17 },
            new() { NameEn = "Assiut", NameAr = "أسيوط", BostaCityCode = "EG-18", ShippingFee = 100m, EstimatedDeliveryTime = "3-5 Business Days", DisplayOrder = 18 },
            new() { NameEn = "Sohag", NameAr = "سوهاج", BostaCityCode = "EG-19", ShippingFee = 100m, EstimatedDeliveryTime = "3-5 Business Days", DisplayOrder = 19 },
            new() { NameEn = "Qena", NameAr = "قنا", BostaCityCode = "EG-20", ShippingFee = 105m, EstimatedDeliveryTime = "3-5 Business Days", DisplayOrder = 20 },
            new() { NameEn = "Luxor", NameAr = "الأقصر", BostaCityCode = "EG-21", ShippingFee = 110m, EstimatedDeliveryTime = "3-5 Business Days", DisplayOrder = 21 },
            new() { NameEn = "Aswan", NameAr = "أسوان", BostaCityCode = "EG-22", ShippingFee = 115m, EstimatedDeliveryTime = "4-6 Business Days", DisplayOrder = 22 },
            new() { NameEn = "Red Sea", NameAr = "البحر الأحمر", BostaCityCode = "EG-23", ShippingFee = 115m, EstimatedDeliveryTime = "3-5 Business Days", DisplayOrder = 23 },
            new() { NameEn = "Matrouh", NameAr = "مطروح", BostaCityCode = "EG-24", ShippingFee = 115m, EstimatedDeliveryTime = "4-6 Business Days", DisplayOrder = 24 },
            new() { NameEn = "New Valley", NameAr = "الوادي الجديد", BostaCityCode = "EG-25", ShippingFee = 120m, EstimatedDeliveryTime = "4-6 Business Days", DisplayOrder = 25 },
            new() { NameEn = "South Sinai", NameAr = "جنوب سيناء", BostaCityCode = "EG-26", ShippingFee = 120m, EstimatedDeliveryTime = "4-6 Business Days", DisplayOrder = 26 },
            new() { NameEn = "North Sinai", NameAr = "شمال سيناء", BostaCityCode = "EG-27", ShippingFee = 120m, EstimatedDeliveryTime = "4-6 Business Days", DisplayOrder = 27 }
        };

        await dbContext.Governorates.AddRangeAsync(governorates, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private static async Task SeedDemoCatalogAsync(AppDbContext dbContext, CancellationToken cancellationToken)
    {
        if (await dbContext.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var hoodies = new Category { Name = "Hoodies", Slug = "hoodies", Description = "480GSM heavyweight Egyptian fleece silhouettes.", ImageUrl = "/images/products/hoodie-obsidian-front.svg", DisplayOrder = 1 };
        var tees = new Category { Name = "Oversized Tees", Slug = "oversized-tees", Description = "300GSM boxy drop-shoulder combed cotton tees.", ImageUrl = "/images/products/tee-void-front.svg", DisplayOrder = 2 };
        var cargos = new Category { Name = "Cargos", Slug = "cargos", Description = "Tactical ripstop & washed twill wide-leg cargos.", ImageUrl = "/images/products/cargo-shadow-front.svg", DisplayOrder = 3 };
        var outerwear = new Category { Name = "Outerwear", Slug = "outerwear", Description = "Structured utility jackets built for Cairo nights.", ImageUrl = "/images/products/jacket-monolith-front.svg", DisplayOrder = 4 };
        var accessories = new Category { Name = "Accessories", Slug = "accessories", Description = "Monochrome headwear & everyday essentials.", ImageUrl = "/images/products/cap-gothic-front.svg", DisplayOrder = 5 };

        await dbContext.Categories.AddRangeAsync([hoodies, tees, cargos, outerwear, accessories], cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        const string defaultSizeGuide =
            "<table class=\"w-full text-xs text-left border-collapse\"><thead><tr class=\"border-b border-fc-border text-fc-muted\"><th class=\"py-2\">SIZE</th><th class=\"py-2\">CHEST (CM)</th><th class=\"py-2\">LENGTH (CM)</th></tr></thead><tbody><tr class=\"border-b border-fc-border/50\"><td class=\"py-2\">S</td><td>58</td><td>68</td></tr><tr class=\"border-b border-fc-border/50\"><td class=\"py-2\">M</td><td>61</td><td>71</td></tr><tr class=\"border-b border-fc-border/50\"><td class=\"py-2\">L</td><td>64</td><td>74</td></tr><tr><td class=\"py-2\">XL</td><td>67</td><td>77</td></tr></tbody></table>";

        var p1 = new Product
        {
            CategoryId = hoodies.Id,
            Name = "OBSIDIAN 480GSM BOXY HOODIE",
            Slug = "obsidian-480gsm-boxy-hoodie",
            ShortDescription = "Double-lined hood, dropped shoulders, puff-printed gothic back emblem.",
            Description = "Cut in a boxy cropped-hem silhouette from custom-milled 480GSM brushed Egyptian cotton fleece. Enzyme-washed for a deep obsidian finish with zero shrinkage.",
            FabricAndCare = "100% Egyptian Cotton Fleece (480 GSM). Cold wash inside out. Do not tumble dry.",
            SizeGuideHtml = defaultSizeGuide,
            BasePrice = 1850m,
            CompareAtPrice = 2200m,
            Badge = ProductBadge.NewDrop,
            IsFeatured = true,
            DisplayOrder = 1,
            Media =
            [
                new ProductMedia { Url = "/images/products/hoodie-obsidian-front.svg", AltText = "Obsidian Hoodie Front", IsPrimary = true, DisplayOrder = 1 },
                new ProductMedia { Url = "/images/products/hoodie-obsidian-back.svg", AltText = "Obsidian Hoodie Back", IsHoverImage = true, DisplayOrder = 2 }
            ],
            Variants =
            [
                new ProductVariant { Sku = "FC-HD-OBS-S", Size = "S", Color = "Obsidian Black", ColorHex = "#09090B", StockQuantity = 12 },
                new ProductVariant { Sku = "FC-HD-OBS-M", Size = "M", Color = "Obsidian Black", ColorHex = "#09090B", StockQuantity = 18 },
                new ProductVariant { Sku = "FC-HD-OBS-L", Size = "L", Color = "Obsidian Black", ColorHex = "#09090B", StockQuantity = 15 },
                new ProductVariant { Sku = "FC-HD-OBS-XL", Size = "XL", Color = "Obsidian Black", ColorHex = "#09090B", StockQuantity = 8 }
            ]
        };

        var p2 = new Product
        {
            CategoryId = tees.Id,
            Name = "VOID 300GSM OVERSIZED TEE",
            Slug = "void-300gsm-oversized-tee",
            ShortDescription = "Heavyweight jersey, high ribbed collar, distressed screen print.",
            Description = "Engineered from 300GSM compact-spun Egyptian cotton with a thick 2.8cm collar rib and architectural boxy drape.",
            FabricAndCare = "100% Combed Egyptian Cotton (300 GSM). Machine wash cold. Hang dry.",
            SizeGuideHtml = defaultSizeGuide,
            BasePrice = 950m,
            CompareAtPrice = 1150m,
            Badge = ProductBadge.BestSeller,
            IsFeatured = true,
            DisplayOrder = 2,
            Media =
            [
                new ProductMedia { Url = "/images/products/tee-void-front.svg", AltText = "Void Tee Front", IsPrimary = true, DisplayOrder = 1 },
                new ProductMedia { Url = "/images/products/tee-void-back.svg", AltText = "Void Tee Back", IsHoverImage = true, DisplayOrder = 2 }
            ],
            Variants =
            [
                new ProductVariant { Sku = "FC-TE-VOD-S", Size = "S", Color = "Pitch Black", ColorHex = "#050505", StockQuantity = 20 },
                new ProductVariant { Sku = "FC-TE-VOD-M", Size = "M", Color = "Pitch Black", ColorHex = "#050505", StockQuantity = 25 },
                new ProductVariant { Sku = "FC-TE-VOD-L", Size = "L", Color = "Pitch Black", ColorHex = "#050505", StockQuantity = 22 },
                new ProductVariant { Sku = "FC-TE-VOD-XL", Size = "XL", Color = "Pitch Black", ColorHex = "#050505", StockQuantity = 10 }
            ]
        };

        var p3 = new Product
        {
            CategoryId = cargos.Id,
            Name = "SHADOW PARACHUTE CARGO PANT",
            Slug = "shadow-parachute-cargo-pant",
            ShortDescription = "6-pocket articulated ripstop silhouette with ankle drawcords.",
            Description = "Wide-leg technical cargo pants built from tear-resistant cotton-nylon ripstop with concealed gusseted pockets and matte metal toggles.",
            FabricAndCare = "70% Cotton / 30% Nylon Ripstop. Cold gentle wash.",
            SizeGuideHtml = defaultSizeGuide,
            BasePrice = 2100m,
            CompareAtPrice = 2450m,
            Badge = ProductBadge.Limited,
            IsFeatured = true,
            DisplayOrder = 3,
            Media =
            [
                new ProductMedia { Url = "/images/products/cargo-shadow-front.svg", AltText = "Shadow Cargo Front", IsPrimary = true, DisplayOrder = 1 },
                new ProductMedia { Url = "/images/products/cargo-shadow-back.svg", AltText = "Shadow Cargo Detail", IsHoverImage = true, DisplayOrder = 2 }
            ],
            Variants =
            [
                new ProductVariant { Sku = "FC-CG-SHD-S", Size = "S", Color = "Matte Black", ColorHex = "#111111", StockQuantity = 9 },
                new ProductVariant { Sku = "FC-CG-SHD-M", Size = "M", Color = "Matte Black", ColorHex = "#111111", StockQuantity = 14 },
                new ProductVariant { Sku = "FC-CG-SHD-L", Size = "L", Color = "Matte Black", ColorHex = "#111111", StockQuantity = 11 },
                new ProductVariant { Sku = "FC-CG-SHD-XL", Size = "XL", Color = "Matte Black", ColorHex = "#111111", StockQuantity = 4 }
            ]
        };

        var p4 = new Product
        {
            CategoryId = outerwear.Id,
            Name = "MONOLITH UTILITY WORK JACKET",
            Slug = "monolith-utility-work-jacket",
            ShortDescription = "Heavy canvas shell, two-way gunmetal zip, quilted lining.",
            Description = "Structured boxy workwear jacket in 420GSM washed duck canvas with dual storm chest pockets and tonal FC back embroidery.",
            FabricAndCare = "100% Cotton Duck Canvas. Spot clean or cold wash.",
            SizeGuideHtml = defaultSizeGuide,
            BasePrice = 2850m,
            CompareAtPrice = 3200m,
            Badge = ProductBadge.Limited,
            IsFeatured = true,
            DisplayOrder = 4,
            Media =
            [
                new ProductMedia { Url = "/images/products/jacket-monolith-front.svg", AltText = "Monolith Jacket Front", IsPrimary = true, DisplayOrder = 1 },
                new ProductMedia { Url = "/images/products/jacket-monolith-back.svg", AltText = "Monolith Jacket Back", IsHoverImage = true, DisplayOrder = 2 }
            ],
            Variants =
            [
                new ProductVariant { Sku = "FC-JK-MON-S", Size = "S", Color = "Jet Black", ColorHex = "#09090B", StockQuantity = 5 },
                new ProductVariant { Sku = "FC-JK-MON-M", Size = "M", Color = "Jet Black", ColorHex = "#09090B", StockQuantity = 8 },
                new ProductVariant { Sku = "FC-JK-MON-L", Size = "L", Color = "Jet Black", ColorHex = "#09090B", StockQuantity = 7 },
                new ProductVariant { Sku = "FC-JK-MON-XL", Size = "XL", Color = "Jet Black", ColorHex = "#09090B", StockQuantity = 3 }
            ]
        };

        var p5 = new Product
        {
            CategoryId = hoodies.Id,
            Name = "WASHED ASH FULL-ZIP HOODIE",
            Slug = "washed-ash-full-zip-hoodie",
            ShortDescription = "Acid-washed charcoal fleece with heavyweight two-way zipper.",
            Description = "Sun-faded vintage charcoal wash over our signature 460GSM French terry hoodie block. Finished with oversized metal pullers.",
            FabricAndCare = "100% Egyptian Cotton (460 GSM). Cold wash separately.",
            SizeGuideHtml = defaultSizeGuide,
            BasePrice = 1950m,
            Badge = ProductBadge.Restocked,
            IsFeatured = true,
            DisplayOrder = 5,
            Media =
            [
                new ProductMedia { Url = "/images/products/hoodie-ash-front.svg", AltText = "Washed Ash Hoodie Front", IsPrimary = true, DisplayOrder = 1 },
                new ProductMedia { Url = "/images/products/hoodie-ash-back.svg", AltText = "Washed Ash Hoodie Back", IsHoverImage = true, DisplayOrder = 2 }
            ],
            Variants =
            [
                new ProductVariant { Sku = "FC-HD-ASH-S", Size = "S", Color = "Washed Ash", ColorHex = "#27272A", StockQuantity = 10 },
                new ProductVariant { Sku = "FC-HD-ASH-M", Size = "M", Color = "Washed Ash", ColorHex = "#27272A", StockQuantity = 14 },
                new ProductVariant { Sku = "FC-HD-ASH-L", Size = "L", Color = "Washed Ash", ColorHex = "#27272A", StockQuantity = 12 },
                new ProductVariant { Sku = "FC-HD-ASH-XL", Size = "XL", Color = "Washed Ash", ColorHex = "#27272A", StockQuantity = 6 }
            ]
        };

        var p6 = new Product
        {
            CategoryId = accessories.Id,
            Name = "GOTHIC MONOGRAM TWILL CAP",
            Slug = "gothic-monogram-twill-cap",
            ShortDescription = "6-panel brushed cotton twill with high-density 3D FC embroidery.",
            Description = "Unstructured low-profile dad cap in washed black cotton twill with matte metal clasp closure.",
            FabricAndCare = "100% Brushed Cotton Twill. Spot clean only.",
            BasePrice = 550m,
            CompareAtPrice = 650m,
            Badge = ProductBadge.BestSeller,
            IsFeatured = true,
            DisplayOrder = 6,
            Media =
            [
                new ProductMedia { Url = "/images/products/cap-gothic-front.svg", AltText = "Gothic Cap Front", IsPrimary = true, DisplayOrder = 1 },
                new ProductMedia { Url = "/images/products/cap-gothic-back.svg", AltText = "Gothic Cap Back", IsHoverImage = true, DisplayOrder = 2 }
            ],
            Variants =
            [
                new ProductVariant { Sku = "FC-AC-CAP-OS-BLK", Size = "One Size", Color = "Obsidian Black", ColorHex = "#09090B", StockQuantity = 30 },
                new ProductVariant { Sku = "FC-AC-CAP-OS-CHR", Size = "One Size", Color = "Washed Charcoal", ColorHex = "#27272A", StockQuantity = 18 }
            ]
        };

        var p7 = new Product
        {
            CategoryId = tees.Id,
            Name = "CAIRO NIGHTS ARCHIVE TEE",
            Slug = "cairo-nights-archive-tee",
            ShortDescription = "Relaxed drop-shoulder silhouette with reflective back crest.",
            Description = "300GSM washed charcoal jersey celebrating Cairo after midnight. Features front typography and reflective FC crest on the back.",
            FabricAndCare = "100% Egyptian Cotton (300 GSM). Cold wash inside out.",
            SizeGuideHtml = defaultSizeGuide,
            BasePrice = 990m,
            Badge = ProductBadge.NewDrop,
            IsFeatured = false,
            DisplayOrder = 7,
            Media =
            [
                new ProductMedia { Url = "/images/products/tee-cairo-front.svg", AltText = "Cairo Nights Tee Front", IsPrimary = true, DisplayOrder = 1 },
                new ProductMedia { Url = "/images/products/tee-cairo-back.svg", AltText = "Cairo Nights Tee Back", IsHoverImage = true, DisplayOrder = 2 }
            ],
            Variants =
            [
                new ProductVariant { Sku = "FC-TE-CRN-S", Size = "S", Color = "Charcoal", ColorHex = "#18181B", StockQuantity = 15 },
                new ProductVariant { Sku = "FC-TE-CRN-M", Size = "M", Color = "Charcoal", ColorHex = "#18181B", StockQuantity = 20 },
                new ProductVariant { Sku = "FC-TE-CRN-L", Size = "L", Color = "Charcoal", ColorHex = "#18181B", StockQuantity = 16 },
                new ProductVariant { Sku = "FC-TE-CRN-XL", Size = "XL", Color = "Charcoal", ColorHex = "#18181B", StockQuantity = 8 }
            ]
        };

        await dbContext.Products.AddRangeAsync([p1, p2, p3, p4, p5, p6, p7], cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        var bundle1 = new ProductBundle
        {
            Name = "THE DARK UNIFORM PACK",
            Slug = "the-dark-uniform-pack",
            Description = "Complete head-to-toe Drop 01 rotation: Obsidian 480GSM Hoodie + Void 300GSM Tee + Shadow Parachute Cargo.",
            ImageUrl = "/images/products/bundle-uniform.svg",
            BundlePrice = 4200m,
            CompareAtPrice = 4900m,
            DisplayOrder = 1,
            Items =
            [
                new BundleItem { ProductId = p1.Id, Quantity = 1 },
                new BundleItem { ProductId = p2.Id, Quantity = 1 },
                new BundleItem { ProductId = p3.Id, Quantity = 1 }
            ]
        };

        var bundle2 = new ProductBundle
        {
            Name = "CAIRO NIGHTS DUO",
            Slug = "cairo-nights-duo",
            Description = "Pair the Cairo Nights Archive Tee with the Gothic Monogram Twill Cap.",
            ImageUrl = "/images/products/bundle-duo.svg",
            BundlePrice = 1240m,
            CompareAtPrice = 1540m,
            DisplayOrder = 2,
            Items =
            [
                new BundleItem { ProductId = p7.Id, Quantity = 1 },
                new BundleItem { ProductId = p6.Id, Quantity = 1 }
            ]
        };

        await dbContext.ProductBundles.AddRangeAsync([bundle1, bundle2], cancellationToken);

        await dbContext.Coupons.AddAsync(new Coupon
        {
            Code = "FC10",
            Description = "10% off orders over 1,000 EGP",
            DiscountType = DiscountType.Percentage,
            DiscountValue = 10m,
            MinimumOrderAmount = 1000m,
            IsActive = true
        }, cancellationToken);

        await dbContext.CustomerReviews.AddRangeAsync(
        [
            new CustomerReview
            {
                ProductId = p1.Id,
                CustomerName = "Youssef El-Masry",
                CustomerCity = "Cairo",
                Rating = 5,
                Title = "Insane 480GSM weight",
                Comment = "Best boxy cut in Egypt right now. The fleece is super thick, zero lint, and Bosta delivered to Maadi the next afternoon.",
                IsVerifiedPurchase = true,
                IsApproved = true,
                IsFeaturedOnHome = true
            },
            new CustomerReview
            {
                ProductId = p3.Id,
                CustomerName = "Karim Hassan",
                CustomerCity = "Alexandria",
                Rating = 5,
                Title = "Cargos drape effortlessly",
                Comment = "The ripstop fabric feels tactical without being stiff. Paid via InstaPay and got WhatsApp confirmation in minutes.",
                IsVerifiedPurchase = true,
                IsApproved = true,
                IsFeaturedOnHome = true
            },
            new CustomerReview
            {
                ProductId = p2.Id,
                CustomerName = "Nourhan Tarek",
                CustomerCity = "New Cairo",
                Rating = 5,
                Title = "Collar never loses shape",
                Comment = "Sized up for an oversized fit. After multiple washes the print and collar still look brand new.",
                IsVerifiedPurchase = true,
                IsApproved = true,
                IsFeaturedOnHome = true
            },
            new CustomerReview
            {
                ProductId = p4.Id,
                CustomerName = "Omar Adel",
                CustomerCity = "Giza",
                Rating = 5,
                Title = "Monolith jacket is a statement",
                Comment = "Heavy canvas, clean tonal embroidery, and fast shipping to Sheikh Zayed. Worth every pound.",
                IsVerifiedPurchase = true,
                IsApproved = true,
                IsFeaturedOnHome = true
            }
        ], cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
