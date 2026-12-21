namespace ReturnDesk.Application.Interfaces;

// Target: uygulamanın beklediği arayüz
public interface IPaymentService
{
    // true: para gönderildi (veya bu ürün için daha önce gönderilmişti)
    bool Refund(Guid orderItemId, decimal amount);
}
