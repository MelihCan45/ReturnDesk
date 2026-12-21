using System.Reflection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReturnDesk.Application.Dtos;
using ReturnDesk.Application.Interfaces;
using ReturnDesk.Application.Services;
using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Observers;
using ReturnDesk.Domain.Rules;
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
            .Include(c => c.Shipments)
            .Include(c => c.Notifications)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == id);

        return record is null ? null : DomainMapper.ToDomain(record);
    }

    public Task<List<CaseSummary>> GetAllSummariesAsync() => LoadSummariesAsync(_db.ReturnCases);

    public Task<List<CaseSummary>> GetOpenCasesAsync() => LoadSummariesAsync(
        _db.ReturnCases.Where(c => c.Status != CaseStatus.Resolved && c.Status != CaseStatus.Rejected));

    private async Task<List<CaseSummary>> LoadSummariesAsync(IQueryable<ReturnCaseRecord> query)
    {
        var cases = await query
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
                item?.ProductName ?? "Unknown",
                item?.PricePaid ?? 0,
                c.Type,
                c.Status,
                c.Resolution,
                c.PolicyName,
                c.CreatedAt,
                c.Photos.Count,
                c.Category);
        }).ToList();
    }

    public async Task AddAsync(ReturnCase returnCase)
    {
        _db.ReturnCases.Add(DomainMapper.ToRecord(returnCase));
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsConstraintViolation(ex))
        {
            // Aynı anda gelen iki istekten yalnızca biri kaydedilir
            throw new DomainException("An open request already exists for this item.");
        }
    }

    public async Task UpdateAsync(ReturnCase returnCase, Action? beforeCommit = null)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();

        var existing = await _db.ReturnCases
            .Include(c => c.Decisions)
            .Include(c => c.Photos)
            .Include(c => c.Shipments)
            .Include(c => c.Notifications)
            .AsSplitQuery()
            .FirstOrDefaultAsync(c => c.Id == returnCase.Id)
            ?? throw new DomainException("Case not found.");

        // Talep okunduğundan beri başka biri değiştirdiyse UPDATE hiçbir satırı etkilemez
        _db.Entry(existing).Property(c => c.Version).OriginalValue = returnCase.Version;
        existing.Version = returnCase.Version + 1;

        if (returnCase.Resolution == Resolution.Refund && existing.Resolution != Resolution.Refund)
        {
            var item = await _db.OrderItems.AsNoTracking().FirstAsync(i => i.Id == returnCase.OrderItemId);
            _db.Refunds.Add(new RefundRecord
            {
                OrderItemId = returnCase.OrderItemId,
                ReturnCaseId = returnCase.Id,
                Amount = item.PricePaid,
                RefundedAt = returnCase.Decisions[^1].DecidedAt
            });
        }

        existing.Status = returnCase.Status;
        existing.Resolution = returnCase.Resolution;
        AddNewChildren(existing, DomainMapper.ToRecord(returnCase));

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new DomainException("This case was just updated by someone else. Refresh the page and try again.");
        }
        catch (DbUpdateException ex) when (IsConstraintViolation(ex))
        {
            throw new DomainException("This item has already been refunded.");
        }

        beforeCommit?.Invoke();  // Hata fırlatırsa işlem onaylanmaz, kayıt geri alınır
        await transaction.CommitAsync();
    }

    // Kararlar, fotoğraflar, gönderiler ve bildirimler yalnızca eklenir; gönderilerin durumu da güncellenir
    private void AddNewChildren(ReturnCaseRecord existing, ReturnCaseRecord updated)
    {
        _db.Decisions.AddRange(updated.Decisions.Skip(existing.Decisions.Count));
        _db.CasePhotos.AddRange(updated.Photos.Skip(existing.Photos.Count));
        _db.Notifications.AddRange(updated.Notifications.Skip(existing.Notifications.Count));

        foreach (var shipment in updated.Shipments)
        {
            var current = existing.Shipments.FirstOrDefault(s => s.TrackingNumber == shipment.TrackingNumber);
            if (current is null)
            {
                _db.Shipments.Add(shipment);
                continue;
            }
            current.Status = shipment.Status;
            current.UpdatedAt = shipment.UpdatedAt;
        }
    }

    private static bool IsConstraintViolation(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteErrorCode: 19 };  // SQLITE_CONSTRAINT

    public async Task<DashboardStats> GetDashboardStatsAsync(int overdueAfterDays)
    {
        var summaries = await GetAllSummariesAsync();
        var closedAt = (await _db.Decisions
                .AsNoTracking()
                .Where(d => d.NewStatus == CaseStatus.Resolved || d.NewStatus == CaseStatus.Rejected)
                .ToListAsync())
            .ToDictionary(d => d.ReturnCaseId, d => d.DecidedAt);

        var rows = summaries
            .Select(c => new DashboardRow(c, closedAt.TryGetValue(c.Id, out var at) ? at : null))
            .ToList();

        return DashboardBuilder.Build(rows, overdueAfterDays, DateTime.Now);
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
                        ProductName = "Wireless Headphones",
                        PricePaid = 499.90m
                    },
                    new OrderItemRecord
                    {
                        Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        ProductName = "Bluetooth Speaker",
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
                        ProductName = "Smart Watch",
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
        }).ToList(),
        Category = c.Category,
        Version = c.Version,
        Shipments = c.Shipments.Select((s, index) => new ShipmentRecord
        {
            Id = Guid.NewGuid(),
            ReturnCaseId = c.Id,
            Sequence = index,
            Direction = s.Direction,
            TrackingNumber = s.TrackingNumber,
            Status = s.Status,
            UpdatedAt = s.UpdatedAt
        }).ToList(),
        Notifications = c.Observers
            .OfType<CustomerNotifier>()
            .SelectMany(n => n.Notifications)
            .Select((n, index) => new NotificationRecord
            {
                Id = Guid.NewGuid(),
                ReturnCaseId = c.Id,
                Sequence = index,
                At = n.At,
                Message = n.Message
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
                record.CreatedAt,
                record.Category
            ],
            culture: null)!;

        SetBackingField(returnCase, nameof(ReturnCase.Id), record.Id);
        SetBackingField(returnCase, nameof(ReturnCase.Resolution), record.Resolution);
        SetBackingField(returnCase, nameof(ReturnCase.Version), record.Version);

        var decisionsField = typeof(ReturnCase).GetField("_decisions", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var decisionsList = (List<Decision>)decisionsField.GetValue(returnCase)!;
        foreach (var d in record.Decisions.OrderBy(d => d.DecidedAt).ThenBy(d => d.NewStatus))
            decisionsList.Add(new Decision(d.NewStatus, d.Employee, d.Reason, d.DecidedAt, d.Evidence));

        var photosField = typeof(ReturnCase).GetField("_photoPaths", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var photosList = (List<string>)photosField.GetValue(returnCase)!;
        foreach (var p in record.Photos)
            photosList.Add(p.Path);

        var shipmentsField = typeof(ReturnCase).GetField("_shipments", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var shipmentsList = (List<Shipment>)shipmentsField.GetValue(returnCase)!;
        foreach (var s in record.Shipments.OrderBy(s => s.Sequence))
            shipmentsList.Add(new Shipment(s.Direction, s.TrackingNumber, s.Status, s.UpdatedAt));

        // Observer: talep her okunduğunda müşteri yeniden abone edilir, eski bildirimleri korunur
        returnCase.Subscribe(new CustomerNotifier(
            record.Notifications.OrderBy(n => n.Sequence).Select(n => new CaseNotification(n.At, n.Message))));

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
