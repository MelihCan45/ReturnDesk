using ReturnDesk.Application.Interfaces;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Infrastructure.Simulation;

// ADAPTER örüntüsü: kargo servisini uygulamanın arayüzüne uyarlar
public class FakeCargoAdapter : IShippingService
{
    private readonly FakeCargoApi _cargo;

    public FakeCargoAdapter(FakeCargoApi cargo) => _cargo = cargo;

    public string CreateShipment(ShipmentDirection direction) =>
        _cargo.NewBarcode(direction == ShipmentDirection.ToWarehouse ? "R" : "D");

    public ShipmentStatus GetNextStatus(ShipmentStatus current)
    {
        var code = current switch
        {
            ShipmentStatus.LabelCreated => FakeCargoApi.Label,
            ShipmentStatus.InTransit => FakeCargoApi.OnRoad,
            _ => FakeCargoApi.Done
        };

        return _cargo.NextCode(code) switch
        {
            FakeCargoApi.Label => ShipmentStatus.LabelCreated,
            FakeCargoApi.OnRoad => ShipmentStatus.InTransit,
            _ => ShipmentStatus.Delivered
        };
    }
}
