using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Resolutions;

public class RefundAction : IResolutionAction
{
    public Resolution Type => Resolution.Refund;
    public string Describe(OrderItem item) => $"{item.ProductName} için {item.PricePaid} TL iade edilecek.";
}
