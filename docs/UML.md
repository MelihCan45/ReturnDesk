# UML Diagrams

These diagrams describe the current code. GitHub displays them directly.

**Contents:** [Use cases](#use-case-diagram) · [Domain classes](#class-diagram-domain) · [Application classes](#class-diagram-application-and-infrastructure) · [States](#state-diagram) · [Customer sequence](#sequence-diagram-customer-request) · [Staff sequence](#sequence-diagram-staff-decision-and-refund) · [Database](#entity-relationship-diagram)

## Use-case diagram

```mermaid
flowchart LR
  Customer((Customer))
  Staff((Staff))
  subgraph ReturnDesk
    Register([Register])
    SignIn([Sign in])
    Browse([View own orders])
    Create([Submit return or warranty request])
    Track([Track status, shipments and notifications])
    Review([Review case and item history])
    Authorize([Authorize or reject request])
    Deliver([Simulate delivery update])
    Receive([Record receipt and condition])
    Resolve([Resolve: refund, replacement or repair])
    SendBack([Reject after inspection and send back])
    Dashboard([View dashboard])
  end
  Customer --- Register
  Customer --- SignIn
  Customer --- Browse
  Customer --- Create
  Customer --- Track
  SignIn --- Staff
  Review --- Staff
  Authorize --- Staff
  Deliver --- Staff
  Receive --- Staff
  Resolve --- Staff
  SendBack --- Staff
  Dashboard --- Staff
```

## Class diagram: domain

```mermaid
classDiagram
  class Order {
    +Guid Id
    +string CustomerName
    +DateTime PurchasedAt
    +OpenCase(itemId, policy, description, now, category) ReturnCase
  }
  class OrderItem {
    +Guid Id
    +string ProductName
    +decimal PricePaid
    +bool IsRefunded
  }
  class ReturnCase {
    +Guid Id
    +CaseType Type
    +ReasonCategory Category
    +CaseStatus Status
    +Resolution Resolution
    +int Version
    +Authorize(...)
    +Reject(...)
    +MarkReceived(...)
    +Resolve(...)
    +AddShipment(...)
    +Subscribe(observer)
  }
  class Decision {
    +CaseStatus NewStatus
    +string Employee
    +string Reason
    +DateTime DecidedAt
    +string Evidence
  }
  class Shipment {
    +ShipmentDirection Direction
    +string TrackingNumber
    +ShipmentStatus Status
  }
  class IEligibilityPolicy {
    <<interface>>
    +string Name
    +IsEligible(purchasedAt, now) bool
  }
  class CaseState {
    <<abstract>>
    +Authorize() CaseState
    +Reject() CaseState
    +Receive() CaseState
    +Resolve() CaseState
  }
  class ICaseObserver {
    <<interface>>
    +OnStatusChanged(case, decision)
    +OnAnnouncement(case, message, at)
  }
  Order "1" *-- "1..*" OrderItem
  OrderItem "1" *-- "0..*" ReturnCase
  ReturnCase "1" *-- "0..*" Decision
  ReturnCase "1" *-- "0..*" Shipment
  Order ..> IEligibilityPolicy
  IEligibilityPolicy <|.. ReturnPolicy
  IEligibilityPolicy <|.. WarrantyPolicy
  ReturnCase --> CaseState
  CaseState <|-- SubmittedState
  CaseState <|-- AuthorizedState
  CaseState <|-- ReceivedState
  CaseState <|-- ResolvedState
  CaseState <|-- RejectedState
  ReturnCase --> ICaseObserver
  ICaseObserver <|.. CustomerNotifier
```

## Class diagram: application and infrastructure

```mermaid
classDiagram
  class CaseEndpoints {
    <<API>>
  }
  class CaseService {
    +CreateCaseAsync(...)
    +AuthorizeAsync(...)
    +RejectAsync(...)
    +ReceiveAsync(...)
    +ResolveAsync(...)
    +AdvanceShipmentAsync(...)
    +GetDashboardStatsAsync()
  }
  class RefundService {
    +RefundAsync(...)
  }
  class PolicyOptions {
    +int ReturnDays
    +int WarrantyMonths
    +int OverdueAfterDays
    +For(type) IEligibilityPolicy
  }
  class ICaseRepository {
    <<interface>>
    +AddAsync(case)
    +UpdateAsync(case, beforeCommit)
  }
  class IOrderRepository {
    <<interface>>
  }
  class IPhotoStorage {
    <<interface>>
    +SaveAsync(stream) string
    +OpenRead(name) Stream
  }
  class IPaymentService {
    <<interface>>
    +Refund(itemId, amount) bool
  }
  class IShippingService {
    <<interface>>
    +CreateShipment(direction) string
    +GetNextStatus(current) ShipmentStatus
  }
  class ResolutionCreator {
    <<abstract>>
    #CreateAction() IResolutionAction
    +Resolve(...) IResolutionAction
  }
  class IResolutionAction {
    <<interface>>
    +Resolution Type
    +bool ShipsToCustomer
    +Describe(item) string
  }
  CaseEndpoints --> CaseService
  CaseEndpoints --> IPhotoStorage
  CaseService --> PolicyOptions
  CaseService --> RefundService
  CaseService --> ICaseRepository
  CaseService --> IOrderRepository
  CaseService --> IShippingService
  CaseService ..> ResolutionCreator
  RefundService --> IPaymentService
  RefundService --> ICaseRepository
  RefundService ..> RefundCreator
  ICaseRepository <|.. SqliteCaseRepository
  IOrderRepository <|.. SqliteOrderRepository
  IPhotoStorage <|.. LocalPhotoStorage
  IPaymentService <|.. FakeBankAdapter
  FakeBankAdapter --> FakeBankApi
  IShippingService <|.. FakeCargoAdapter
  FakeCargoAdapter --> FakeCargoApi
  ResolutionCreator <|-- RefundCreator
  ResolutionCreator <|-- ReplacementCreator
  ResolutionCreator <|-- RepairCreator
  ResolutionCreator ..> IResolutionAction
  IResolutionAction <|.. RefundAction
  IResolutionAction <|.. ReplacementAction
  IResolutionAction <|.. RepairAction
```

## State diagram

```mermaid
stateDiagram-v2
  [*] --> Submitted: customer submits request
  Submitted --> Authorized: authorize
  Submitted --> Rejected: reject
  Authorized --> Received: record receipt
  Received --> Resolved: refund, replacement or repair
  Received --> Rejected: reject and send back
  Resolved --> [*]
  Rejected --> [*]
```

## Sequence diagram: customer request

```mermaid
sequenceDiagram
  actor Customer
  participant Web as Blazor Web
  participant API as ReturnDesk API
  participant Storage as IPhotoStorage
  participant Service as CaseService
  participant DB as SQLite
  Customer->>Web: Fill in the request form
  Web->>API: POST /api/cases/photos (each photo)
  API->>Storage: SaveAsync (size and JPEG/PNG check)
  Storage-->>Web: Generated file name
  Web->>API: POST /api/cases (JWT)
  API->>Service: CreateCaseAsync(request, customerId)
  Service->>DB: Load the customer's own order
  Service->>Service: Check policy, open case and earlier refund
  alt All rules pass
    Service->>DB: Save case, photos and notification
    API-->>Web: 201 Created
  else A rule fails
    API-->>Web: 400 with the reason
  end
```

## Sequence diagram: staff decision and refund

```mermaid
sequenceDiagram
  actor Staff
  participant API as ReturnDesk API
  participant Service as CaseService
  participant Cargo as FakeCargoAdapter
  participant Refund as RefundService
  participant DB as SQLite
  participant Bank as FakeBankAdapter
  Staff->>API: POST authorize (JWT, reason)
  API->>Service: AuthorizeAsync
  Service->>Cargo: CreateShipment(ToWarehouse)
  Service->>DB: Save decision, shipment and notifications
  Staff->>API: POST receive (condition)
  API->>Service: ReceiveAsync
  Service->>DB: Save decision
  Staff->>API: POST resolve (Refund)
  API->>Service: ResolveAsync
  Service->>Refund: RefundAsync
  Refund->>DB: Begin transaction, save result, check version
  alt Payment succeeds
    Refund->>Bank: Refund(itemId, amount)
    Refund->>DB: Commit
    API-->>Staff: 200 OK
  else Payment fails or the case was changed by someone else
    Refund->>DB: Roll back
    API-->>Staff: 400 with the reason
  end
```

## Entity-relationship diagram

```mermaid
erDiagram
  AspNetUsers ||--o{ Orders : owns
  Orders ||--|{ OrderItems : contains
  OrderItems ||--o{ ReturnCases : has
  OrderItems ||--o| Refunds : "refunded once"
  ReturnCases ||--o{ Decisions : records
  ReturnCases ||--o{ CasePhotos : has
  ReturnCases ||--o{ Shipments : has
  ReturnCases ||--o{ Notifications : has
  ReturnCases {
    Guid Id PK
    Guid OrderItemId FK
    string Type
    string Category
    string Status
    string Resolution
    int Version
  }
  Refunds {
    Guid OrderItemId PK
    Guid ReturnCaseId
    decimal Amount
    DateTime RefundedAt
  }
```
