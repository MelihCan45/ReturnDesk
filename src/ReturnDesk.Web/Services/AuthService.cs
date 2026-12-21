using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.JSInterop;
namespace ReturnDesk.Web.Services;
public sealed class AuthService
{
    private readonly HttpClient _http; private readonly IJSRuntime _js;
    public bool IsAuthenticated { get; private set; }
    public string? Email { get; private set; }
    public string[] Roles { get; private set; } = Array.Empty<string>();
    public bool IsStaff => Roles.Contains("Staff");
    public AuthService(HttpClient http, IJSRuntime js) { _http = http; _js = js; }
    public async Task InitializeAsync()
    {
        var token = await _js.InvokeAsync<string?>("localStorage.getItem", "returndesk_token");
        if (string.IsNullOrWhiteSpace(token)) return;
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try { var me = await _http.GetFromJsonAsync<MeResponse>("api/auth/me"); Email = me?.email; Roles = me?.roles ?? Array.Empty<string>(); IsAuthenticated = me != null; }
        catch { await LogoutAsync(); }
    }
    public async Task<(bool Success, string Message)> LoginAsync(string email, string password)
    {
        var response = await _http.PostAsJsonAsync("api/auth/login", new { email, password });
        if (response.StatusCode == System.Net.HttpStatusCode.Locked) return (false, "Too many failed attempts. Try again in a few minutes.");
        if (!response.IsSuccessStatusCode) return (false, "Invalid email or password.");
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        if (string.IsNullOrWhiteSpace(result?.token)) return (false, "The server did not return an access token.");
        await _js.InvokeVoidAsync("localStorage.setItem", "returndesk_token", result.token);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", result.token);
        Email = result.email; Roles = result.roles ?? Array.Empty<string>(); IsAuthenticated = true;
        return (true, "Signed in successfully.");
    }
    public async Task<(bool Success, string Message)> RegisterAsync(string email, string password, string confirmPassword)
    {
        var response = await _http.PostAsJsonAsync("api/auth/register", new { email, password, confirmPassword });
        var body = await response.Content.ReadAsStringAsync();
        if (response.IsSuccessStatusCode) return (true, "Registration successful. Please sign in.");
        try { using var doc = JsonDocument.Parse(body); return (false, doc.RootElement.TryGetProperty("message", out var m) ? m.GetString() ?? "Registration failed." : "Registration failed."); }
        catch { return (false, "Registration failed. Please check your details."); }
    }
    public async Task LogoutAsync()
    {
        await _js.InvokeVoidAsync("localStorage.removeItem", "returndesk_token");
        _http.DefaultRequestHeaders.Authorization = null; IsAuthenticated = false; Email = null; Roles = Array.Empty<string>();
    }
    private sealed record LoginResponse(string? token, string? email, string[]? roles);
    private sealed record MeResponse(string? email, string[]? roles);
}
