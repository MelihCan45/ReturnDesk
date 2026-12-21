using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.States;

public class ReceivedState : CaseState
{
    public override CaseStatus Status => CaseStatus.Received;

    public override CaseState Resolve() => new ResolvedState();

    // İnceleme sonucu olumsuzsa (ör. kullanıcı hatası) talep reddedilebilir
    public override CaseState Reject() => new RejectedState();
}
