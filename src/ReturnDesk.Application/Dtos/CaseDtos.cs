using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Application.Dtos;

// Müşteri talep oluştururken gönderir
public record CreateCaseRequest(
    Guid OrderItemId,
    CaseType Type,
    string Description,
    List<string> PhotoPaths
);

// Personel onay/red için
public record AuthorizeCaseRequest(
    string Employee,
    string Reason,
    string? Evidence = null
);

public record RejectCaseRequest(
    string Employee,
    string Reason,
    string? Evidence = null
);

// Depo personeli ürün aldığında
public record ReceiveCaseRequest(
    string Employee,
    string Condition,
    string? Evidence = null
);

// Sonuçlandırma için
public record ResolveCaseRequest(
    Resolution Resolution,
    string Employee,
    string Reason,
    string? Evidence = null
);

// Listeleme için özet
public record CaseSummary(
    Guid Id,
    Guid OrderItemId,
    string ProductName,
    decimal PricePaid,
    CaseType Type,
    CaseStatus Status,
    Resolution? Resolution,
    string PolicyName,
    DateTime CreatedAt,
    int PhotoCount
);

// Detay görüntüleme için
public record CaseDetail(
    Guid Id,
    Guid OrderItemId,
    string ProductName,
    decimal PricePaid,
    CaseType Type,
    CaseStatus Status,
    Resolution? Resolution,
    string PolicyName,
    string Description,
    DateTime CreatedAt,
    List<string> PhotoPaths,
    List<DecisionDto> Decisions,
    List<NotificationDto>? Notifications = null
);

// Müşteriye gönderilen (simüle edilmiş) bildirim
public record NotificationDto(DateTime At, string Message);

public record DecisionDto(
    CaseStatus NewStatus,
    string Employee,
    string Reason,
    DateTime DecidedAt,
    string? Evidence
);

// Dashboard için istatistikler
public record DashboardStats(
    int OpenCases,
    int ResolvedToday,
    double AvgProcessingDays,
    List<TopReason> TopReasons
);

public record TopReason(string Reason, int Count);
