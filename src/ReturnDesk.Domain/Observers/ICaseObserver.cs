using ReturnDesk.Domain.Entities;

namespace ReturnDesk.Domain.Observers;

// OBSERVER örüntüsü: durum değişikliğinden haberdar olmak isteyenlerin arayüzü
public interface ICaseObserver
{
    void OnStatusChanged(ReturnCase returnCase, Decision decision);
}
