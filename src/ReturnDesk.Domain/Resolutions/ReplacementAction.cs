using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Resolutions;

public class ReplacementAction : IResolutionAction
{
    public Resolution Type => Resolution.Replacement;
    public string Describe(OrderItem item) => $"{item.ProductName} yenisiyle değiştirilecek.";
}
