using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Policies;

// Garanti kuralı: satın almadan sonra belirli ay sayısı içinde
public class WarrantyPolicy : IEligibilityPolicy
{
    private readonly int _months;

    public WarrantyPolicy(int months = 24) => _months = months;

    public CaseType Type => CaseType.Warranty;
    public string Name => $"Warranty - {_months} months";

    public bool IsEligible(DateTime purchasedAt, DateTime now) =>
        now <= purchasedAt.AddMonths(_months);
}
