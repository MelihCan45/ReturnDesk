using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using ReturnDesk.Application.Interfaces;
using ReturnDesk.Application.Services;
using ReturnDesk.Infrastructure.Persistence;
using ReturnDesk.Infrastructure.Simulation;

namespace ReturnDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        string? connectionString = null)
    {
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

        // Application services
        services.AddScoped<CaseService>();
        services.AddScoped<RefundService>();

        return services;
    }
}
