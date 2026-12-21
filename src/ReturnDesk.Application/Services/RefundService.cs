using ReturnDesk.Application.Interfaces;
using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Resolutions;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.Application.Services;

public class RefundService
{
    private readonly IPaymentService _payments;
    private readonly ICaseRepository _cases;

    public RefundService(IPaymentService payments, ICaseRepository cases)
    {
        _payments = payments;
        _cases = cases;
    }

    public async Task RefundAsync(
        OrderItem item, ReturnCase returnCase, string employee, string reason, DateTime now, string? evidence = null)
    {
        // Para göndermeden ÖNCE tüm koşulları kontrol et
        if (returnCase.OrderItemId != item.Id || returnCase.Status != CaseStatus.Received)
            throw new DomainException("A refund cannot be issued for this case.");

        new RefundCreator().Resolve(item, returnCase, employee, reason, now, evidence);

        // Önce kayıt kilitlenir, sonra ödeme yapılır, en son işlem onaylanır.
        // Aynı anda gelen ikinci istek kayıt adımında durur ve ödemeye ulaşamaz.
        // Ödeme başarısız olursa kayıt da geri alınır.
        await _cases.UpdateAsync(returnCase, beforeCommit: () =>
        {
            if (!_payments.Refund(item.Id, item.PricePaid))
                throw new DomainException("Payment could not be processed.");
        });
    }
}
