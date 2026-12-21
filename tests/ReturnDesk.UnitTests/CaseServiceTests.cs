using ReturnDesk.Application;
using ReturnDesk.Application.Dtos;
using ReturnDesk.Application.Services;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Rules;
using ReturnDesk.Infrastructure.Persistence;
using ReturnDesk.Infrastructure.Simulation;

namespace ReturnDesk.UnitTests;

// Servis katmanı: gerçek akışın (API'nin kullandığı yol) uçtan uca testi
public class CaseServiceTests
{
    // InMemoryDataStore örnek verisindeki "Wireless Kulaklık" (10 gün önce alınmış)
    private static readonly Guid HeadphonesId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static (CaseService Service, FakeBankApi Bank) CreateService()
    {
        var store = new InMemoryDataStore();
        var bank = new FakeBankApi();
        var cases = new InMemoryCaseRepository(store);
        var refunds = new RefundService(new FakeBankAdapter(bank), cases);
        var service = new CaseService(
            cases, new InMemoryOrderRepository(store), refunds,
            new FakeCargoAdapter(new FakeCargoApi()), new PolicyOptions());
        return (service, bank);
    }

    private static async Task<Guid> OpenReceivedCaseAsync(CaseService service)
    {
        var now = DateTime.Now;
        var created = await service.CreateCaseAsync(
            new CreateCaseRequest(HeadphonesId, CaseType.Return, "Ses gelmiyor", new()), now);
        await service.AuthorizeAsync(created.Id, new AuthorizeCaseRequest("Ayşe", "Süre uygun"), now);
        await service.ReceiveAsync(created.Id, new ReceiveCaseRequest("Mehmet", "Kutusu tam"), now);
        return created.Id;
    }

    [Fact]
    public async Task Musteri_baska_musterinin_siparisinden_talep_acamaz()
    {
        var (service, _) = CreateService();
        await Assert.ThrowsAsync<DomainException>(() => service.CreateCaseAsync(
            new CreateCaseRequest(HeadphonesId, CaseType.Return, "Product issue", new()),
            "another-customer", DateTime.Now));
    }

    [Fact]
    public async Task Para_iadesi_secilince_odeme_gercekten_yapilir()
    {
        var (service, bank) = CreateService();
        var caseId = await OpenReceivedCaseAsync(service);

        var detail = await service.ResolveAsync(
            caseId, new ResolveCaseRequest(Resolution.Refund, "Ayşe", "Arıza doğrulandı"), DateTime.Now);

        Assert.Equal(CaseStatus.Resolved, detail.Status);
        Assert.Equal(Resolution.Refund, detail.Resolution);
        Assert.Equal(1, bank.TransferCount);
    }

    [Fact]
    public async Task Degisimde_odeme_yapilmaz()
    {
        var (service, bank) = CreateService();
        var caseId = await OpenReceivedCaseAsync(service);

        await service.ResolveAsync(
            caseId, new ResolveCaseRequest(Resolution.Replacement, "Ayşe", "Yenisi gönderilecek"), DateTime.Now);

        Assert.Equal(0, bank.TransferCount);
    }

    [Fact]
    public async Task Teslim_alinmadan_para_iadesi_yapilamaz_ve_odeme_cikmaz()
    {
        var (service, bank) = CreateService();
        var now = DateTime.Now;
        var created = await service.CreateCaseAsync(
            new CreateCaseRequest(HeadphonesId, CaseType.Return, "Ses gelmiyor", new()), now);
        await service.AuthorizeAsync(created.Id, new AuthorizeCaseRequest("Ayşe", "Süre uygun"), now);

        await Assert.ThrowsAsync<DomainException>(() => service.ResolveAsync(
            created.Id, new ResolveCaseRequest(Resolution.Refund, "Ayşe", "Acele"), now));

        Assert.Equal(0, bank.TransferCount);
    }

    [Fact]
    public async Task Kanit_karar_gecmisinde_gorunur()
    {
        var (service, _) = CreateService();
        var now = DateTime.Now;
        var created = await service.CreateCaseAsync(
            new CreateCaseRequest(HeadphonesId, CaseType.Return, "Ses gelmiyor", new()), now);

        var detail = await service.AuthorizeAsync(
            created.Id, new AuthorizeCaseRequest("Ayşe", "Süre uygun", "Fatura no: 12345"), now);

        Assert.Equal("Fatura no: 12345", detail.Decisions.Single().Evidence);
    }

    [Fact]
    public async Task Musteri_bildirimleri_talep_detayinda_gorunur()
    {
        var (service, _) = CreateService();
        var now = DateTime.Now;
        var created = await service.CreateCaseAsync(
            new CreateCaseRequest(HeadphonesId, CaseType.Return, "Ses gelmiyor", new()), now);

        // Talep alındı bildirimi hemen oluşur
        Assert.Single(created.Notifications);

        var detail = await service.AuthorizeAsync(
            created.Id, new AuthorizeCaseRequest("Ayşe", "Süre uygun"), now);

        // Onaylanınca durum ve iade kargosu bildirimi eklenir
        Assert.Equal(3, detail.Notifications.Count);
        Assert.Contains("Authorized", detail.Notifications[1].Message);
        Assert.Contains("tracking number", detail.Notifications[2].Message);
    }
}
