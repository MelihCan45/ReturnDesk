using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Observers;

// Müşteriye giden tek bir bildirim
public record CaseNotification(DateTime At, string Message);

// Müşteri bildirimi (simülasyon: mesajlar listede tutulur)
public class CustomerNotifier : ICaseObserver
{
    private readonly List<CaseNotification> _notifications = new();

    public IReadOnlyList<CaseNotification> Notifications => _notifications;

    public IReadOnlyList<string> Messages => _notifications.Select(n => n.Message).ToList();

    // Durum değişikliği dışındaki bildirimler için (ör. "Talebiniz alındı")
    public void Notify(DateTime at, string message) =>
        _notifications.Add(new CaseNotification(at, message));

    public void OnStatusChanged(ReturnCase returnCase, Decision decision)
    {
        var text = $"Talebinizin yeni durumu: {StatusText(decision.NewStatus)}. Gerekçe: {decision.Reason}";

        if (returnCase.Resolution is { } resolution)
            text += $" Sonuç: {ResolutionText(resolution)}.";

        Notify(decision.DecidedAt, text);
    }

    private static string StatusText(CaseStatus status) => status switch
    {
        CaseStatus.Submitted => "Gönderildi",
        CaseStatus.Authorized => "Onaylandı",
        CaseStatus.Received => "Ürün teslim alındı",
        CaseStatus.Resolved => "Sonuçlandı",
        CaseStatus.Rejected => "Reddedildi",
        _ => status.ToString()
    };

    private static string ResolutionText(Resolution resolution) => resolution switch
    {
        Resolution.Refund => "Para iadesi",
        Resolution.Replacement => "Değişim",
        Resolution.Repair => "Onarım",
        _ => resolution.ToString()
    };
}