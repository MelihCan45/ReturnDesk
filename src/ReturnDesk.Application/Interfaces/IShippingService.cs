using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Application.Interfaces;

// Target: uygulamanın beklediği kargo arayüzü
public interface IShippingService
{
    // Yeni gönderi açar, takip numarasını döndürür
    string CreateShipment(ShipmentDirection direction);

    // Gönderinin bir sonraki (simüle edilmiş) durumunu döndürür
    ShipmentStatus GetNextStatus(ShipmentStatus current);
}
