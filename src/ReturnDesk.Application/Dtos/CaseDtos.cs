using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Application.Dtos;

// Müşteri talep oluştururken gönderir
public record CreateCaseRequest(
    Guid OrderItemId,
    CaseType Type,
    string Description,
    List<string> PhotoPaths,
    ReasonCategory Category = ReasonCategory.Other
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
    int PhotoCount,
    ReasonCategory Category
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
    List<NotificationDto> Notifications,
    List<ShipmentDto> Shipments,
    ReasonCategory Category,
    DateTime PurchasedAt,
    List<ItemHistoryDto> ItemHistory
);

// Simüle edilmiş kargo gönderisi
public record ShipmentDto(ShipmentDirection Direction, string TrackingNumber, ShipmentStatus Status, DateTime UpdatedAt);

// Aynı ürün için açılmış diğer talepler
public record ItemHistoryDto(Guid Id, CaseType Type, CaseStatus Status, Resolution? Resolution, DateTime CreatedAt);

// "Yeni Talep" formunda gösterilen geçerli kurallar
public record PolicyInfo(int ReturnDays, int WarrantyMonths);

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
    List<TopReason> TopReasons,
    List<TopProduct> TopProducts,
    List<CaseSummary> OverdueCases,
    int OverdueAfterDays
);

public record TopReason(string Reason, int Count);

public record TopProduct(string ProductName, int Count);
