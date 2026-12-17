namespace ReturnDesk.Domain.Resolutions;

public class ReplacementCreator : ResolutionCreator
{
    protected override IResolutionAction CreateAction() => new ReplacementAction();
}
