using ReturnDesk.Application.Dtos;
using ReturnDesk.Application.Interfaces;
using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Observers;
using ReturnDesk.Domain.Policies;
using ReturnDesk.Domain.Resolutions;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.Application.Services;

public class CaseService
{
    private readonly ICaseRepository _cases;
    private readonly IOrderRepository _orders;
    private readonly RefundService _refunds;

    public CaseService(ICaseRepository cases, IOrderRepository orders, RefundService refunds)
    {
        _cases = cases;
        _orders = orders;
        _refunds = refunds;
    }

    // Müşteri yeni talep oluşturur
    public Task<CaseDetail> CreateCaseAsync(CreateCaseRequest request, DateTime now)
        => CreateCaseAsync(request, "test-customer", now);

    public async Task<CaseDetail> CreateCaseAsync(CreateCaseRequest request, string customerUserId, DateTime now)
    {
        var order = await _orders.GetByItemIdForCustomerAsync(request.OrderItemId, customerUserId)
            ?? throw new DomainException("Order item not found.");

        // Policy seçimi: Return mı Warranty mi?
        IEligibilityPolicy policy = request.Type switch
        {
            CaseType.Return => new ReturnPolicy(14),
            CaseType.Warranty => new WarrantyPolicy(24),
            _ => throw new DomainException("Invalid request type.")
        };

        // Order üzerinden case aç (strategy pattern kullanır)
        var returnCase = order.OpenCase(request.OrderItemId, policy, request.Description, now);

        // Observer: müşteri bu talebin durum değişikliklerinden haberdar edilir
        var notifier = new CustomerNotifier();
        notifier.Notify(now, $"Your request has been received. Applied policy: {returnCase.PolicyName}.");
        returnCase.Subscribe(notifier);

        // Fotoğraflar eklenir
        foreach (var photo in request.PhotoPaths)
            returnCase.AddPhoto(photo);

        await _cases.AddAsync(returnCase);

        return MapToDetail(returnCase, order.Items.First(i => i.Id == request.OrderItemId));
    }

    // Personel onaylar
    public async Task<CaseDetail> AuthorizeAsync(Guid caseId, AuthorizeCaseRequest request, DateTime now)
    {
        var returnCase = await _cases.GetByIdAsync(caseId)
            ?? throw new DomainException("Case not found.");

        returnCase.Authorize(request.Employee, request.Reason, now, request.Evidence);
        await _cases.UpdateAsync(returnCase);

        var item = (await _orders.GetByItemIdAsync(returnCase.OrderItemId))?.Items.First(i => i.Id == returnCase.OrderItemId)
            ?? throw new DomainException("Product not found.");

        return MapToDetail(returnCase, item);
    }

    // Personel reddeder
    public async Task<CaseDetail> RejectAsync(Guid caseId, RejectCaseRequest request, DateTime now)
    {
        var returnCase = await _cases.GetByIdAsync(caseId)
            ?? throw new DomainException("Case not found.");

        returnCase.Reject(request.Employee, request.Reason, now, request.Evidence);
        await _cases.UpdateAsync(returnCase);

        var item = (await _orders.GetByItemIdAsync(returnCase.OrderItemId))?.Items.First(i => i.Id == returnCase.OrderItemId)
            ?? throw new DomainException("Product not found.");

        return MapToDetail(returnCase, item);
    }

    // Depo ürünü alır
    public async Task<CaseDetail> ReceiveAsync(Guid caseId, ReceiveCaseRequest request, DateTime now)
    {
        var returnCase = await _cases.GetByIdAsync(caseId)
            ?? throw new DomainException("Case not found.");

        returnCase.MarkReceived(request.Employee, request.Condition, now, request.Evidence);
        await _cases.UpdateAsync(returnCase);

        var item = (await _orders.GetByItemIdAsync(returnCase.OrderItemId))?.Items.First(i => i.Id == returnCase.OrderItemId)
            ?? throw new DomainException("Product not found.");

        return MapToDetail(returnCase, item);
    }

    // Resolvedrma (para iadesi/değişim/onarım)
    public async Task<CaseDetail> ResolveAsync(Guid caseId, ResolveCaseRequest request, DateTime now)
    {
        var returnCase = await _cases.GetByIdAsync(caseId)
            ?? throw new DomainException("Case not found.");

        var item = (await _orders.GetByItemIdAsync(returnCase.OrderItemId))?.Items.First(i => i.Id == returnCase.OrderItemId)
            ?? throw new DomainException("Product not found.");

        if (request.Resolution == Resolution.Refund)
        {
            // Para iadesi: ödeme simülasyonu ve tekrar ödeme koruması RefundService içindedir
            _refunds.Refund(item, returnCase, request.Employee, request.Reason, now, request.Evidence);
        }
        else
        {
            // Factory Method pattern: uygun creator seçilir
            ResolutionCreator creator = request.Resolution switch
            {
                Resolution.Replacement => new ReplacementCreator(),
                Resolution.Repair => new RepairCreator(),
                _ => throw new DomainException("Invalid resolution type.")
            };

            creator.Resolve(item, returnCase, request.Employee, request.Reason, now, request.Evidence);
        }
        await _cases.UpdateAsync(returnCase);

        return MapToDetail(returnCase, item);
    }

    public async Task<List<CaseSummary>> GetAllCasesAsync() => await _cases.GetAllSummariesAsync();
    public async Task<List<CaseSummary>> GetOpenCasesAsync() => await _cases.GetOpenCasesAsync();
    public async Task<List<CustomerOrderItemDto>> GetCustomerOrderItemsAsync(string customerUserId)
    {
        var orders = await _orders.GetByCustomerUserIdAsync(customerUserId);
        return orders.SelectMany(o => o.Items.Select(i => new CustomerOrderItemDto(i.Id, i.ProductName, i.PricePaid, o.PurchasedAt))).ToList();
    }

    public async Task<List<CaseSummary>> GetCustomerCasesAsync(string customerUserId)
    {
        var orders = await _orders.GetByCustomerUserIdAsync(customerUserId);
        var itemIds = orders.SelectMany(o => o.Items).Select(i => i.Id).ToHashSet();
        var all = await _cases.GetAllSummariesAsync();
        return all.Where(c => itemIds.Contains(c.OrderItemId)).ToList();
    }
    public async Task<CaseDetail?> GetCustomerCaseDetailAsync(Guid id, string customerUserId)
    {
        var detail = await GetCaseDetailAsync(id);
        if (detail is null) return null;
        var orders = await _orders.GetByCustomerUserIdAsync(customerUserId);
        return orders.SelectMany(o => o.Items).Any(i => i.Id == detail.OrderItemId) ? detail : null;
    }
    public async Task<CaseDetail?> GetCaseDetailAsync(Guid id)
    {
        var returnCase = await _cases.GetByIdAsync(id);
        if (returnCase == null) return null;

        var item = (await _orders.GetByItemIdAsync(returnCase.OrderItemId))?.Items.First(i => i.Id == returnCase.OrderItemId);
        if (item == null) return null;

        return MapToDetail(returnCase, item);
    }

    public async Task<DashboardStats> GetDashboardStatsAsync() => await _cases.GetDashboardStatsAsync();

    private static CaseDetail MapToDetail(ReturnCase returnCase, OrderItem item)
    {
        return new CaseDetail(
            returnCase.Id,
            returnCase.OrderItemId,
            item.ProductName,
            item.PricePaid,
            returnCase.Type,
            returnCase.Status,
            returnCase.Resolution,
            returnCase.PolicyName,
            returnCase.Description,
            returnCase.CreatedAt,
            returnCase.PhotoPaths.ToList(),
            returnCase.Decisions.Select(d => new DecisionDto(d.NewStatus, d.Employee, d.Reason, d.DecidedAt, d.Evidence)).ToList(),
            returnCase.Observers
                .OfType<CustomerNotifier>()
                .SelectMany(n => n.Notifications)
                .OrderBy(n => n.At)
                .Select(n => new NotificationDto(n.At, n.Message))
                .ToList()
        );
    }
}
public record CustomerOrderItemDto(Guid Id, string ProductName, decimal PricePaid, DateTime PurchasedAt);
