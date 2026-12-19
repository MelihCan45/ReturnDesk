using System.Net.Http.Json;
using System.Text.Json;
using ReturnDesk.Web.Services;

namespace ReturnDesk.Web.Services;

// API'nin döndürdüğü iş kuralı hatası (ör. "Süre dolmuş", "Ödeme yapılamadı")
public class ApiException : Exception
{
    public ApiException(string message) : base(message) { }
}

public class CaseApiService : ICaseApiService
{
    private readonly HttpClient _http;

    public CaseApiService(HttpClient http) => _http = http;

    public async Task<List<CaseSummary>> GetAllCasesAsync()
    {
        var result = await GetAsync<List<CaseSummary>>("api/cases");
        return result ?? new();
    }

    public async Task<List<CaseSummary>> GetMyCasesAsync()
    {
        var result = await GetAsync<List<CaseSummary>>("api/cases/my-cases");
        return result ?? new();
    }

    public async Task<List<OrderItemDto>> GetMyOrdersAsync()
    {
        var result = await GetAsync<List<OrderItemDto>>("api/cases/my-orders");
        return result ?? new();
    }

    public async Task<List<CaseSummary>> GetOpenCasesAsync()
    {
        var result = await GetAsync<List<CaseSummary>>("api/cases/open");
        return result ?? new();
    }

    public async Task<DashboardStats?> GetDashboardStatsAsync()
    {
        return await GetAsync<DashboardStats>("api/cases/dashboard");
    }

    public async Task<CaseDetail?> GetCaseAsync(Guid id)
    {
        return await GetAsync<CaseDetail>($"api/cases/{id}");
    }

    public Task<CaseDetail?> CreateCaseAsync(CreateCaseRequest request) =>
        PostAsync("api/cases", request);

    public Task<CaseDetail?> AuthorizeAsync(Guid id, AuthorizeCaseRequest request) =>
        PostAsync($"api/cases/{id}/authorize", request);

    public Task<CaseDetail?> RejectAsync(Guid id, RejectCaseRequest request) =>
        PostAsync($"api/cases/{id}/reject", request);

    public Task<CaseDetail?> ReceiveAsync(Guid id, ReceiveCaseRequest request) =>
        PostAsync($"api/cases/{id}/receive", request);

    public Task<CaseDetail?> ResolveAsync(Guid id, ResolveCaseRequest request) =>
        PostAsync($"api/cases/{id}/resolve", request);

    private async Task<T?> GetAsync<T>(string url)
    {
        var response = await _http.GetAsync(url);
        if (response.IsSuccessStatusCode)
            return await response.Content.ReadFromJsonAsync<T>();

        throw new ApiException(response.StatusCode switch
        {
            System.Net.HttpStatusCode.Unauthorized => "Your session has expired. Please sign in again.",
            System.Net.HttpStatusCode.Forbidden => "You do not have permission to view this page.",
            System.Net.HttpStatusCode.NotFound => "The requested record was not found.",
            _ => await ReadErrorAsync(response)
        });
    }

    // Başarısız olursa API'nin yazdığı hata mesajıyla ApiException fırlatır
    private async Task<CaseDetail?> PostAsync<TRequest>(string url, TRequest request)
    {
        var response = await _http.PostAsJsonAsync(url, request);
        if (response.IsSuccessStatusCode)
            return await response.Content.ReadFromJsonAsync<CaseDetail>();

        throw new ApiException(await ReadErrorAsync(response));
    }

    private static async Task<string> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            var body = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object &&
                doc.RootElement.TryGetProperty("error", out var error) &&
                error.ValueKind == JsonValueKind.String &&
                !string.IsNullOrWhiteSpace(error.GetString()))
            {
                return error.GetString()!;
            }
        }
        catch (JsonException)
        {
            // Gövde JSON değilse aşağıdaki genel mesaja düşülür
        }

        return $"The operation failed (HTTP {(int)response.StatusCode}).";
    }
}
