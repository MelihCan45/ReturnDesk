namespace ReturnDesk.Domain.Enums;

// Talebin nedeni: panelde "en sık nedenler" bu alana göre gruplanır
public enum ReasonCategory
{
    Defective,          // Arızalı
    DamagedInDelivery,  // Kargoda hasar görmüş
    WrongItem,          // Yanlış ürün
    NotAsDescribed,     // Açıklamaya uymuyor
    ChangedMind,        // Vazgeçti
    Other               // Diğer
}
