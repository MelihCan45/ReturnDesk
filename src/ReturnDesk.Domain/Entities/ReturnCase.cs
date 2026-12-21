using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Observers;
using ReturnDesk.Domain.Rules;
using ReturnDesk.Domain.States;

namespace ReturnDesk.Domain.Entities;

public class ReturnCase
{
    private readonly List<Decision> _decisions = new();
    private readonly List<string> _photoPaths = new();
    private readonly List<Shipment> _shipments = new();
    private readonly List<ICaseObserver> _observers = new();
    private CaseState _state = new SubmittedState();

    internal ReturnCase(
        Guid orderItemId, CaseType type, string policyName, string description, DateTime createdAt, ReasonCategory category)
    {
        OrderItemId = orderItemId;
        Type = type;
        PolicyName = policyName;
        Description = description;
        CreatedAt = createdAt;
        Category = category;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public Guid OrderItemId { get; }
    public CaseType Type { get; }
    public ReasonCategory Category { get; }
    public string PolicyName { get; }  // Karar verilirken geçerli olan kural
    public string Description { get; }
    public DateTime CreatedAt { get; }
    public int Version { get; private set; }  // Kaydın okunduğu andaki sürümü (eşzamanlılık kontrolü)
    public CaseStatus Status => _state.Status;
    public Resolution? Resolution { get; private set; }
    public IReadOnlyList<Decision> Decisions => _decisions;
    public IReadOnlyList<string> PhotoPaths => _photoPaths;
    public IReadOnlyList<Shipment> Shipments => _shipments;

    public bool IsOpen => _state.IsOpen;

    public IReadOnlyList<ICaseObserver> Observers => _observers;

    public void Subscribe(ICaseObserver observer) => _observers.Add(observer);
    public void Unsubscribe(ICaseObserver observer) => _observers.Remove(observer);

    public void AddPhoto(string path) => _photoPaths.Add(path);

    // Hangi geçişin yapılabileceğine mevcut durum nesnesi karar verir
    // evidence: kararı destekleyen kanıt (isteğe bağlı; ör. fotoğraf bağlantısı, kargo takip no)
    public void Authorize(string employee, string reason, DateTime now, string? evidence = null) =>
        ChangeState(_state.Authorize(), employee, reason, now, null, evidence);

    public void Reject(string employee, string reason, DateTime now, string? evidence = null) =>
        ChangeState(_state.Reject(), employee, reason, now, null, evidence);

    // condition: ürünün depoya geldiğindeki durumu
    public void MarkReceived(string employee, string condition, DateTime now, string? evidence = null)
    {
        ChangeState(_state.Receive(), employee, condition, now, null, evidence);

        // Ürün depoda ise gelen kargo da teslim edilmiştir
        var index = _shipments.FindIndex(
            s => s.Direction == ShipmentDirection.ToWarehouse && s.Status != ShipmentStatus.Delivered);
        if (index >= 0)
            _shipments[index] = _shipments[index] with { Status = ShipmentStatus.Delivered, UpdatedAt = now };
    }

    public void Resolve(Resolution resolution, string employee, string reason, DateTime now, string? evidence = null) =>
        ChangeState(_state.Resolve(), employee, reason, now, resolution, evidence);

    // Durum değişikliği dışındaki gelişmeleri (kargo, sonuç açıklaması) abonelere duyurur
    public void Announce(string message, DateTime now)
    {
        foreach (var observer in _observers)
            observer.OnAnnouncement(this, message, now);
    }

    public void AddShipment(ShipmentDirection direction, string trackingNumber, DateTime now)
    {
        _shipments.Add(new Shipment(direction, trackingNumber, ShipmentStatus.LabelCreated, now));
        Announce(direction == ShipmentDirection.ToWarehouse
            ? $"Return label created. Send the item with tracking number {trackingNumber}."
            : $"A shipment to you has been created. Tracking number: {trackingNumber}.", now);
    }

    // Teslim edilmemiş gönderi (yoksa null)
    public Shipment? ActiveShipment => _shipments.LastOrDefault(s => s.Status != ShipmentStatus.Delivered);

    public void UpdateActiveShipment(ShipmentStatus status, DateTime now)
    {
        var active = ActiveShipment ?? throw new DomainException("There is no active shipment for this case.");
        _shipments[_shipments.IndexOf(active)] = active with { Status = status, UpdatedAt = now };

        var text = status switch
        {
            ShipmentStatus.InTransit => "in transit",
            ShipmentStatus.Delivered => "delivered",
            _ => "label created"
        };
        Announce($"Shipment {active.TrackingNumber}: {text}.", now);
    }

    private void ChangeState(
        CaseState next, string employee, string reason, DateTime now,
        Resolution? resolution = null, string? evidence = null)
    {
        if (string.IsNullOrWhiteSpace(employee) || string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Staff member and reason are required.");

        _state = next;
        Resolution = resolution;
        var decision = new Decision(
            next.Status, employee, reason, now,
            string.IsNullOrWhiteSpace(evidence) ? null : evidence.Trim());
        _decisions.Add(decision);

        // Abonelere haber ver
        foreach (var observer in _observers)
            observer.OnStatusChanged(this, decision);
    }
}
