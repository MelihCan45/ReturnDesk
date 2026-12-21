using System.Net.Http.Json;
using ReturnDesk.Web.Services;

namespace ReturnDesk.Web.Services;

public interface ICaseApiService
{
    Task<List<CaseSummary>> GetAllCasesAsync();
    Task<List<CaseSummary>> GetMyCasesAsync();
    Task<List<OrderItemDto>> GetMyOrdersAsync();
    Task<List<CaseSummary>> GetOpenCasesAsync();
    Task<DashboardStats?> GetDashboardStatsAsync();
    Task<CaseDetail?> GetCaseAsync(Guid id);
    Task<CaseDetail?> CreateCaseAsync(CreateCaseRequest request);
    Task<CaseDetail?> AuthorizeAsync(Guid id, AuthorizeCaseRequest request);
    Task<CaseDetail?> RejectAsync(Guid id, RejectCaseRequest request);
    Task<CaseDetail?> ReceiveAsync(Guid id, ReceiveCaseRequest request);
    Task<CaseDetail?> ResolveAsync(Guid id, ResolveCaseRequest request);
    Task<CaseDetail?> AdvanceShipmentAsync(Guid id);
    Task<PolicyInfo?> GetPoliciesAsync();
    Task<string> UploadPhotoAsync(byte[] data, string fileName, string contentType);
    Task<string?> GetPhotoDataUrlAsync(Guid caseId, string fileName);
}

public record UploadPhotoResponse(string Path);

// DTO'lar Blazor tarafında (API ile aynı yapıda)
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

public record ShipmentDto(ShipmentDirection Direction, string TrackingNumber, ShipmentStatus Status, DateTime UpdatedAt);
public record ItemHistoryDto(Guid Id, CaseType Type, CaseStatus Status, Resolution? Resolution, DateTime CreatedAt);
public record PolicyInfo(int ReturnDays, int WarrantyMonths);

public record NotificationDto(DateTime At, string Message);

public record DecisionDto(
    CaseStatus NewStatus,
    string Employee,
    string Reason,
    DateTime DecidedAt,
    string? Evidence
);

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

public enum CaseType { Return, Warranty }
public enum CaseStatus { Submitted, Authorized, Received, Resolved, Rejected }
public enum Resolution { Refund, Replacement, Repair }
public enum ReasonCategory { Defective, DamagedInDelivery, WrongItem, NotAsDescribed, ChangedMind, Other }
public enum ShipmentDirection { ToWarehouse, ToCustomer }
public enum ShipmentStatus { LabelCreated, InTransit, Delivered }

public static class DisplayText
{
    public static string Of(ReasonCategory category) => category switch
    {
        ReasonCategory.DamagedInDelivery => "Damaged in delivery",
        ReasonCategory.WrongItem => "Wrong item",
        ReasonCategory.NotAsDescribed => "Not as described",
        ReasonCategory.ChangedMind => "Changed my mind",
        _ => category.ToString()
    };

    public static string Of(ShipmentStatus status) => status switch
    {
        ShipmentStatus.LabelCreated => "Label created",
        ShipmentStatus.InTransit => "In transit",
        _ => status.ToString()
    };
}

public record CreateCaseRequest
{
    public Guid OrderItemId { get; set; }
    public CaseType Type { get; set; } = CaseType.Return;
    public string Description { get; set; } = "";
    public List<string> PhotoPaths { get; set; } = new();
    public ReasonCategory Category { get; set; } = ReasonCategory.Defective;
}

// Sorumlu çalışan gönderilmez; API onu token'dan alır
public record AuthorizeCaseRequest(string Reason, string? Evidence = null);
public record RejectCaseRequest(string Reason, string? Evidence = null);
public record ReceiveCaseRequest(string Condition, string? Evidence = null);
public record ResolveCaseRequest(Resolution Resolution, string Reason, string? Evidence = null);
public record OrderItemDto(Guid Id, string ProductName, decimal PricePaid, DateTime PurchasedAt);
