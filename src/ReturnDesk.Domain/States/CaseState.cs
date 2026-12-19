using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.Domain.States;

// STATE örüntüsü: her durum ayrı bir sınıftır.
// Varsayılan olarak hiçbir işleme izin verilmez;
// her durum yalnızca kendi izin verdiği işlemleri ezer (override).
public abstract class CaseState
{
    public abstract CaseStatus Status { get; }
    public virtual bool IsOpen => true;

    public virtual CaseState Authorize() => throw NotAllowed();
    public virtual CaseState Reject() => throw NotAllowed();
    public virtual CaseState Receive() => throw NotAllowed();
    public virtual CaseState Resolve() => throw NotAllowed();

    private DomainException NotAllowed() =>
        new($"This action is not allowed while the case is in '{Status}' status.");
}
