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

    private readonly IShippingService _shipping;
    private readonly PolicyOptions _policies;

    public CaseService(
        ICaseRepository cases, IOrderRepository orders, RefundService refunds,
        IShippingService shipping, PolicyOptions policies)
    {
        _cases = cases;
        _orders = orders;
        _refunds = refunds;
        _shipping = shipping;
        _policies = policies;
    }

    // Müşteri yeni talep oluşturur
    public Task<CaseDetail> CreateCaseAsync(CreateCaseRequest request, DateTime now)
        => CreateCaseAsync(request, "test-customer", now);

    public async Task<CaseDetail> CreateCaseAsync(CreateCaseRequest request, string customerUserId, DateTime now)
    {
        var order = await _orders.GetByItemIdForCustomerAsync(request.OrderItemId, customerUserId)
            ?? throw new DomainException("Order item not found.");

        if (!Enum.IsDefined(request.Category))
            throw new DomainException("Invalid reason category.");

        // Policy seçimi: Return mı Warranty mi? Süreler ayarlardan gelir
        IEligibilityPolicy policy = _policies.For(request.Type);

        // Order üzerinden case aç (strategy pattern kullanır)
        var returnCase = order.OpenCase(request.OrderItemId, policy, request.Description, now, request.Category);

        // Observer: müşteri bu talebin durum değişikliklerinden haberdar edilir
        var notifier = new CustomerNotifier();
        notifier.Notify(now, $"Your request has been received. Applied policy: {returnCase.PolicyName}.");
        returnCase.Subscribe(notifier);

        // Fotoğraflar eklenir
        foreach (var photo in request.PhotoPaths)
            returnCase.AddPhoto(photo);

        await _cases.AddAsync(returnCase);

        return MapToDetail(returnCase, order);
    }

    // Personel onaylar; müşteriye iade kargo etiketi oluşturulur
    public async Task<CaseDetail> AuthorizeAsync(Guid caseId, AuthorizeCaseRequest request, DateTime now)
    {
        var returnCase = await GetCaseAsync(caseId);

        returnCase.Authorize(request.Employee, request.Reason, now, request.Evidence);
        Ship(returnCase, ShipmentDirection.ToWarehouse, now);
        await _cases.UpdateAsync(returnCase);

        return await ToDetailAsync(returnCase);
    }

    // Personel reddeder
    public async Task<CaseDetail> RejectAsync(Guid caseId, RejectCaseRequest request, DateTime now)
    {
        var returnCase = await GetCaseAsync(caseId);
        var itemIsInWarehouse = returnCase.Status == CaseStatus.Received;

        returnCase.Reject(request.Employee, request.Reason, now, request.Evidence);
        if (itemIsInWarehouse)
            Ship(returnCase, ShipmentDirection.ToCustomer, now);  // Reddedilen ürün müşteriye geri gönderilir
        await _cases.UpdateAsync(returnCase);

        return await ToDetailAsync(returnCase);
    }

    // Depo ürünü alır
    public async Task<CaseDetail> ReceiveAsync(Guid caseId, ReceiveCaseRequest request, DateTime now)
    {
        var returnCase = await GetCaseAsync(caseId);

        returnCase.MarkReceived(request.Employee, request.Condition, now, request.Evidence);
        await _cases.UpdateAsync(returnCase);

        return await ToDetailAsync(returnCase);
    }

    // Sonuçlandırma (para iadesi/değişim/onarım)
    public async Task<CaseDetail> ResolveAsync(Guid caseId, ResolveCaseRequest request, DateTime now)
    {
        var returnCase = await GetCaseAsync(caseId);
        var item = FindItem(await GetOrderAsync(returnCase.OrderItemId), returnCase.OrderItemId);

        if (request.Resolution == Resolution.Refund)
        {
            // Para iadesi: ödeme simülasyonu ve tekrar ödeme koruması RefundService içindedir
            await _refunds.RefundAsync(item, returnCase, request.Employee, request.Reason, now, request.Evidence);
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

            var action = creator.Resolve(item, returnCase, request.Employee, request.Reason, now, request.Evidence);
            if (action.ShipsToCustomer)
                Ship(returnCase, ShipmentDirection.ToCustomer, now);
            await _cases.UpdateAsync(returnCase);
        }

        return await ToDetailAsync(returnCase);
    }

    // Kargo simülasyonu: aktif gönderiyi bir sonraki duruma geçirir
    public async Task<CaseDetail> AdvanceShipmentAsync(Guid caseId, DateTime now)
    {
        var returnCase = await GetCaseAsync(caseId);
        var active = returnCase.ActiveShipment
            ?? throw new DomainException("There is no active shipment for this case.");

        returnCase.UpdateActiveShipment(_shipping.GetNextStatus(active.Status), now);
        await _cases.UpdateAsync(returnCase);

        return await ToDetailAsync(returnCase);
    }

    public PolicyInfo GetPolicyInfo() => new(_policies.ReturnDays, _policies.WarrantyMonths);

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
        return returnCase is null ? null : await ToDetailAsync(returnCase);
    }

    public async Task<DashboardStats> GetDashboardStatsAsync() =>
        await _cases.GetDashboardStatsAsync(_policies.OverdueAfterDays);

    private async Task<ReturnCase> GetCaseAsync(Guid id) =>
        await _cases.GetByIdAsync(id) ?? throw new DomainException("Case not found.");

    private async Task<Order> GetOrderAsync(Guid itemId) =>
        await _orders.GetByItemIdAsync(itemId) ?? throw new DomainException("Product not found.");

    private static OrderItem FindItem(Order order, Guid itemId) => order.Items.First(i => i.Id == itemId);

    private void Ship(ReturnCase returnCase, ShipmentDirection direction, DateTime now) =>
        returnCase.AddShipment(direction, _shipping.CreateShipment(direction), now);

    private async Task<CaseDetail> ToDetailAsync(ReturnCase returnCase) =>
        MapToDetail(returnCase, await GetOrderAsync(returnCase.OrderItemId));

    private static CaseDetail MapToDetail(ReturnCase returnCase, Order order)
    {
        var item = FindItem(order, returnCase.OrderItemId);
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
                .Select(n => new NotificationDto(n.At, n.Message))
                .ToList(),
            returnCase.Shipments.Select(s => new ShipmentDto(s.Direction, s.TrackingNumber, s.Status, s.UpdatedAt)).ToList(),
            returnCase.Category,
            order.PurchasedAt,
            item.Cases
                .Where(c => c.Id != returnCase.Id)
                .OrderByDescending(c => c.CreatedAt)
                .Select(c => new ItemHistoryDto(c.Id, c.Type, c.Status, c.Resolution, c.CreatedAt))
                .ToList()
        );
    }
}
public record CustomerOrderItemDto(Guid Id, string ProductName, decimal PricePaid, DateTime PurchasedAt);
