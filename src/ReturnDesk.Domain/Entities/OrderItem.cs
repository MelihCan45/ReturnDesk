using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.Domain.Entities;

// Satın alınan TEK bir adet
public class OrderItem
{
    private readonly List<ReturnCase> _cases = new();

    // id verilmezse yeni bir Guid üretilir (örnek veriler için sabit id verilebilir)
    public OrderItem(string productName, decimal pricePaid, Guid? id = null)
    {
        Id = id ?? Guid.NewGuid();
        ProductName = productName;
        PricePaid = pricePaid;
    }

    public Guid Id { get; }
    public string ProductName { get; }
    public decimal PricePaid { get; }
    public IReadOnlyList<ReturnCase> Cases => _cases;

    public bool IsRefunded => _cases.Any(c => c.Resolution == Resolution.Refund);

    internal ReturnCase OpenCase(CaseType type, string policyName, string description, DateTime now)
    {
        if (IsRefunded)
            throw new DomainException("Bu ürünün parası zaten iade edildi.");

        if (_cases.Any(c => c.IsOpen))
            throw new DomainException("Bu ürün için zaten açık bir talep var.");

        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Sorun açıklaması boş olamaz.");

        var returnCase = new ReturnCase(Id, type, policyName, description, now);
        _cases.Add(returnCase);
        return returnCase;
    }
}