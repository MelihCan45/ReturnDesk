using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using ReturnDesk.Application;
using ReturnDesk.Application.Dtos;
using ReturnDesk.Application.Interfaces;
using ReturnDesk.Application.Services;
using ReturnDesk.Domain.Enums;
using ReturnDesk.Domain.Policies;
using ReturnDesk.Domain.Rules;
using ReturnDesk.Infrastructure.Persistence;
using ReturnDesk.Infrastructure.Simulation;

namespace ReturnDesk.UnitTests;

// Entegrasyon testleri: gerçek migration'lar ve gerçek SQLite veritabanı.
// Her çağrı yeni bir DbContext kullanır (API'deki her istek gibi).
public sealed class SqliteFlowTests : IAsyncLifetime
{
    private const string Customer = "customer-1";
    private static readonly DateTime Now = new(2026, 12, 15, 10, 0, 0);

    private readonly string _path = Path.Combine(Path.GetTempPath(), $"returndesk-{Guid.NewGuid():N}.db");
    private readonly FakeBankApi _bank = new();
    private readonly PolicyOptions _policies = new();
    private readonly Guid _itemId = Guid.NewGuid();
    private readonly Guid _secondItemId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await using var db = CreateDb();
        await db.Database.MigrateAsync();
        db.Orders.Add(new OrderRecord
        {
            Id = Guid.NewGuid(), CustomerName = "Ali", CustomerUserId = Customer, PurchasedAt = Now.AddDays(-5),
            Items =
            [
                new OrderItemRecord { Id = _itemId, ProductName = "Headphones", PricePaid = 500m },
                new OrderItemRecord { Id = _secondItemId, ProductName = "Headphones", PricePaid = 500m }
            ]
        });
        await db.SaveChangesAsync();
    }

    public Task DisposeAsync()
    {
        SqliteConnection.ClearAllPools();
        File.Delete(_path);
        return Task.CompletedTask;
    }

    private ReturnDeskDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<ReturnDeskDbContext>().UseSqlite($"Data Source={_path}").Options);

    private async Task<T> Run<T>(Func<CaseService, Task<T>> action, IPaymentService? payments = null)
    {
        await using var db = CreateDb();
        var cases = new SqliteCaseRepository(db);
        var service = new CaseService(
            cases, new SqliteOrderRepository(db),
            new RefundService(payments ?? new FakeBankAdapter(_bank), cases),
            new FakeCargoAdapter(new FakeCargoApi()), _policies);
        return await action(service);
    }

    private async Task<Guid> CreateAsync(Guid? itemId = null, ReasonCategory category = ReasonCategory.Defective, DateTime? at = null) =>
        (await Run(s => s.CreateCaseAsync(
            new CreateCaseRequest(itemId ?? _itemId, CaseType.Return, "No sound", new(), category), Customer, at ?? Now))).Id;

    private async Task<Guid> CreateReceivedAsync()
    {
        var id = await CreateAsync();
        await Run(s => s.AuthorizeAsync(id, new AuthorizeCaseRequest("staff", "In time"), Now.AddHours(1)));
        await Run(s => s.ReceiveAsync(id, new ReceiveCaseRequest("staff", "Good"), Now.AddHours(2)));
        return id;
    }

    private Task<CaseDetail> ResolveAsync(Guid id, Resolution resolution, IPaymentService? payments = null) =>
        Run(s => s.ResolveAsync(id, new ResolveCaseRequest(resolution, "staff", "Checked"), Now.AddHours(3)), payments);

    [Fact]
    public async Task Bildirimler_ve_kararlar_veritabanindan_sirali_okunur()
    {
        var id = await CreateReceivedAsync();
        await ResolveAsync(id, Resolution.Refund);

        var detail = (await Run(s => s.GetCaseDetailAsync(id)))!;

        Assert.Equal(
            new[] { CaseStatus.Authorized, CaseStatus.Received, CaseStatus.Resolved },
            detail.Decisions.Select(d => d.NewStatus));
        Assert.Contains("has been received", detail.Notifications[0].Message);
        Assert.Contains("refund of 500.00", detail.Notifications[^1].Message);
    }

    [Fact]
    public async Task Ayni_anda_gelen_iki_talepten_yalnizca_biri_kaydedilir()
    {
        // İki istek de siparişi, diğeri kaydetmeden önce okur
        await using var db1 = CreateDb();
        await using var db2 = CreateDb();
        var order1 = (await new SqliteOrderRepository(db1).GetByItemIdAsync(_itemId))!;
        var order2 = (await new SqliteOrderRepository(db2).GetByItemIdAsync(_itemId))!;
        var case1 = order1.OpenCase(_itemId, new ReturnPolicy(), "First", Now);
        var case2 = order2.OpenCase(_itemId, new ReturnPolicy(), "Second", Now);

        await new SqliteCaseRepository(db1).AddAsync(case1);

        await Assert.ThrowsAsync<DomainException>(() => new SqliteCaseRepository(db2).AddAsync(case2));
    }

    [Fact]
    public async Task Ayni_anda_verilen_iki_karardan_ikincisi_reddedilir()
    {
        var id = await CreateReceivedAsync();
        await using var db1 = CreateDb();
        await using var db2 = CreateDb();
        var repo1 = new SqliteCaseRepository(db1);
        var repo2 = new SqliteCaseRepository(db2);
        var case1 = (await repo1.GetByIdAsync(id))!;
        var case2 = (await repo2.GetByIdAsync(id))!;
        case1.Resolve(Resolution.Replacement, "a", "Replace", Now);
        case2.Resolve(Resolution.Refund, "b", "Refund", Now);
        var paid = false;

        await repo1.UpdateAsync(case1);
        await Assert.ThrowsAsync<DomainException>(() => repo2.UpdateAsync(case2, () => paid = true));

        Assert.False(paid);  // Kaybeden istek ödeme adımına ulaşamaz
        Assert.Equal(Resolution.Replacement, (await Run(s => s.GetCaseDetailAsync(id)))!.Resolution);
    }

    [Fact]
    public async Task Yeniden_baslatmadan_sonra_da_ikinci_iade_yapilamaz()
    {
        await ResolveAsync(await CreateReceivedAsync(), Resolution.Refund);

        // Run her seferinde yeni nesneler kurar: koruma bellekten değil veritabanından gelir
        await Assert.ThrowsAsync<DomainException>(() => CreateAsync());
        await using var db = CreateDb();
        Assert.Equal(1, await db.Refunds.CountAsync());
    }

    [Fact]
    public async Task Odeme_basarisiz_olursa_talep_sonuclanmaz()
    {
        var id = await CreateReceivedAsync();

        await Assert.ThrowsAsync<DomainException>(() => ResolveAsync(id, Resolution.Refund, new FailingPayments()));
        Assert.Equal(CaseStatus.Received, (await Run(s => s.GetCaseDetailAsync(id)))!.Status);

        // Sonraki deneme başarılı olabilir
        Assert.Equal(CaseStatus.Resolved, (await ResolveAsync(id, Resolution.Refund)).Status);
        Assert.Equal(1, _bank.TransferCount);
    }

    [Fact]
    public async Task Kargo_adim_adim_ilerler_ve_degisimde_musteriye_gonderi_acilir()
    {
        var id = await CreateAsync();
        await Run(s => s.AuthorizeAsync(id, new AuthorizeCaseRequest("staff", "In time"), Now));

        Assert.Equal(ShipmentStatus.InTransit, (await Run(s => s.AdvanceShipmentAsync(id, Now))).Shipments[0].Status);
        Assert.Equal(ShipmentStatus.Delivered, (await Run(s => s.AdvanceShipmentAsync(id, Now))).Shipments[0].Status);
        await Assert.ThrowsAsync<DomainException>(() => Run(s => s.AdvanceShipmentAsync(id, Now)));

        await Run(s => s.ReceiveAsync(id, new ReceiveCaseRequest("staff", "Good"), Now));
        var detail = await ResolveAsync(id, Resolution.Replacement);

        Assert.Equal(ShipmentDirection.ToCustomer, detail.Shipments[1].Direction);
    }

    [Fact]
    public async Task Teslim_alinan_urun_reddedilirse_musteriye_geri_gonderilir()
    {
        var id = await CreateReceivedAsync();

        var detail = await Run(s => s.RejectAsync(id, new RejectCaseRequest("staff", "User damage"), Now.AddHours(3)));

        Assert.Equal(CaseStatus.Rejected, detail.Status);
        Assert.Equal(ShipmentDirection.ToCustomer, detail.Shipments[^1].Direction);
    }

    [Fact]
    public async Task Iade_suresi_ayarlardan_gelir()
    {
        _policies.ReturnDays = 3;  // Ürün 5 gün önce alındı
        await Assert.ThrowsAsync<DomainException>(() => CreateAsync());

        _policies.ReturnDays = 30;
        var id = await CreateAsync();
        var detail = (await Run(s => s.GetCaseDetailAsync(id)))!;
        Assert.Equal("Return - 30 days", detail.PolicyName);
    }

    [Fact]
    public async Task Panel_geciken_talepleri_ve_nedenleri_gosterir()
    {
        _policies.ReturnDays = 100000;
        await CreateAsync(_itemId, ReasonCategory.WrongItem, DateTime.Now.AddDays(-10));
        await CreateAsync(_secondItemId, ReasonCategory.WrongItem, DateTime.Now);

        var stats = await Run(s => s.GetDashboardStatsAsync());

        Assert.Equal(2, stats.OpenCases);
        Assert.Equal(_itemId, Assert.Single(stats.OverdueCases).OrderItemId);
        Assert.Equal(new TopReason("WrongItem", 2), Assert.Single(stats.TopReasons));
        Assert.Equal(new TopProduct("Headphones", 2), Assert.Single(stats.TopProducts));
    }

    private sealed class FailingPayments : IPaymentService
    {
        public bool Refund(Guid orderItemId, decimal amount) => false;
    }
}
