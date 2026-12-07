using FCStore.Application.Interfaces.Persistence;
using FCStore.Application.Interfaces.Services;
using FCStore.Application.Options;
using FCStore.Infrastructure.Identity;
using FCStore.Infrastructure.Persistence;
using FCStore.Infrastructure.Persistence.Repositories;
using FCStore.Infrastructure.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FCStore.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        string? contentRootPath = null)
    {
        var databaseProvider = configuration["DatabaseProvider"] ?? "SqlServer";
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

        if (string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            var sqliteBuilder = new SqliteConnectionStringBuilder(connectionString);
            if (!string.IsNullOrWhiteSpace(sqliteBuilder.DataSource)
                && !string.Equals(sqliteBuilder.DataSource, ":memory:", StringComparison.OrdinalIgnoreCase))
            {
                var fullPath = Path.IsPathRooted(sqliteBuilder.DataSource)
                    ? sqliteBuilder.DataSource
                    : Path.GetFullPath(Path.Combine(contentRootPath ?? Directory.GetCurrentDirectory(), sqliteBuilder.DataSource));
                Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
                sqliteBuilder.DataSource = fullPath;
                connectionString = sqliteBuilder.ToString();
            }
        }

        services.Configure<BostaOptions>(configuration.GetSection(BostaOptions.SectionName));
        services.Configure<PaymobOptions>(configuration.GetSection(PaymobOptions.SectionName));
        services.Configure<KashierOptions>(configuration.GetSection(KashierOptions.SectionName));
        services.Configure<WhatsAppOptions>(configuration.GetSection(WhatsAppOptions.SectionName));
        services.Configure<AdminSeedOptions>(configuration.GetSection(AdminSeedOptions.SectionName));

        services.AddDbContext<AppDbContext>(options =>
        {
            if (string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(connectionString, sqlite =>
                    sqlite.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName));
            }
            else
            {
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                    sql.EnableRetryOnFailure(maxRetryCount: 5, maxRetryDelay: TimeSpan.FromSeconds(10), errorNumbersToAdd: null);
                });
            }
        });

        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddDefaultTokenProviders();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/Admin/Account/Login";
            options.AccessDeniedPath = "/Admin/Account/AccessDenied";
            options.ExpireTimeSpan = TimeSpan.FromDays(7);
            options.SlidingExpiration = true;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax;
            options.Cookie.SecurePolicy = Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest;
        });

        services.AddMemoryCache();
        services.AddScoped(typeof(IRepository<>), typeof(GenericRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IStoreSettingsService, StoreSettingsService>();
        services.AddScoped<ICartService, CartService>();
        services.AddScoped<ICheckoutService, CheckoutService>();
        services.AddScoped<IOrderAutomationService, OrderAutomationService>();

        services.AddHttpClient<IShippingProviderService, BostaShippingService>();
        services.AddHttpClient<PaymobPaymentService>();
        services.AddHttpClient<KashierPaymentService>();
        services.AddScoped<IPaymentGatewayService>(sp => sp.GetRequiredService<PaymobPaymentService>());
        services.AddScoped<IPaymentGatewayService>(sp => sp.GetRequiredService<KashierPaymentService>());
        services.AddScoped<IPaymentGatewayFactory, PaymentGatewayFactory>();

        services.AddHttpClient<IWhatsAppService, WhatsAppService>();
        services.AddScoped<IAbandonedCartJob, AbandonedCartJob>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();

        return services;
    }
}
