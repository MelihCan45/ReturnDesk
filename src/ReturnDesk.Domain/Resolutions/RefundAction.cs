using System.Globalization;
using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Resolutions;

public class RefundAction : IResolutionAction
{
    public Resolution Type => Resolution.Refund;
    public bool ShipsToCustomer => false;
    public string Describe(OrderItem item) => $"A refund of {item.PricePaid.ToString("0.00", CultureInfo.InvariantCulture)} will be issued for {item.ProductName}.";
}
