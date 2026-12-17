using ReturnDesk.Application.Interfaces;
using ReturnDesk.Application.Services;
using ReturnDesk.Infrastructure.Persistence;
using ReturnDesk.Infrastructure.Simulation;
using Microsoft.Extensions.DependencyInjection;

namespace ReturnDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        // Shared data store (singleton - tüm repo'lar aynı veriyi paylaşır)
        services.AddSingleton<InMemoryDataStore>();

        // Repositories
        services.AddSingleton<ICaseRepository, InMemoryCaseRepository>();
        services.AddSingleton<IOrderRepository, InMemoryOrderRepository>();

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