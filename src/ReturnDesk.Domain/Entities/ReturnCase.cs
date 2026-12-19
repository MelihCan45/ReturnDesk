using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Observers;
using ReturnDesk.Domain.Rules;
using ReturnDesk.Domain.States;

namespace ReturnDesk.Domain.Entities;

public class ReturnCase
{
    private readonly List<Decision> _decisions = new();
    private readonly List<string> _photoPaths = new();
    private readonly List<ICaseObserver> _observers = new();
    private CaseState _state = new SubmittedState();

    internal ReturnCase(Guid orderItemId, CaseType type, string policyName, string description, DateTime createdAt)
    {
        OrderItemId = orderItemId;
        Type = type;
        PolicyName = policyName;
        Description = description;
        CreatedAt = createdAt;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public Guid OrderItemId { get; }
    public CaseType Type { get; }
    public string PolicyName { get; }  // Karar verilirken geçerli olan kural
    public string Description { get; }
    public DateTime CreatedAt { get; }
    public CaseStatus Status => _state.Status;
    public Resolution? Resolution { get; private set; }
    public IReadOnlyList<Decision> Decisions => _decisions;
    public IReadOnlyList<string> PhotoPaths => _photoPaths;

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
    public void MarkReceived(string employee, string condition, DateTime now, string? evidence = null) =>
        ChangeState(_state.Receive(), employee, condition, now, null, evidence);

    public void Resolve(Resolution resolution, string employee, string reason, DateTime now, string? evidence = null) =>
        ChangeState(_state.Resolve(), employee, reason, now, resolution, evidence);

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
