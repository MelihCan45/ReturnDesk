using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Observers;
using ReturnDesk.Domain.Policies;
using ReturnDesk.Domain.Resolutions;
using ReturnDesk.Domain.Rules;

namespace ReturnDesk.UnitTests;

public class ReturnCaseTests
{
    private static readonly DateTime Now = new(2026, 12, 15);

    private static Order CreateOrder(int quantity = 1)
    {
        var order = new Order("Ali", Now.AddDays(-3));
        order.AddItem("Kulaklık", 500m, quantity);
        return order;
    }

    private static ReturnCase Open(Order order, IEligibilityPolicy policy, string description, int item = 0) =>
        order.OpenCase(order.Items[item].Id, policy, description, Now);

    [Fact]
    public void Ayni_urune_ikinci_acik_talep_acilamaz()
    {
        var order = CreateOrder();
        Open(order, new ReturnPolicy(), "Ses gelmiyor");

        Assert.Throws<DomainException>(() => Open(order, new ReturnPolicy(), "Tekrar"));
    }

    [Fact]
    public void Parasi_iade_edilen_urune_yeni_talep_acilamaz()
    {
        var order = CreateOrder();
        var returnCase = Open(order, new ReturnPolicy(), "Ses gelmiyor");
        returnCase.Authorize("Ayşe", "Süre uygun", Now);
        returnCase.MarkReceived("Mehmet", "Kutusu tam", Now);
        returnCase.Resolve(Resolution.Refund, "Ayşe", "Arıza doğrulandı", Now);

        Assert.Throws<DomainException>(() => Open(order, new WarrantyPolicy(), "Tekrar"));
    }

    [Fact]
    public void Kismi_iadede_diger_adet_etkilenmez()
    {
        var order = CreateOrder(quantity: 2);
        Open(order, new ReturnPolicy(), "Ses gelmiyor");

        var second = Open(order, new ReturnPolicy(), "Kırık geldi", item: 1);

        Assert.Equal(CaseStatus.Submitted, second.Status);
    }

    [Fact]
    public void Onaylanmadan_sonuclandirilamaz()
    {
        var returnCase = Open(CreateOrder(), new ReturnPolicy(), "Ses gelmiyor");

        Assert.Throws<DomainException>(() =>
            returnCase.Resolve(Resolution.Refund, "Ayşe", "Acele", Now));
    }

    [Fact]
    public void Reddedilen_talepten_sonra_yeni_talep_acilabilir()
    {
        var order = CreateOrder();
        Open(order, new ReturnPolicy(), "Ses gelmiyor").Reject("Ayşe", "Eksik bilgi", Now);

        var second = Open(order, new ReturnPolicy(), "Fotoğraflı tekrar");

        Assert.Equal(CaseStatus.Submitted, second.Status);
    }

    [Fact]
    public void Iade_suresi_dolunca_iade_talebi_acilamaz()
    {
        var order = CreateOrder();
        var later = Now.AddDays(20);

        Assert.Throws<DomainException>(() =>
            order.OpenCase(order.Items[0].Id, new ReturnPolicy(), "Geç kaldım", later));
    }

    [Fact]
    public void Iade_suresi_dolsa_da_garanti_talebi_acilabilir()
    {
        var order = CreateOrder();

        var warranty = order.OpenCase(order.Items[0].Id, new WarrantyPolicy(), "Bozuldu", Now.AddDays(20));

        Assert.Equal(CaseType.Warranty, warranty.Type);
    }

    [Fact]
    public void Para_iadesi_secilince_talep_refund_olarak_sonuclanir()
    {
        var order = CreateOrder();
        var returnCase = Open(order, new ReturnPolicy(), "Ses gelmiyor");
        returnCase.Authorize("Ayşe", "Süre uygun", Now);
        returnCase.MarkReceived("Mehmet", "Kutusu tam", Now);

        new RefundCreator().Resolve(order.Items[0], returnCase, "Ayşe", "Arıza doğrulandı", Now);

        Assert.Equal(Resolution.Refund, returnCase.Resolution);
    }

    [Fact]
    public void Teslim_alinmayan_urun_icin_degisim_yapilamaz()
    {
        var order = CreateOrder();
        var returnCase = Open(order, new ReturnPolicy(), "Ses gelmiyor");

        Assert.Throws<DomainException>(() =>
            new ReplacementCreator().Resolve(order.Items[0], returnCase, "Ayşe", "Acele", Now));
    }

    [Fact]
    public void Durum_degisince_musteriye_bildirim_gider()
    {
        var returnCase = Open(CreateOrder(), new ReturnPolicy(), "Ses gelmiyor");
        var notifier = new CustomerNotifier();
        returnCase.Subscribe(notifier);

        returnCase.Authorize("Ayşe", "Süre uygun", Now);

        Assert.Single(notifier.Messages);
    }

    [Fact]
    public void Karar_kaniti_kaydedilir()
    {
        var returnCase = Open(CreateOrder(), new ReturnPolicy(), "Ses gelmiyor");

        returnCase.Authorize("Ayşe", "Süre uygun", Now, "Kargo takip no: TR123");

        Assert.Equal("Kargo takip no: TR123", returnCase.Decisions[0].Evidence);
    }

    [Fact]
    public void Bos_kanit_null_olarak_saklanir()
    {
        var returnCase = Open(CreateOrder(), new ReturnPolicy(), "Ses gelmiyor");

        returnCase.Authorize("Ayşe", "Süre uygun", Now, "   ");

        Assert.Null(returnCase.Decisions[0].Evidence);
    }

    [Fact]
    public void Abonelikten_cikan_bildirim_almaz()
    {
        var returnCase = Open(CreateOrder(), new ReturnPolicy(), "Ses gelmiyor");
        var notifier = new CustomerNotifier();
        returnCase.Subscribe(notifier);
        returnCase.Unsubscribe(notifier);

        returnCase.Authorize("Ayşe", "Süre uygun", Now);

        Assert.Empty(notifier.Messages);
    }
}
