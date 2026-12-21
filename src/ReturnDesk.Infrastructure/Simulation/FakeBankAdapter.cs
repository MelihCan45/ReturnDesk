using ReturnDesk.Application.Interfaces;

namespace ReturnDesk.Infrastructure.Simulation;

// ADAPTER örüntüsü: banka servisini uygulamanın arayüzüne uyarlar
public class FakeBankAdapter : IPaymentService
{
    private readonly FakeBankApi _bank;

    public FakeBankAdapter(FakeBankApi bank) => _bank = bank;

    public bool Refund(Guid orderItemId, decimal amount) =>
        _bank.SendMoney($"IADE-{orderItemId}", (long)(amount * 100)) == 0;
}
