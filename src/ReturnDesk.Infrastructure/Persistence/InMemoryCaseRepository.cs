using ReturnDesk.Application.Dtos;
using ReturnDesk.Application.Interfaces;
using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Infrastructure.Persistence;

// Shared data store for both repositories
public class InMemoryDataStore
{
    public List<ReturnCase> Cases { get; } = new();
    public List<Order> Orders { get; } = new();
    public Dictionary<Guid, string> ItemOwners { get; } = new();

    public InMemoryDataStore()
    {
        SeedData();
    }

    private void SeedData()
    {
        var order = new Order("Ahmet Yılmaz", DateTime.Now.AddDays(-10));
        // Id'ler Web tarafındaki "Yeni Talep" formundaki listeyle aynı olmalı
        order.AddItem(Guid.Parse("11111111-1111-1111-1111-111111111111"), "Wireless Kulaklık", 499.90m);
        order.AddItem(Guid.Parse("22222222-2222-2222-2222-222222222222"), "Bluetooth Hoparlör", 299.90m);
        Orders.Add(order);
        ItemOwners[Guid.Parse("11111111-1111-1111-1111-111111111111")] = "test-customer";

        var order2 = new Order("Ayşe Demir", DateTime.Now.AddDays(-30));
        order2.AddItem(Guid.Parse("33333333-3333-3333-3333-333333333333"), "Akıllı Saat", 1299.90m);
        Orders.Add(order2);

        var order3 = new Order("Mehmet Kaya", DateTime.Now.AddDays(-5));
        order3.AddItem(Guid.Parse("44444444-4444-4444-4444-444444444444"), "USB-C Hub", 199.90m);
        order3.AddItem(Guid.Parse("55555555-5555-5555-5555-555555555555"), "USB-C Hub", 199.90m);
        Orders.Add(order3);
    }
}

public class InMemoryCaseRepository : ICaseRepository
{
    private readonly InMemoryDataStore _store;

    public InMemoryCaseRepository(InMemoryDataStore store) => _store = store;

    public Task<ReturnCase?> GetByIdAsync(Guid id)
        => Task.FromResult(_store.Cases.FirstOrDefault(c => c.Id == id));

    public Task<List<CaseSummary>> GetAllSummariesAsync()
    {
        var summaries = _store.Cases.Select(c =>
        {
            var item = _store.Orders.SelectMany(o => o.Items).FirstOrDefault(i => i.Id == c.OrderItemId);
            return new CaseSummary(
                c.Id, c.OrderItemId,
                item?.ProductName ?? "Bilinmiyor",
                item?.PricePaid ?? 0,
                c.Type, c.Status, c.Resolution,
                c.PolicyName, c.CreatedAt, c.PhotoPaths.Count);
        }).OrderByDescending(c => c.CreatedAt).ToList();

        return Task.FromResult(summaries);
    }

    public Task<List<CaseSummary>> GetOpenCasesAsync()
    {
        var openCases = _store.Cases.Where(c => c.IsOpen).Select(c =>
        {
            var item = _store.Orders.SelectMany(o => o.Items).FirstOrDefault(i => i.Id == c.OrderItemId);
            return new CaseSummary(
                c.Id, c.OrderItemId,
                item?.ProductName ?? "Bilinmiyor",
                item?.PricePaid ?? 0,
                c.Type, c.Status, c.Resolution,
                c.PolicyName, c.CreatedAt, c.PhotoPaths.Count);
        }).OrderByDescending(c => c.CreatedAt).ToList();

        return Task.FromResult(openCases);
    }

    public Task AddAsync(ReturnCase returnCase)
    {
        _store.Cases.Add(returnCase);
        return Task.CompletedTask;
    }

    public Task UpdateAsync(ReturnCase returnCase)
    {
        var index = _store.Cases.FindIndex(c => c.Id == returnCase.Id);
        if (index >= 0) _store.Cases[index] = returnCase;
        return Task.CompletedTask;
    }

    public Task<DashboardStats> GetDashboardStatsAsync()
    {
        var openCount = _store.Cases.Count(c => c.IsOpen);
        var resolvedToday = _store.Cases.Count(c =>
            c.Status == CaseStatus.Resolved &&
            c.Decisions.Any(d => d.DecidedAt.Date == DateTime.Today));

        var avgDays = _store.Cases
            .Where(c => c.Status == CaseStatus.Resolved)
            .Select(c => (c.Decisions.Last().DecidedAt - c.CreatedAt).TotalDays)
            .DefaultIfEmpty(0)
            .Average();

        var topReasons = _store.Cases
            .SelectMany(c => c.Decisions)
            .GroupBy(d => d.Reason)
            .Select(g => new TopReason(g.Key, g.Count()))
            .OrderByDescending(r => r.Count)
            .Take(5)
            .ToList();

        return Task.FromResult(new DashboardStats(openCount, resolvedToday, avgDays, topReasons));
    }
}

public class InMemoryOrderRepository : IOrderRepository
{
    private readonly InMemoryDataStore _store;

    public InMemoryOrderRepository(InMemoryDataStore store) => _store = store;

    public Task<Order?> GetByIdAsync(Guid id)
        => Task.FromResult(_store.Orders.FirstOrDefault(o => o.Id == id));

    public Task<Order?> GetByItemIdAsync(Guid itemId)
        => Task.FromResult(_store.Orders.FirstOrDefault(o => o.Items.Any(i => i.Id == itemId)));

    public Task<Order?> GetByItemIdForCustomerAsync(Guid itemId, string customerUserId)
        => Task.FromResult(_store.ItemOwners.TryGetValue(itemId, out var owner) && owner == customerUserId ? _store.Orders.FirstOrDefault(o => o.Items.Any(i => i.Id == itemId)) : null);

    public Task<List<Order>> GetByCustomerUserIdAsync(string customerUserId)
        => Task.FromResult(_store.Orders.Where(o => o.Items.Any(i => _store.ItemOwners.TryGetValue(i.Id, out var owner) && owner == customerUserId)).ToList());

    public Task AddAsync(Order order)
    {
        _store.Orders.Add(order);
        return Task.CompletedTask;
    }
}
