using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.States;

public class RejectedState : CaseState
{
    public override CaseStatus Status => CaseStatus.Rejected;
    public override bool IsOpen => false;
}
