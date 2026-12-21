using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Resolutions;

public class RepairAction : IResolutionAction
{
    public Resolution Type => Resolution.Repair;
    public bool ShipsToCustomer => true;
    public string Describe(OrderItem item) => $"{item.ProductName} will be repaired and sent back to you.";
}
