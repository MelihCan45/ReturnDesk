using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Entities;

// Talebe ait tek bir (simüle edilmiş) kargo gönderisi
public record Shipment(
    ShipmentDirection Direction,
    string TrackingNumber,
    ShipmentStatus Status,
    DateTime UpdatedAt);
