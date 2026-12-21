using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Policies;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.Application;

// appsettings.json içindeki "Policies" bölümü. İade ve garanti kuralları ayrı ayrı ayarlanır.
public class PolicyOptions
{
    public int ReturnDays { get; set; } = 14;
    public int WarrantyMonths { get; set; } = 24;
    public int OverdueAfterDays { get; set; } = 3;  // Panelde "geciken talep" sınırı

    // Talep türüne uygun stratejiyi ayarlardaki sürelerle oluşturur
    public IEligibilityPolicy For(CaseType type) => type switch
    {
        CaseType.Return => new ReturnPolicy(ReturnDays),
        CaseType.Warranty => new WarrantyPolicy(WarrantyMonths),
        _ => throw new DomainException("Invalid request type.")
    };

    public void Validate()
    {
        if (ReturnDays <= 0 || WarrantyMonths <= 0 || OverdueAfterDays <= 0)
            throw new InvalidOperationException("All values in the 'Policies' section must be greater than zero.");
    }
}
