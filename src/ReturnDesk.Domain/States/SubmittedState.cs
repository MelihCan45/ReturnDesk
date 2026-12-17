using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.States;

public class SubmittedState : CaseState
{
    public override CaseStatus Status => CaseStatus.Submitted;

    public override CaseState Authorize() => new AuthorizedState();
    public override CaseState Reject() => new RejectedState();
}
