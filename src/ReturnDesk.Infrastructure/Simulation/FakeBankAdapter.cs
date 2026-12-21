using ReturnDesk.Application.Interfaces;

namespace ReturnDesk.Infrastructure.Simulation;

// ADAPTER örüntüsü: banka servisini uygulamanın arayüzüne uyarlar
public class FakeBankAdapter : IPaymentService
{
    private readonly FakeBankApi _bank;

    public FakeBankAdapter(FakeBankApi bank) => _bank = bank;

    // Referans ürün kimliğidir; banka aynı referansa ikinci kez para göndermez.
    // 1 kodu "para zaten gönderilmiş" demektir: ödeme yapılıp kayıt yarım kaldıysa tekrar deneme başarılı sayılır.
    public bool Refund(Guid orderItemId, decimal amount) =>
        _bank.SendMoney($"IADE-{orderItemId}", (long)(amount * 100)) is 0 or 1;
}
