using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Observers;

// Müşteriye giden tek bir bildirim
public record CaseNotification(DateTime At, string Message);

// Müşteri bildirimi (simülasyon: mesajlar listede tutulur, repository veritabanına yazar)
public class CustomerNotifier : ICaseObserver
{
    private readonly List<CaseNotification> _notifications;

    // history: talep veritabanından okunduğunda daha önce gönderilmiş bildirimler
    public CustomerNotifier(IEnumerable<CaseNotification>? history = null) =>
        _notifications = history?.ToList() ?? new();

    public IReadOnlyList<CaseNotification> Notifications => _notifications;

    public IReadOnlyList<string> Messages => _notifications.Select(n => n.Message).ToList();

    // Durum değişikliği dışındaki bildirimler için (ör. "Talebiniz alındı")
    public void Notify(DateTime at, string message) =>
        _notifications.Add(new CaseNotification(at, message));

    public void OnAnnouncement(ReturnCase returnCase, string message, DateTime at) => Notify(at, message);

    public void OnStatusChanged(ReturnCase returnCase, Decision decision)
    {
        var text = $"Your request status has changed to: {StatusText(decision.NewStatus)}. Reason: {decision.Reason}";

        if (returnCase.Resolution is { } resolution)
            text += $" Resolution: {ResolutionText(resolution)}.";

        Notify(decision.DecidedAt, text);
    }

    private static string StatusText(CaseStatus status) => status switch
    {
        CaseStatus.Submitted => "Submitted",
        CaseStatus.Authorized => "Authorized",
        CaseStatus.Received => "Item received",
        CaseStatus.Resolved => "Resolved",
        CaseStatus.Rejected => "Rejected",
        _ => status.ToString()
    };

    private static string ResolutionText(Resolution resolution) => resolution switch
    {
        Resolution.Refund => "Refund",
        Resolution.Replacement => "Replacement",
        Resolution.Repair => "Repair",
        _ => resolution.ToString()
    };
}
