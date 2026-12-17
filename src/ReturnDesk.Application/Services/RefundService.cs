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
            throw new DomainException("Bu talep için para iadesi yapılamaz.");

        if (string.IsNullOrWhiteSpace(employee) || string.IsNullOrWhiteSpace(reason))
            throw new DomainException("Personel ve gerekçe zorunludur.");

        if (!_payments.Refund(item.Id, item.PricePaid))
            throw new DomainException("Ödeme yapılamadı.");

        return new RefundCreator().Resolve(item, returnCase, employee, reason, now, evidence);
    }
}