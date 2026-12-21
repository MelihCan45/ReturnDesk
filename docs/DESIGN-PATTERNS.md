# Design Patterns

Five patterns are implemented in ReturnDesk. Each section explains where the pattern is, which problem it solves and which classes take part.

## 1. State (behavioural)
**Where:** `src/ReturnDesk.Domain/States/`, used by `Entities/ReturnCase.cs`

**Problem:** Each stage of a case allows different actions. Checking this with `if` or `switch` in every method would spread the rules over several files.

**Solution:** Each stage is a class. `ReturnCase` asks its current state object whether an action is allowed.

| Role | Class |
|---|---|
| Context | `ReturnCase` |
| State | `CaseState` |
| Concrete states | `SubmittedState`, `AuthorizedState`, `ReceivedState`, `ResolvedState`, `RejectedState` |

**Transitions:** Submitted → Authorized → Received → Resolved. Submitted and Received can also change to Rejected.

**Difference from Strategy:** A state changes by itself as the case moves forward. A strategy is chosen by the caller.

## 2. Strategy (behavioural)
**Where:** `src/ReturnDesk.Domain/Policies/`, used by `Order.OpenCase`

**Problem:** Return and warranty requests follow different time limits.

**Solution:** Each rule is a class with the same interface. `Order` calls `IsEligible` without knowing which rule it uses. `PolicyOptions.For` creates the strategy with the periods from `appsettings.json`.

| Role | Class |
|---|---|
| Context | `Order` |
| Strategy | `IEligibilityPolicy` |
| Concrete strategies | `ReturnPolicy`, `WarrantyPolicy` |

**Benefit:** A new rule does not change `Order` (Open/Closed Principle).

## 3. Factory Method (creational)
**Where:** `src/ReturnDesk.Domain/Resolutions/`

**Problem:** A case can end with a refund, replacement or repair. The steps are the same, but the result object is different.

**Solution:** `ResolutionCreator` runs the common steps. Its subclasses decide which action to create in `CreateAction`. The action provides the customer message (`Describe`) and says whether an item is shipped to the customer (`ShipsToCustomer`).

| Role | Class |
|---|---|
| Product | `IResolutionAction` |
| Concrete products | `RefundAction`, `ReplacementAction`, `RepairAction` |
| Creator | `ResolutionCreator` |
| Concrete creators | `RefundCreator`, `ReplacementCreator`, `RepairCreator` |

**Benefit:** A new outcome needs a new product and creator. The common steps stay the same.

## 4. Observer (behavioural)
**Where:** `src/ReturnDesk.Domain/Observers/`, published by `Entities/ReturnCase.cs`

**Problem:** The customer must be informed about changes, but `ReturnCase` should not know how notifications are sent.

**Solution:** Observers register with `Subscribe`. `ReturnCase` calls `OnStatusChanged` after a decision and `OnAnnouncement` for shipment updates and outcome messages. When a case is loaded from the database, `CustomerNotifier` is subscribed again with its earlier notifications. New ones are saved in the `Notifications` table.

| Role | Class |
|---|---|
| Subject | `ReturnCase` |
| Observer | `ICaseObserver` |
| Concrete observer | `CustomerNotifier` |

**Benefit:** Email or SMS can be added as another observer.

## 5. Adapter (structural)
**Where:** `src/ReturnDesk.Infrastructure/Simulation/`

**Problem:** The simulated bank expects kuruş and a text reference. The simulated courier uses letter and number codes. The application works with item IDs, decimal amounts and enums.

**Solution:** An adapter converts between the two sides.

| Role | Payment | Delivery |
|---|---|---|
| Client | `RefundService` | `CaseService` |
| Target | `IPaymentService` | `IShippingService` |
| Adapter | `FakeBankAdapter` | `FakeCargoAdapter` |
| Adaptee | `FakeBankApi` | `FakeCargoApi` |

**Benefit:** A real bank or courier needs only a new adapter.
