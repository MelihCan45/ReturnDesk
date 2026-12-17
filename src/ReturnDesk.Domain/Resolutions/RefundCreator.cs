namespace ReturnDesk.Domain.Resolutions;

public class RefundCreator : ResolutionCreator
{
    protected override IResolutionAction CreateAction() => new RefundAction();
}
