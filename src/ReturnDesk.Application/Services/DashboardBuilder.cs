using ReturnDesk.Application.Dtos;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Application.Services;

// Panel istatistiği için bir talebin gerekli alanları
public record DashboardRow(CaseSummary Case, DateTime? ClosedAt);

public static class DashboardBuilder
{
    public static DashboardStats Build(IReadOnlyList<DashboardRow> rows, int overdueAfterDays, DateTime now)
    {
        var open = rows.Where(r => r.ClosedAt is null).Select(r => r.Case).ToList();
        var resolved = rows.Where(r => r.Case.Status == CaseStatus.Resolved && r.ClosedAt is not null).ToList();

        return new DashboardStats(
            open.Count,
            resolved.Count(r => r.ClosedAt!.Value.Date == now.Date),
            resolved.Select(r => (r.ClosedAt!.Value - r.Case.CreatedAt).TotalDays).DefaultIfEmpty(0).Average(),
            rows.GroupBy(r => r.Case.Category)
                .Select(g => new TopReason(g.Key.ToString(), g.Count()))
                .OrderByDescending(r => r.Count).Take(5).ToList(),
            rows.GroupBy(r => r.Case.ProductName.Trim())
                .Select(g => new TopProduct(g.Key, g.Count()))
                .OrderByDescending(p => p.Count).Take(5).ToList(),
            open.Where(c => c.CreatedAt <= now.AddDays(-overdueAfterDays))
                .OrderBy(c => c.CreatedAt).ToList(),
            overdueAfterDays);
    }
}
