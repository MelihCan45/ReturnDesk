using ReturnDesk.Application.Dtos;
using ReturnDesk.Application.Services;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.Api.Endpoints;

public static class CaseEndpoints
{
    public static void MapCaseEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/api/cases").WithTags("Cases");

        // Tüm talepleri listele
        group.MapGet("/", async (CaseService service) =>
        {
            var cases = await service.GetAllCasesAsync();
            return Results.Ok(cases);
        });

        // Açık talepleri listele (dashboard için)
        group.MapGet("/open", async (CaseService service) =>
        {
            var cases = await service.GetOpenCasesAsync();
            return Results.Ok(cases);
        });

        // Dashboard istatistikleri
        group.MapGet("/dashboard", async (CaseService service) =>
        {
            var stats = await service.GetDashboardStatsAsync();
            return Results.Ok(stats);
        });

        // Talep detayı
        group.MapGet("/{id:guid}", async (Guid id, CaseService service) =>
        {
            var detail = await service.GetCaseDetailAsync(id);
            return detail is null ? Results.NotFound() : Results.Ok(detail);
        });

        // Yeni talep oluştur (müşteri)
        group.MapPost("/", async (CreateCaseRequest request, CaseService service) =>
        {
            try
            {
                var detail = await service.CreateCaseAsync(request, DateTime.Now);
                return Results.Created($"/api/cases/{detail.Id}", detail);
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        // Personel onaylar
        group.MapPost("/{id:guid}/authorize", async (Guid id, AuthorizeCaseRequest request, CaseService service) =>
        {
            try
            {
                var detail = await service.AuthorizeAsync(id, request, DateTime.Now);
                return Results.Ok(detail);
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        // Personel reddeder
        group.MapPost("/{id:guid}/reject", async (Guid id, RejectCaseRequest request, CaseService service) =>
        {
            try
            {
                var detail = await service.RejectAsync(id, request, DateTime.Now);
                return Results.Ok(detail);
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        // Depo ürünü alır
        group.MapPost("/{id:guid}/receive", async (Guid id, ReceiveCaseRequest request, CaseService service) =>
        {
            try
            {
                var detail = await service.ReceiveAsync(id, request, DateTime.Now);
                return Results.Ok(detail);
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        // Sonuçlandırma (para iadesi/değişim/onarım)
        group.MapPost("/{id:guid}/resolve", async (Guid id, ResolveCaseRequest request, CaseService service) =>
        {
            try
            {
                var detail = await service.ResolveAsync(id, request, DateTime.Now);
                return Results.Ok(detail);
            }
            catch (DomainException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });
    }
}