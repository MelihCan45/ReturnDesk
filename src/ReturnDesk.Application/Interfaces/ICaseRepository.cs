using ReturnDesk.Domain.Entities;
using ReturnDesk.Application.Dtos;

namespace ReturnDesk.Application.Interfaces;

public interface ICaseRepository
{
    Task<ReturnCase?> GetByIdAsync(Guid id);
    Task<List<CaseSummary>> GetAllSummariesAsync();
    Task<List<CaseSummary>> GetOpenCasesAsync();
    Task AddAsync(ReturnCase returnCase);
    Task UpdateAsync(ReturnCase returnCase);
    Task<DashboardStats> GetDashboardStatsAsync();
}

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id);
    Task<Order?> GetByItemIdAsync(Guid itemId);
    Task AddAsync(Order order);
}