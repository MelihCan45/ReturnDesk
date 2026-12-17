using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Resolutions;

public class RepairAction : IResolutionAction
{
    public Resolution Type => Resolution.Repair;
    public string Describe(OrderItem item) => $"{item.ProductName} onarıma gönderilecek.";
}
