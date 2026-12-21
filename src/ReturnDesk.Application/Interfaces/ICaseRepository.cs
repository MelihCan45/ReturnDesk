using ReturnDesk.Domain.Entities;
using ReturnDesk.Application.Dtos;
namespace ReturnDesk.Application.Interfaces;
public interface ICaseRepository
{
    Task<ReturnCase?> GetByIdAsync(Guid id);
    Task<List<CaseSummary>> GetAllSummariesAsync();
    Task<List<CaseSummary>> GetOpenCasesAsync();
    Task AddAsync(ReturnCase returnCase);
    // beforeCommit: kayıt yazıldıktan sonra, işlem onaylanmadan önce çalışır; hata fırlatırsa kayıt geri alınır
    Task UpdateAsync(ReturnCase returnCase, Action? beforeCommit = null);
    Task<DashboardStats> GetDashboardStatsAsync(int overdueAfterDays);
}
public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id);
    Task<Order?> GetByItemIdAsync(Guid itemId);
    Task<Order?> GetByItemIdForCustomerAsync(Guid itemId, string customerUserId);
    Task<List<Order>> GetByCustomerUserIdAsync(string customerUserId);
    Task AddAsync(Order order);
}
