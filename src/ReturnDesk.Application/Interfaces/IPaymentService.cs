namespace ReturnDesk.Application.Interfaces;

// Target: uygulamanın beklediği arayüz
public interface IPaymentService
{
    bool Refund(Guid orderItemId, decimal amount);
}
