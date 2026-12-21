using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.Domain.Resolutions;

// FACTORY METHOD örüntüsü: hangi nesnenin üretileceğine alt sınıf karar verir
public abstract class ResolutionCreator
{
    protected abstract IResolutionAction CreateAction();   // factory method

    // Ortak akış: nesneyi üret, talebi sonuçlandır, müşteriye duyur
    public IResolutionAction Resolve(
        OrderItem item, ReturnCase returnCase, string employee, string reason, DateTime now, string? evidence = null)
    {
        if (returnCase.OrderItemId != item.Id)
            throw new DomainException("This request does not belong to this item.");

        var action = CreateAction();
        returnCase.Resolve(action.Type, employee, reason, now, evidence);
        returnCase.Announce(action.Describe(item), now);
        return action;
    }
}
