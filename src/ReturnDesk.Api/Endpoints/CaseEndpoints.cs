using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ReturnDesk.Application.Dtos;
using ReturnDesk.Application.Interfaces;
using ReturnDesk.Application.Services;
using ReturnDesk.Domain.Rules;
namespace ReturnDesk.Api.Endpoints;
public static class CaseEndpoints
{
    public static void MapCaseEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/cases").WithTags("Cases").RequireAuthorization();
        group.MapGet("/", async (ClaimsPrincipal user, CaseService service) =>
            user.IsInRole("Staff") ? Results.Ok(await service.GetAllCasesAsync()) : Results.Forbid());
        group.MapGet("/policies", (CaseService service) => Results.Ok(service.GetPolicyInfo()));
        group.MapGet("/my-orders", async (ClaimsPrincipal user, CaseService service) =>
        {
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
            return id is null ? Results.Unauthorized() : Results.Ok(await service.GetCustomerOrderItemsAsync(id));
        }).RequireAuthorization("CustomerOnly");
        group.MapGet("/my-cases", async (ClaimsPrincipal user, CaseService service) =>
        {
            var id = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
            return id is null ? Results.Unauthorized() : Results.Ok(await service.GetCustomerCasesAsync(id));
        }).RequireAuthorization("CustomerOnly");
        group.MapGet("/open", async (ClaimsPrincipal user, CaseService service) =>
            user.IsInRole("Staff") ? Results.Ok(await service.GetOpenCasesAsync()) : Results.Forbid());
        group.MapGet("/dashboard", async (ClaimsPrincipal user, CaseService service) =>
            user.IsInRole("Staff") ? Results.Ok(await service.GetDashboardStatsAsync()) : Results.Forbid());
        group.MapGet("/{id:guid}", async (Guid id, ClaimsPrincipal user, CaseService service) =>
        {
            if (user.IsInRole("Staff")) { var staffDetail = await service.GetCaseDetailAsync(id); return staffDetail is null ? Results.NotFound() : Results.Ok(staffDetail); }
            var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
            if (customerId is null) return Results.Unauthorized();
            var detail = await service.GetCustomerCaseDetailAsync(id, customerId);
            return detail is null ? Results.NotFound() : Results.Ok(detail);
        });
        group.MapPost("/photos", async (IFormFile file, IPhotoStorage storage) =>
        {
            if (file.Length == 0) return Results.BadRequest(new { error = "No file was uploaded." });
            if (file.Length > storage.MaxBytes) return Results.BadRequest(new { error = "Photo must be 5 MB or smaller." });
            try
            {
                await using var stream = file.OpenReadStream();
                var path = await storage.SaveAsync(stream);
                return Results.Ok(new { path });
            }
            catch (PhotoValidationException ex) { return Results.BadRequest(new { error = ex.Message }); }
        }).RequireAuthorization("CustomerOnly").DisableAntiforgery(); // JWT in header, not cookies: no CSRF risk
        group.MapGet("/{id:guid}/photos/{fileName}", async (Guid id, string fileName, ClaimsPrincipal user, CaseService service, IPhotoStorage storage) =>
        {
            CaseDetail? detail;
            if (user.IsInRole("Staff")) detail = await service.GetCaseDetailAsync(id);
            else
            {
                var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
                if (customerId is null) return Results.Unauthorized();
                detail = await service.GetCustomerCaseDetailAsync(id, customerId);
            }
            // Only photos attached to a case the caller may see are served
            if (detail is null || !detail.PhotoPaths.Contains(fileName)) return Results.NotFound();
            var stream = storage.OpenRead(fileName);
            return stream is null ? Results.NotFound() : Results.File(stream, storage.ContentTypeFor(fileName));
        });
        group.MapPost("/", async (CreateCaseRequest request, ClaimsPrincipal user, CaseService service, IPhotoStorage storage) =>
        {
            var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub"); if (customerId is null) return Results.Unauthorized();
            if (request.PhotoPaths is null) request = request with { PhotoPaths = new() };
            if (request.PhotoPaths.Count > 5) return Results.BadRequest(new { error = "You can attach up to 5 photos." });
            if (request.PhotoPaths.Any(p => !storage.Exists(p))) return Results.BadRequest(new { error = "One or more photos were not uploaded correctly. Please upload them again." });
            try { var detail = await service.CreateCaseAsync(request, customerId, DateTime.Now); return Results.Created($"/api/cases/{detail.Id}", detail); }
            catch (DomainException ex) { return Results.BadRequest(new { error = ex.Message }); }
        }).RequireAuthorization("CustomerOnly");
        group.MapPost("/{id:guid}/authorize", async (Guid id, AuthorizeCaseRequest request, ClaimsPrincipal user, CaseService service) => await RunStaff(() => service.AuthorizeAsync(id, request with { Employee = StaffName(user) }, DateTime.Now))).RequireAuthorization("StaffOnly");
        group.MapPost("/{id:guid}/reject", async (Guid id, RejectCaseRequest request, ClaimsPrincipal user, CaseService service) => await RunStaff(() => service.RejectAsync(id, request with { Employee = StaffName(user) }, DateTime.Now))).RequireAuthorization("StaffOnly");
        group.MapPost("/{id:guid}/receive", async (Guid id, ReceiveCaseRequest request, ClaimsPrincipal user, CaseService service) => await RunStaff(() => service.ReceiveAsync(id, request with { Employee = StaffName(user) }, DateTime.Now))).RequireAuthorization("StaffOnly");
        group.MapPost("/{id:guid}/resolve", async (Guid id, ResolveCaseRequest request, ClaimsPrincipal user, CaseService service) => await RunStaff(() => service.ResolveAsync(id, request with { Employee = StaffName(user) }, DateTime.Now))).RequireAuthorization("StaffOnly");
        // Kargo simülasyonu: aktif gönderiyi bir adım ilerletir (etiket -> yolda -> teslim edildi)
        group.MapPost("/{id:guid}/shipment/advance", async (Guid id, CaseService service) => await RunStaff(() => service.AdvanceShipmentAsync(id, DateTime.Now))).RequireAuthorization("StaffOnly");
    }
    // Sorumlu çalışan her zaman token'dan alınır; istekte gönderilen isim dikkate alınmaz
    private static string StaffName(ClaimsPrincipal user) =>
        user.Identity?.Name ?? user.FindFirstValue(ClaimTypes.Email) ?? user.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private static async Task<IResult> RunStaff(Func<Task<ReturnDesk.Application.Dtos.CaseDetail>> action)
    { try { return Results.Ok(await action()); } catch (DomainException ex) { return Results.BadRequest(new { error = ex.Message }); } }
}
