using ReturnDesk.Application.Interfaces;
using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Resolutions;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.Application.Services;

public class RefundService
{
    private readonly IPaymentService _payments;

    public RefundService(IPaymentService payments) => _payments = payments;

    public string Refund(
        OrderItem item, ReturnCase returnCase, string employee, string reason, DateTime now, string? evidence = null)
    {
        // Para göndermeden ÖNCE tüm koşulları kontrol et
        if (returnCase.OrderItemId != item.Id || returnCase.Status != CaseStatus.Received)
            throw new DomainException("A refund cannot be issued for this case.");

        if (string.IsNullOrWhiteSpace(employee) || string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Staff member and reason are required.");

        if (!_payments.Refund(item.Id, item.PricePaid))
            throw new DomainException("Payment could not be processed.");

        return new RefundCreator().Resolve(item, returnCase, employee, reason, now, evidence);
    }
}
