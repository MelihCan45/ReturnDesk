using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using ReturnDesk.Application.Dtos;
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
        group.MapPost("/", async (CreateCaseRequest request, ClaimsPrincipal user, CaseService service) =>
        {
            var customerId = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub"); if (customerId is null) return Results.Unauthorized();
            try { var detail = await service.CreateCaseAsync(request, customerId, DateTime.Now); return Results.Created($"/api/cases/{detail.Id}", detail); }
            catch (DomainException ex) { return Results.BadRequest(new { error = ex.Message }); }
        }).RequireAuthorization("CustomerOnly");
        group.MapPost("/{id:guid}/authorize", async (Guid id, AuthorizeCaseRequest request, ClaimsPrincipal user, CaseService service) => await RunStaff(() => service.AuthorizeAsync(id, request with { Employee = user.Identity?.Name ?? request.Employee }, DateTime.Now))).RequireAuthorization("StaffOnly");
        group.MapPost("/{id:guid}/reject", async (Guid id, RejectCaseRequest request, ClaimsPrincipal user, CaseService service) => await RunStaff(() => service.RejectAsync(id, request with { Employee = user.Identity?.Name ?? request.Employee }, DateTime.Now))).RequireAuthorization("StaffOnly");
        group.MapPost("/{id:guid}/receive", async (Guid id, ReceiveCaseRequest request, ClaimsPrincipal user, CaseService service) => await RunStaff(() => service.ReceiveAsync(id, request with { Employee = user.Identity?.Name ?? request.Employee }, DateTime.Now))).RequireAuthorization("StaffOnly");
        group.MapPost("/{id:guid}/resolve", async (Guid id, ResolveCaseRequest request, ClaimsPrincipal user, CaseService service) => await RunStaff(() => service.ResolveAsync(id, request with { Employee = user.Identity?.Name ?? request.Employee }, DateTime.Now))).RequireAuthorization("StaffOnly");
    }
    private static async Task<IResult> RunStaff(Func<Task<ReturnDesk.Application.Dtos.CaseDetail>> action)
    { try { return Results.Ok(await action()); } catch (DomainException ex) { return Results.BadRequest(new { error = ex.Message }); } }
}
