using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Policies;

// STRATEGY örüntüsü: uygunluk kontrolünün ortak arayüzü
public interface IEligibilityPolicy
{
    CaseType Type { get; }
    string Name { get; }
    bool IsEligible(DateTime purchasedAt, DateTime now);
}
