namespace ReturnDesk.Infrastructure.Simulation;

// Adaptee: dışarıdan alınmış gibi davranan sahte kargo servisi.
// Gönderi yönünü harfle, durumları sayısal kodla ifade eder.
public class FakeCargoApi
{
    public const int Label = 10;
    public const int OnRoad = 20;
    public const int Done = 30;

    // serviceType: "R" = iade (depoya), "D" = teslimat (müşteriye)
    public string NewBarcode(string serviceType) =>
        $"{serviceType}{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";

    public int NextCode(int currentCode) => currentCode == Label ? OnRoad : Done;
}
