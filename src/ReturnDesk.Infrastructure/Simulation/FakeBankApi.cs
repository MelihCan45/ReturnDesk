namespace ReturnDesk.Infrastructure.Simulation;

// Adaptee: dışarıdan alınmış gibi davranan sahte banka servisi.
// Tutarı kuruş olarak, referansı metin olarak ister.
public class FakeBankApi
{
    private readonly HashSet<string> _references = new();

    public int TransferCount => _references.Count;

    // 0 = başarılı, 1 = bu referansla zaten ödeme yapılmış
    public int SendMoney(string reference, long amountInKurus)
    {
        lock (_references)
            return _references.Add(reference) ? 0 : 1;
    }
}
