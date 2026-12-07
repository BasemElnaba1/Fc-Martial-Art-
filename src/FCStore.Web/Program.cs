using FCStore.Application.Interfaces.Services;
using FCStore.Infrastructure;
using FCStore.Infrastructure.Persistence.Seed;
using FCStore.Web.Infrastructure;
using Hangfire;
using Hangfire.SqlServer;
using Hangfire.Storage.SQLite;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment.ContentRootPath);

var databaseProvider = builder.Configuration["DatabaseProvider"] ?? "SqlServer";
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' was not found.");

builder.Services.AddHangfire(config =>
{
    config
        .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
        .UseSimpleAssemblyNameTypeSerializer()
        .UseRecommendedSerializerSettings();

    if (string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        var hangfireConnection = builder.Configuration.GetConnectionString("HangfireConnection") ?? "../../.localdata/fcstore-hangfire.db";
        var fullHangfirePath = Path.IsPathRooted(hangfireConnection)
            ? hangfireConnection
            : Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, hangfireConnection));
        Directory.CreateDirectory(Path.GetDirectoryName(fullHangfirePath)!);
        config.UseSQLiteStorage(fullHangfirePath);
    }
    else
    {
        config.UseSqlServerStorage(connectionString, new SqlServerStorageOptions
        {
            CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
            SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
            QueuePollInterval = TimeSpan.Zero,
            UseRecommendedIsolationLevel = true,
            DisableGlobalLocks = true
        });
    }
});

builder.Services.AddHangfireServer();

builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromDays(7);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".FCStore.Session";
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

app.UseHangfireDashboard("/Admin/Hangfire", new DashboardOptions
{
    Authorization = [new AdminHangfireAuthorizationFilter()]
});

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

if (app.Configuration.GetValue("AutoMigrateAndSeed", true))
{
    await InitializeDatabaseAndJobsAsync(app);
}

app.Run();

static async Task InitializeDatabaseAndJobsAsync(WebApplication app)
{
    try
    {
        await DbInitializer.SeedAsync(app.Services);

        using var scope = app.Services.CreateScope();
        var recurringJobs = scope.ServiceProvider.GetRequiredService<IRecurringJobManager>();
        recurringJobs.AddOrUpdate<IAbandonedCartJob>(
            "abandoned-cart-recovery",
            job => job.ProcessAbandonedCartsAsync(CancellationToken.None),
            "*/15 * * * *");

        recurringJobs.AddOrUpdate<IOrderAutomationService>(
            "sync-bosta-tracking",
            svc => svc.SyncActiveShipmentsAsync(CancellationToken.None),
            "*/30 * * * *");

        recurringJobs.AddOrUpdate<IOrderAutomationService>(
            "store-housekeeping",
            svc => svc.RunHousekeepingAsync(CancellationToken.None),
            "0 * * * *");

        // Run housekeeping once at startup so existing data is consistent immediately
        var automation = scope.ServiceProvider.GetRequiredService<IOrderAutomationService>();
        await automation.RunHousekeepingAsync(CancellationToken.None);
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Database migration/seeding or Hangfire recurring job registration skipped at startup.");
    }
}
