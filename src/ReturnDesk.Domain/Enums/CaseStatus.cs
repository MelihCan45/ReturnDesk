namespace ReturnDesk.Domain.Enums;

public enum CaseStatus
{
    Submitted,   // Müşteri talebi oluşturdu
    Authorized,  // Personel onayladı
    Received,    // Ürün depoya ulaştı
    Resolved,    // Sonuçlandı
    Rejected     // Reddedildi
}
