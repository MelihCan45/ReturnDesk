using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Policies;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.Domain.Entities;

public class Order
{
    private readonly List<OrderItem> _items = new();

    public Order(string customerName, DateTime purchasedAt)
    {
        CustomerName = customerName;
        PurchasedAt = purchasedAt;
    }

    public Guid Id { get; } = Guid.NewGuid();
    public string CustomerName { get; }
    public DateTime PurchasedAt { get; }
    public IReadOnlyList<OrderItem> Items => _items;

    // Her adet ayrı kayıt olur; böylece kısmi iade doğru takip edilir
    public void AddItem(string productName, decimal unitPrice, int quantity = 1)
    {
        for (var i = 0; i < quantity; i++)
            _items.Add(new OrderItem(productName, unitPrice));
    }

    // Sabit id'li tek bir kalem ekler (örnek veri / test için)
    public void AddItem(Guid itemId, string productName, decimal unitPrice)
        => _items.Add(new OrderItem(productName, unitPrice, itemId));

    // Hangi kuralın (strateji) kullanılacağını çağıran taraf seçer
    public ReturnCase OpenCase(
        Guid itemId, IEligibilityPolicy policy, string description, DateTime now,
        ReasonCategory category = ReasonCategory.Other)
    {
        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new DomainException("This item was not found in the order.");

        if (!policy.IsEligible(PurchasedAt, now))
            throw new DomainException($"The eligibility period has expired ({policy.Name}).");

        return item.OpenCase(policy.Type, policy.Name, description, now, category);
    }
}
