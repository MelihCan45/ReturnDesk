# ReturnDesk: Proje Özeti

Tek bir online satıcı ve tek bir ürün kategorisi için iade ve garanti yönetimi.
Ödeme ve kargo güncellemeleri simüle edilir.

## Akış
1. Müşteri satın aldığı ürünü seçer, sorunu yazar, fotoğraf yükler.
2. Sistem satın alma kaydını ve iade/garanti politikasını kontrol eder.
3. Personel iadeyi onaylar, ürünün teslim alındığını ve durumunu kaydeder.
4. Sonuç seçilir: para iadesi, değişim veya onarım.
5. Müşteri durum güncellemelerini alır; her karar gerekçesi, sorumlusu ve kanıtıyla saklanır.

## Temel kurallar (tasarım önerisi)
- Talep ve iade, sipariş bazında değil satın alınan her adet bazında takip edilir.
- Bir adet için aynı anda yalnızca bir açık talep olabilir.
- Toplam para iadesi ödenen tutarı geçemez; tekrarlanan istek ikinci kez ödeme yapmaz.
- Her karar, kullanılan politika sürümünü saklar.
- İade ve garanti kuralları ayrı ayrı yapılandırılır.

## Yönetici paneli
Açık talepler, işlem süreleri, sık iade nedenleri.
