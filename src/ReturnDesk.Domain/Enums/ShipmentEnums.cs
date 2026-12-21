namespace ReturnDesk.Domain.Enums;

public enum ShipmentDirection
{
    ToWarehouse,  // Müşteriden depoya
    ToCustomer    // Depodan müşteriye
}

public enum ShipmentStatus
{
    LabelCreated,  // Etiket oluşturuldu
    InTransit,     // Yolda
    Delivered      // Teslim edildi
}
