using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.States;

public class AuthorizedState : CaseState
{
    public override CaseStatus Status => CaseStatus.Authorized;

    public override CaseState Receive() => new ReceivedState();
}
