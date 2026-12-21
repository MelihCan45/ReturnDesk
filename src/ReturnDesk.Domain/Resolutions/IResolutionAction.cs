using ReturnDesk.Domain.Entities;
using ReturnDesk.Domain.Enums;

namespace ReturnDesk.Domain.Resolutions;

// Product: üretilen işlem nesnelerinin ortak arayüzü
public interface IResolutionAction
{
    Resolution Type { get; }
    string Describe(OrderItem item);   // Müşteriye gönderilecek mesaj
    bool ShipsToCustomer { get; }      // Müşteriye kargo çıkacak mı?
}
