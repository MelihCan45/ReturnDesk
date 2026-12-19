using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Policies;

// İade kuralı: satın almadan sonra belirli gün sayısı içinde
public class ReturnPolicy : IEligibilityPolicy
{
    private readonly int _days;

    public ReturnPolicy(int days = 14) => _days = days;

    public CaseType Type => CaseType.Return;
    public string Name => $"Return - {_days} days";

    public bool IsEligible(DateTime purchasedAt, DateTime now) =>
        now <= purchasedAt.AddDays(_days);
}
