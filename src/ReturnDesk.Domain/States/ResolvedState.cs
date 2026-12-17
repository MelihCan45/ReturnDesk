using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.States;

public class ResolvedState : CaseState
{
    public override CaseStatus Status => CaseStatus.Resolved;
    public override bool IsOpen => false;
}
