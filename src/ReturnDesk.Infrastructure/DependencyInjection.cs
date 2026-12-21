using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReturnDesk.Application;
using ReturnDesk.Application.Interfaces;
using ReturnDesk.Application.Services;
using ReturnDesk.Infrastructure.Persistence;
using ReturnDesk.Infrastructure.Simulation;
using ReturnDesk.Infrastructure.Storage;

namespace ReturnDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string? connectionString = null,
        string photoStoragePath = "App_Data/photos",
        PolicyOptions? policies = null)
    {
        // İade/garanti kuralları (appsettings.json -> "Policies")
        policies ??= new PolicyOptions();
        policies.Validate();
        services.AddSingleton(policies);

        var dbPath = connectionString ?? "Data Source=returndesk.db";

        services.AddDbContext<ReturnDeskDbContext>(options =>
            options.UseSqlite(dbPath));

        // Repositories (Scoped çünkü DbContext de Scoped)
        services.AddScoped<ICaseRepository, SqliteCaseRepository>();
        services.AddScoped<IOrderRepository, SqliteOrderRepository>();

        // Adapter pattern: FakeBankAdapter -> IPaymentService
        services.AddSingleton<FakeBankApi>();
        services.AddSingleton<IPaymentService>(sp =>
            new FakeBankAdapter(sp.GetRequiredService<FakeBankApi>()));

        // Adapter pattern: FakeCargoAdapter -> IShippingService
        services.AddSingleton<FakeCargoApi>();
        services.AddSingleton<IShippingService, FakeCargoAdapter>();

        // Evidence photo storage (private folder, served only through authorized endpoints)
        services.AddSingleton<IPhotoStorage>(new LocalPhotoStorage(photoStoragePath));

        // Application services
        services.AddScoped<CaseService>();
        services.AddScoped<RefundService>();

        return services;
    }
}
