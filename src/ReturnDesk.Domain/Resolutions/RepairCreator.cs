namespace ReturnDesk.Domain.Resolutions;

public class RepairCreator : ResolutionCreator
{
    protected override IResolutionAction CreateAction() => new RepairAction();
}
