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
    int PhotoCount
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
    List<NotificationDto>? Notifications = null
);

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
    List<TopReason> TopReasons
);

public record TopReason(string Reason, int Count);

public enum CaseType { Return, Warranty }
public enum CaseStatus { Submitted, Authorized, Received, Resolved, Rejected }
public enum Resolution { Refund, Replacement, Repair }

public record CreateCaseRequest
{
    public Guid OrderItemId { get; set; }
    public CaseType Type { get; set; } = CaseType.Return;
    public string Description { get; set; } = "";
    public List<string> PhotoPaths { get; set; } = new();
}

public record AuthorizeCaseRequest(string Employee, string Reason, string? Evidence = null);
public record RejectCaseRequest(string Employee, string Reason, string? Evidence = null);
public record ReceiveCaseRequest(string Employee, string Condition, string? Evidence = null);
public record ResolveCaseRequest(Resolution Resolution, string Employee, string Reason, string? Evidence = null);
public record OrderItemDto(Guid Id, string ProductName, decimal PricePaid, DateTime PurchasedAt);
