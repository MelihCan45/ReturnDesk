# ReturnDesk

Ürün iade ve garanti yönetim platformu (C#, .NET 9).

## Klasör yapısı
    src/ReturnDesk.Domain          Varlıklar, enum'lar, iş kuralları (bağımlılığı yok)
    src/ReturnDesk.Application     Servisler, arayüzler, DTO'lar
    src/ReturnDesk.Infrastructure  Veritabanı, fotoğraf saklama, ödeme/kargo simülasyonu
    src/ReturnDesk.Api             HTTP API
    tests/ReturnDesk.UnitTests     Birim testleri (xUnit)
    docs/                          Proje dokümanları

Bağımlılık yönü: Api -> Infrastructure -> Application -> Domain

## Çalıştırma
.NET 9 SDK gerekir.

    dotnet restore
    dotnet build
    dotnet run --project src/ReturnDesk.Api

Ardından terminalde yazan adrese `/health` ekleyip tarayıcıda açın.
