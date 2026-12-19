using System.Reflection;
using Microsoft.EntityFrameworkCore;
using ReturnDesk.Application.Dtos;
using ReturnDesk.Application.Interfaces;
using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.States;

namespace ReturnDesk.Infrastructure.Persistence;

public sealed class SqliteCaseRepository : ICaseRepository
{
    private readonly ReturnDeskDbContext _db;

    public SqliteCaseRepository(ReturnDeskDbContext db) => _db = db;

    public async Task<ReturnCase?> GetByIdAsync(Guid id)
    {
        var record = await _db.ReturnCases
            .AsNoTracking()
            .Include(c => c.Decisions)
            .Include(c => c.Photos)
            .FirstOrDefaultAsync(c => c.Id == id);

        return record is null ? null : DomainMapper.ToDomain(record);
    }

    public async Task<List<CaseSummary>> GetAllSummariesAsync()
    {
        var cases = await _db.ReturnCases
            .AsNoTracking()
            .Include(c => c.Photos)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var items = await _db.OrderItems
            .AsNoTracking()
            .ToDictionaryAsync(i => i.Id);

        return cases.Select(c =>
        {
            items.TryGetValue(c.OrderItemId, out var item);
            return new CaseSummary(
                c.Id,
                c.OrderItemId,
                item?.ProductName ?? "Bilinmiyor",
                item?.PricePaid ?? 0,
                c.Type,
                c.Status,
                c.Resolution,
                c.PolicyName,
                c.CreatedAt,
                c.Photos.Count);
        }).ToList();
    }

    public async Task<List<CaseSummary>> GetOpenCasesAsync()
    {
        var openCases = await _db.ReturnCases
            .AsNoTracking()
            .Include(c => c.Photos)
            .Where(c => c.Status != CaseStatus.Resolved && c.Status != CaseStatus.Rejected)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var items = await _db.OrderItems
            .AsNoTracking()
            .ToDictionaryAsync(i => i.Id);

        return openCases.Select(c =>
        {
            items.TryGetValue(c.OrderItemId, out var item);
            return new CaseSummary(
                c.Id,
                c.OrderItemId,
                item?.ProductName ?? "Bilinmiyor",
                item?.PricePaid ?? 0,
                c.Type,
                c.Status,
                c.Resolution,
                c.PolicyName,
                c.CreatedAt,
                c.Photos.Count);
        }).ToList();
    }

    public async Task AddAsync(ReturnCase returnCase)
    {
        var record = DomainMapper.ToRecord(returnCase);
        _db.ReturnCases.Add(record);
        await _db.SaveChangesAsync();
    }

    public async Task UpdateAsync(ReturnCase returnCase)
    {
        var existing = await _db.ReturnCases
            .Include(c => c.Decisions)
            .Include(c => c.Photos)
            .FirstOrDefaultAsync(c => c.Id == returnCase.Id);

        if (existing is null)
            return;

        existing.Status = returnCase.Status;
        existing.Resolution = returnCase.Resolution;

        // Yeni eklenen kararları senkronize et
        var existingDecisionKeys = existing.Decisions
            .Select(d => (d.NewStatus, d.Employee, d.Reason, d.DecidedAt, d.Evidence))
            .ToHashSet();

        foreach (var decision in returnCase.Decisions)
        {
            var key = (decision.NewStatus, decision.Employee, decision.Reason, decision.DecidedAt, decision.Evidence);
            if (!existingDecisionKeys.Contains(key))
            {
                existing.Decisions.Add(new DecisionRecord
                {
                    Id = Guid.NewGuid(),
                    ReturnCaseId = existing.Id,
                    NewStatus = decision.NewStatus,
                    Employee = decision.Employee,
                    Reason = decision.Reason,
                    DecidedAt = decision.DecidedAt,
                    Evidence = decision.Evidence
                });
            }
        }

        // Yeni eklenen fotoğrafları senkronize et
        var existingPhotos = existing.Photos.Select(p => p.Path).ToHashSet();
        foreach (var photo in returnCase.PhotoPaths)
        {
            if (!existingPhotos.Contains(photo))
            {
                existing.Photos.Add(new CasePhotoRecord
                {
                    Id = Guid.NewGuid(),
                    ReturnCaseId = existing.Id,
                    Path = photo
                });
            }
        }

        await _db.SaveChangesAsync();
    }

    public async Task<DashboardStats> GetDashboardStatsAsync()
    {
        var cases = await _db.ReturnCases
            .AsNoTracking()
            .Include(c => c.Decisions)
            .ToListAsync();

        var openCount = cases.Count(c => c.Status != CaseStatus.Resolved && c.Status != CaseStatus.Rejected);
        var resolvedToday = cases.Count(c =>
            c.Status == CaseStatus.Resolved &&
            c.Decisions.Any(d => d.DecidedAt.Date == DateTime.Today));

        var resolvedCases = cases
            .Where(c => c.Status == CaseStatus.Resolved && c.Decisions.Count > 0)
            .ToList();

        var avgDays = resolvedCases.Count == 0
            ? 0
            : resolvedCases.Average(c =>
                (c.Decisions.Max(d => d.DecidedAt) - c.CreatedAt).TotalDays);

        var topReasons = cases
            .Where(c => !string.IsNullOrWhiteSpace(c.Description))
            .GroupBy(c => c.Description.Trim(), StringComparer.OrdinalIgnoreCase)
            .Select(g => new TopReason(g.Key, g.Count()))
            .OrderByDescending(r => r.Count)
            .Take(5)
            .ToList();

        return new DashboardStats(openCount, resolvedToday, avgDays, topReasons);
    }
}

public sealed class SqliteOrderRepository : IOrderRepository
{
    private readonly ReturnDeskDbContext _db;

    public SqliteOrderRepository(ReturnDeskDbContext db) => _db = db;

    public async Task<Order?> GetByIdAsync(Guid id)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Cases)
                    .ThenInclude(c => c.Decisions)
            .Include(o => o.Items)
                .ThenInclude(i => i.Cases)
                    .ThenInclude(c => c.Photos)
            .FirstOrDefaultAsync(o => o.Id == id);

        return order is null ? null : DomainMapper.ToDomain(order);
    }

    public async Task<Order?> GetByItemIdAsync(Guid itemId)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.Items)
                .ThenInclude(i => i.Cases)
                    .ThenInclude(c => c.Decisions)
            .Include(o => o.Items)
                .ThenInclude(i => i.Cases)
                    .ThenInclude(c => c.Photos)
            .FirstOrDefaultAsync(o => o.Items.Any(i => i.Id == itemId));

        return order is null ? null : DomainMapper.ToDomain(order);
    }

    public async Task<Order?> GetByItemIdForCustomerAsync(Guid itemId, string customerUserId)
    {
        var order = await _db.Orders.AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.Cases).ThenInclude(c => c.Decisions)
            .Include(o => o.Items).ThenInclude(i => i.Cases).ThenInclude(c => c.Photos)
            .FirstOrDefaultAsync(o => o.CustomerUserId == customerUserId && o.Items.Any(i => i.Id == itemId));
        return order is null ? null : DomainMapper.ToDomain(order);
    }

    public async Task<List<Order>> GetByCustomerUserIdAsync(string customerUserId)
    {
        var records = await _db.Orders.AsNoTracking().Where(o => o.CustomerUserId == customerUserId)
            .Include(o => o.Items).ThenInclude(i => i.Cases).ThenInclude(c => c.Decisions)
            .Include(o => o.Items).ThenInclude(i => i.Cases).ThenInclude(c => c.Photos).ToListAsync();
        return records.Select(DomainMapper.ToDomain).ToList();
    }

    public async Task AddAsync(Order order)
    {
        var record = DomainMapper.ToRecord(order);
        _db.Orders.Add(record);
        await _db.SaveChangesAsync();
    }
}

public static class DbSeeder
{
    public static async Task SeedIfEmptyAsync(ReturnDeskDbContext db)
    {
        if (await db.Orders.AnyAsync())
            return;

        var orders = new List<OrderRecord>
        {
            new()
            {
                Id = Guid.NewGuid(),
                CustomerName = "Ahmet Yılmaz",
                PurchasedAt = DateTime.Now.AddDays(-10),
                Items =
                [
                    new OrderItemRecord
                    {
                        Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        ProductName = "Wireless Kulaklık",
                        PricePaid = 499.90m
                    },
                    new OrderItemRecord
                    {
                        Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        ProductName = "Bluetooth Hoparlör",
                        PricePaid = 299.90m
                    }
                ]
            },
            new()
            {
                Id = Guid.NewGuid(),
                CustomerName = "Ayşe Demir",
                PurchasedAt = DateTime.Now.AddDays(-30),
                Items =
                [
                    new OrderItemRecord
                    {
                        Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                        ProductName = "Akıllı Saat",
                        PricePaid = 1299.90m
                    }
                ]
            },
            new()
            {
                Id = Guid.NewGuid(),
                CustomerName = "Mehmet Kaya",
                PurchasedAt = DateTime.Now.AddDays(-5),
                Items =
                [
                    new OrderItemRecord
                    {
                        Id = Guid.Parse("44444444-4444-4444-4444-444444444444"),
                        ProductName = "USB-C Hub",
                        PricePaid = 199.90m
                    },
                    new OrderItemRecord
                    {
                        Id = Guid.Parse("55555555-5555-5555-5555-555555555555"),
                        ProductName = "USB-C Hub",
                        PricePaid = 199.90m
                    }
                ]
            }
        };

        db.Orders.AddRange(orders);
        await db.SaveChangesAsync();
    }
}

internal static class DomainMapper
{
    public static OrderRecord ToRecord(Order order) => new()
    {
        Id = order.Id,
        CustomerName = order.CustomerName,
        PurchasedAt = order.PurchasedAt,
        Items = order.Items.Select(i => new OrderItemRecord
        {
            Id = i.Id,
            OrderId = order.Id,
            ProductName = i.ProductName,
            PricePaid = i.PricePaid,
            Cases = i.Cases.Select(ToRecord).ToList()
        }).ToList()
    };

    public static ReturnCaseRecord ToRecord(ReturnCase c) => new()
    {
        Id = c.Id,
        OrderItemId = c.OrderItemId,
        Type = c.Type,
        PolicyName = c.PolicyName,
        Description = c.Description,
        CreatedAt = c.CreatedAt,
        Status = c.Status,
        Resolution = c.Resolution,
        Decisions = c.Decisions.Select(d => new DecisionRecord
        {
            Id = Guid.NewGuid(),
            ReturnCaseId = c.Id,
            NewStatus = d.NewStatus,
            Employee = d.Employee,
            Reason = d.Reason,
            DecidedAt = d.DecidedAt,
            Evidence = d.Evidence
        }).ToList(),
        Photos = c.PhotoPaths.Select(p => new CasePhotoRecord
        {
            Id = Guid.NewGuid(),
            ReturnCaseId = c.Id,
            Path = p
        }).ToList()
    };

    public static Order ToDomain(OrderRecord record)
    {
        var order = new Order(record.CustomerName, record.PurchasedAt);
        SetBackingField(order, nameof(Order.Id), record.Id);

        var itemsField = typeof(Order).GetField("_items", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var itemsList = (List<OrderItem>)itemsField.GetValue(order)!;

        foreach (var itemRecord in record.Items)
        {
            var item = new OrderItem(itemRecord.ProductName, itemRecord.PricePaid, itemRecord.Id);
            var casesField = typeof(OrderItem).GetField("_cases", BindingFlags.Instance | BindingFlags.NonPublic)!;
            var casesList = (List<ReturnCase>)casesField.GetValue(item)!;

            foreach (var caseRecord in itemRecord.Cases)
                casesList.Add(ToDomain(caseRecord));

            itemsList.Add(item);
        }

        return order;
    }

    public static ReturnCase ToDomain(ReturnCaseRecord record)
    {
        var returnCase = (ReturnCase)Activator.CreateInstance(
            typeof(ReturnCase),
            BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            args:
            [
                record.OrderItemId,
                record.Type,
                record.PolicyName,
                record.Description,
                record.CreatedAt
            ],
            culture: null)!;

        SetBackingField(returnCase, nameof(ReturnCase.Id), record.Id);
        SetBackingField(returnCase, nameof(ReturnCase.Resolution), record.Resolution);

        var decisionsField = typeof(ReturnCase).GetField("_decisions", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var decisionsList = (List<Decision>)decisionsField.GetValue(returnCase)!;
        foreach (var d in record.Decisions)
            decisionsList.Add(new Decision(d.NewStatus, d.Employee, d.Reason, d.DecidedAt, d.Evidence));

        var photosField = typeof(ReturnCase).GetField("_photoPaths", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var photosList = (List<string>)photosField.GetValue(returnCase)!;
        foreach (var p in record.Photos)
            photosList.Add(p.Path);

        var stateField = typeof(ReturnCase).GetField("_state", BindingFlags.Instance | BindingFlags.NonPublic)!;
        CaseState state = record.Status switch
        {
            CaseStatus.Submitted => new SubmittedState(),
            CaseStatus.Authorized => new AuthorizedState(),
            CaseStatus.Received => new ReceivedState(),
            CaseStatus.Resolved => new ResolvedState(),
            CaseStatus.Rejected => new RejectedState(),
            _ => new SubmittedState()
        };
        stateField.SetValue(returnCase, state);

        return returnCase;
    }

    private static void SetBackingField<T>(object target, string propertyName, T value)
    {
        var type = target.GetType();
        var backingField = type.GetField($"<{propertyName}>k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? type.GetField($"_{char.ToLowerInvariant(propertyName[0])}{propertyName[1..]}", BindingFlags.Instance | BindingFlags.NonPublic);

        if (backingField is not null)
        {
            backingField.SetValue(target, value);
            return;
        }

        var prop = type.GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (prop is { CanWrite: true })
            prop.SetValue(target, value);
    }
}
