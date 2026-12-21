using ReturnDesk.Application.Services;
using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Policies;
using ReturnDesk.Infrastructure.Simulation;

namespace ReturnDesk.UnitTests;

public class PaymentTests
{
    private static readonly DateTime Now = new(2026, 12, 15);

    [Fact]
    public void Ayni_urune_ikinci_kez_odeme_yapilmaz()
    {
        var bank = new FakeBankApi();
        var payments = new FakeBankAdapter(bank);
        var itemId = Guid.NewGuid();

        payments.Refund(itemId, 500m);
        payments.Refund(itemId, 500m);

        Assert.Equal(1, bank.TransferCount);
    }

    [Fact]
    public void Para_iadesi_odemeyi_yapip_talebi_sonuclandirir()
    {
        var bank = new FakeBankApi();
        var service = new RefundService(new FakeBankAdapter(bank));
        var order = new Order("Ali", Now.AddDays(-3));
        order.AddItem("Kulaklık", 500m);
        var item = order.Items[0];
        var returnCase = order.OpenCase(item.Id, new ReturnPolicy(), "Ses gelmiyor", Now);
        returnCase.Authorize("Ayşe", "Süre uygun", Now);
        returnCase.MarkReceived("Mehmet", "Kutusu tam", Now);

        service.Refund(item, returnCase, "Ayşe", "Arıza doğrulandı", Now);

        Assert.Equal(CaseStatus.Resolved, returnCase.Status);
        Assert.Equal(1, bank.TransferCount);
    }
}
