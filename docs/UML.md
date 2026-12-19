# ReturnDesk UML Diagrams

The diagrams below describe the recovered implementation and should be reviewed by the team before the final report.

## Use-case diagram

```mermaid
flowchart LR
  Customer([Customer])
  Staff([Staff])
  Register([Register / Sign in])
  Browse([View own orders and cases])
  Create([Submit return or warranty request])
  Track([Track case status and history])
  Review([Review case eligibility])
  Authorize([Authorize or reject request])
  Receive([Record warehouse receipt and condition])
  Resolve([Resolve: refund, replacement, repair])
  Dashboard([View operational dashboard])
  Customer --> Register
  Customer --> Browse
  Customer --> Create
  Customer --> Track
  Staff --> Register
  Staff --> Review
  Staff --> Authorize
  Staff --> Receive
  Staff --> Resolve
  Staff --> Dashboard
```

## Class diagram

```mermaid
classDiagram
  class Order { +Guid Id; +string CustomerName; +OpenCase(itemId, policy, description, now) ReturnCase }
  class OrderItem { +Guid Id; +string ProductName; +decimal PricePaid; +bool IsRefunded; +OpenCase(...) ReturnCase }
  class ReturnCase { +Guid Id; +CaseStatus Status; +Resolution Resolution; +Authorize(...); +Reject(...); +MarkReceived(...); +Resolve(...) }
  class IEligibilityPolicy { <<interface>> +bool IsEligible(purchasedAt, now); +string Name }
  class ReturnPolicy
  class WarrantyPolicy
  class CaseState { <<abstract>> +Authorize(); +Reject(); +Receive(); +Resolve() }
  class SubmittedState
  class AuthorizedState
  class ReceivedState
  class ResolvedState
  class RejectedState
  class ResolutionCreator { <<abstract>> +Resolve(...) }
  class RefundCreator
  class ReplacementCreator
  class RepairCreator
  class ICaseObserver { <<interface>> +OnStatusChanged(...) }
  class CustomerNotifier
  class CaseService
  class ICaseRepository { <<interface>> }
  class IOrderRepository { <<interface>> }
  class IPhotoStorage { <<interface>> +long MaxBytes; +SaveAsync(stream) string; +Exists(name) bool; +OpenRead(name) Stream; +ContentTypeFor(name) string }
  class LocalPhotoStorage { -string _root; +SaveAsync(stream) string }
  class CaseEndpoints { <<API>> }
  Order "1" o-- "1..*" OrderItem
  OrderItem "1" o-- "0..*" ReturnCase
  IEligibilityPolicy <|.. ReturnPolicy
  IEligibilityPolicy <|.. WarrantyPolicy
  CaseState <|-- SubmittedState
  CaseState <|-- AuthorizedState
  CaseState <|-- ReceivedState
  CaseState <|-- ResolvedState
  CaseState <|-- RejectedState
  ResolutionCreator <|-- RefundCreator
  ResolutionCreator <|-- ReplacementCreator
  ResolutionCreator <|-- RepairCreator
  ICaseObserver <|.. CustomerNotifier
  ReturnCase --> CaseState
  ReturnCase --> ICaseObserver
  CaseService --> ICaseRepository
  CaseService --> IOrderRepository
  IPhotoStorage <|.. LocalPhotoStorage
  CaseEndpoints --> CaseService
  CaseEndpoints --> IPhotoStorage
```

## Sequence diagram — customer request and staff resolution

```mermaid
sequenceDiagram
  actor Customer
  participant Web as Blazor Web
  participant API as ReturnDesk API
  participant Service as CaseService
  participant Policy as Eligibility Strategy
  participant DB as SQLite
  actor Staff
  participant Storage as IPhotoStorage
  Customer->>Web: Sign in and submit request
  Web->>API: POST /api/cases/photos (each photo)
  API->>Storage: SaveAsync(stream) — size and JPEG/PNG signature check
  Storage-->>API: Random file name
  API-->>Web: Photo name
  Web->>API: POST /api/cases (Bearer JWT, photo names)
  API->>Storage: Exists(name) for every photo
  API->>API: Validate Customer role and ownership
  API->>Service: CreateCaseAsync(request, customerId)
  Service->>DB: Load owned order item
  Service->>Policy: Check return / warranty eligibility
  Policy-->>Service: Eligible / not eligible
  Service->>DB: Save case and photo references
  API-->>Web: 201 Created + case detail
  Staff->>Web: Review case
  Web->>API: POST authorize / reject (Staff JWT)
  API->>Service: Apply state transition
  Service->>DB: Persist decision and status
  Staff->>Web: Record receipt and choose resolution
  Web->>API: POST receive, then POST resolve
  API->>Service: Resolve case
  Service->>DB: Persist outcome (refund uses simulated bank adapter)
  API-->>Web: Updated case detail
  Web-->>Customer: Display updated status and history
```
