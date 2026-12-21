# Kullanılan Tasarım Örüntüleri

## 1. State (Davranışsal)
**Nerede:** `src/ReturnDesk.Domain/States/`, kullanan sınıf `Entities/ReturnCase.cs`

**Sorun:** Talebin her aşamasında izin verilen işlemler farklı.
Bunu `if` / `switch` ile yazmak, yeni aşama eklendikçe karmaşıklaşır.

**Çözüm:** Her aşama ayrı bir sınıf. `ReturnCase` işi mevcut durum nesnesine sorar.

| Rol | Sınıf |
|---|---|
| Context | `ReturnCase` |
| State | `CaseState` |
| ConcreteState | `SubmittedState`, `AuthorizedState`, `ReceivedState`, `ResolvedState`, `RejectedState` |

**Akış:** Submitted -> Authorized -> Received -> Resolved; Submitted -> Rejected

**Strategy'den farkı:** State'te nesne, işlemler ilerledikçe kendiliğinden değişir.
Strategy'de algoritmayı dışarıdan biri seçip verir.

## 2. Strategy (Davranışsal)
**Nerede:** `src/ReturnDesk.Domain/Policies/`, kullanan metot `Order.OpenCase`

**Sorun:** İade ve garanti talepleri farklı süre kurallarına bağlı.

**Çözüm:** Her kural ayrı bir sınıf, hepsi aynı arayüzü uygular.
`Order` hangi kuralla çalıştığını bilmeden `IsEligible` metodunu çağırır.

| Rol | Sınıf |
|---|---|
| Context | `Order` |
| Strategy | `IEligibilityPolicy` |
| ConcreteStrategy | `ReturnPolicy`, `WarrantyPolicy` |

**Faydası:** Yeni bir kural eklemek için `Order` sınıfı değişmez (Açık/Kapalı ilkesi).

## 3. Factory Method (Yaratımsal)
**Nerede:** `src/ReturnDesk.Domain/Resolutions/`

**Sorun:** Talep para iadesi, değişim veya onarımla sonuçlanabilir.
Ortak akış aynı, üretilen işlem nesnesi farklı.

**Çözüm:** `ResolutionCreator` ortak akışı yürütür, nesneyi üretme işini
`CreateAction` metoduyla alt sınıflara bırakır.

| Rol | Sınıf |
|---|---|
| Product | `IResolutionAction` |
| ConcreteProduct | `RefundAction`, `ReplacementAction`, `RepairAction` |
| Creator | `ResolutionCreator` |
| ConcreteCreator | `RefundCreator`, `ReplacementCreator`, `RepairCreator` |

**Faydası:** Yeni bir sonuç türü için yeni bir Product ve Creator eklenir, ortak akış değişmez.

## 4. Observer (Davranışsal)
**Nerede:** `src/ReturnDesk.Domain/Observers/`, yayıncı sınıf `Entities/ReturnCase.cs`

**Sorun:** Durum değişince müşteriye haber verilmeli, ama `ReturnCase`
bildirimin nasıl yapıldığını bilmemeli.

**Çözüm:** İlgilenen sınıflar `Subscribe` ile abone olur,
her durum değişikliğinde `OnStatusChanged` çağrılır.

| Rol | Sınıf |
|---|---|
| Subject | `ReturnCase` |
| Observer | `ICaseObserver` |
| ConcreteObserver | `CustomerNotifier` |

**Faydası:** E-posta, SMS veya panel güncellemesi eklemek için yeni bir sınıf yazmak yeter.

## 5. Adapter (Yapısal)
**Nerede:** `src/ReturnDesk.Infrastructure/Simulation/`

**Sorun:** Banka servisi kuruş ve metin referans ister; uygulama ise
ürün kimliği ve TL tutarla çalışır.

**Çözüm:** `FakeBankAdapter` iki tarafı birbirine çevirir.

| Rol | Sınıf |
|---|---|
| Client | `RefundService` |
| Target | `IPaymentService` |
| Adapter | `FakeBankAdapter` |
| Adaptee | `FakeBankApi` |

**Faydası:** Gerçek bankaya geçmek için yeni bir adapter yazmak yeter.
