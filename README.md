# ReturnDesk

ReturnDesk is a returns and warranty management system for one online retailer. Customers open return or warranty requests for items they bought. Staff review each request, record the received item, and resolve it with a refund, replacement or repair.

Kocaeli University, Software Design Patterns, term project.
Team: Melihcan Tokdemir, Dilanur Özcan, Mevlüt Alp Kılınç, Zeynep Başbaz, Feyza Yıldız.

**Contents:** [Features](#features) · [Installation](#installation) · [User guide](#user-guide) · [Configuration](#configuration) · [Architecture](#architecture) · [Design patterns](#design-patterns) · [API](#api) · [Tests](#tests) · [Troubleshooting](#troubleshooting) · [Known limitations](#known-limitations) · [Documents](#documents)

## Features
- Return and warranty requests with a reason category, description and up to 5 photos
- Separate, configurable return and warranty periods
- Partial returns: every purchased unit is tracked separately
- Decision history with reason, responsible employee, time and optional evidence
- Protection against duplicate requests, repeated refunds and conflicting decisions
- Simulated payment and delivery updates
- Customer notifications stored with each request
- Staff dashboard: open and overdue cases, processing time, most reported products, return reasons

**Technology:** .NET 9, ASP.NET Core Minimal API, Blazor WebAssembly, EF Core with SQLite, ASP.NET Core Identity with JWT, xUnit.

## Installation
**You need:** .NET SDK 9.0.3xx or a later 9.0 feature band, Git, and a modern browser. Works on Windows, macOS and Linux.

```bash
git clone https://github.com/MelihCan45/ReturnDesk.git
cd ReturnDesk
dotnet build
```

Start the API and the web app in two terminals:

```bash
dotnet run --project src/ReturnDesk.Api
```
```bash
dotnet run --project src/ReturnDesk.Web
```

| Address | What it is |
|---|---|
| `http://localhost:5164` | Web application |
| `http://localhost:5027/swagger` | API documentation (Development only) |
| `http://localhost:5027/health` | API health check |

No further setup is needed for a local demo. The API creates the SQLite database, applies the migrations, adds sample orders and creates a demo staff account on startup.

## User guide

### Customer
1. Open the web app, choose **Create an account** and register. The password needs at least 8 characters with an upper-case letter, a lower-case letter, a digit and a symbol.
2. Sign in. **My Orders** lists the items you bought.
3. Choose **New Request**. Select the item, choose Return or Warranty, choose a reason, describe the problem and add JPEG or PNG photos (optional, 5 MB each).
4. Choose **Submit Request**. If a rule blocks the request, the page shows why, for example that the return period has expired.
5. Follow the request under **My Requests**. The detail page shows its status, shipments, decision history and notifications.

> Register the demo customer first. The sample orders go to the first registered customer only; later accounts start without orders.

### Staff
The email and password of the demo staff account are in the `Staff` section of `src/ReturnDesk.Api/appsettings.Development.json`. Staff accounts cannot be created on the registration page.

1. Sign in. The **Dashboard** shows open and overdue cases.
2. Open a request from **All Cases** or **Open Cases** and check the purchase date, photos and earlier requests for the same item.
3. Enter a reason and choose **Authorize** or **Reject**. Authorizing creates a return shipment.
4. Choose **Simulate next delivery update** to move the shipment from label created to in transit to delivered.
5. When the item arrives, describe its condition and choose **Mark as Received**.
6. Choose Refund, Replacement or Repair, enter a reason and choose **Resolve Case**. If the inspection fails, choose **Reject and send item back** instead.

Every decision is saved under the signed-in staff account.

### Request status
| Status | Next step |
|---|---|
| Submitted | Authorize or reject |
| Authorized | Mark as received |
| Received | Resolve, or reject and send back |
| Resolved | Closed |
| Rejected | Closed; the customer can open a new request |

## Configuration
Business rules are in `src/ReturnDesk.Api/appsettings.json`. Restart the API after a change.

| Setting | Default | Meaning |
|---|---|---|
| `Policies:ReturnDays` | 14 | Days after purchase in which a return can be requested |
| `Policies:WarrantyMonths` | 24 | Months after purchase in which a warranty claim can be opened |
| `Policies:OverdueAfterDays` | 3 | Open cases at least this old appear as overdue |

To use your own JWT key or staff account during development, set user-secrets. They override the demo values:

```bash
dotnet user-secrets set "Jwt:Key" "<random secret, at least 32 bytes>" --project src/ReturnDesk.Api
dotnet user-secrets set "Staff:Email" "staff@example.com" --project src/ReturnDesk.Api
dotnet user-secrets set "Staff:Password" "<strong password>" --project src/ReturnDesk.Api
```

User-secrets are loaded only in the Development environment. In any other environment, set the environment variables `Jwt__Key`, `Staff__Email` and `Staff__Password`. The API does not start without a JWT key.

## Architecture
The server has four layers. The web app has no reference to them and uses only the HTTP API.

```text
src/
  ReturnDesk.Web             Blazor WebAssembly pages and API client
  ReturnDesk.Api             HTTP endpoints, authentication, startup
  ReturnDesk.Application     Use cases, DTOs, interfaces
  ReturnDesk.Domain          Entities, business rules, design patterns
  ReturnDesk.Infrastructure  EF Core, SQLite, photo storage, simulated bank and courier
tests/
  ReturnDesk.UnitTests       Unit tests and SQLite integration tests
docs/                        UML, design patterns, checklist, test report
```

Domain has no dependencies. Application depends on Domain. Infrastructure implements the interfaces defined in Application, and the API connects them with dependency injection.

**Data integrity**
- One open case per item: partial unique index on `ReturnCases`.
- One refund per item: `OrderItemId` is the primary key of `Refunds`.
- Conflicting decisions: `ReturnCases.Version` is a concurrency token, so only one of two simultaneous decisions is saved.
- A refund is saved and paid in one transaction. If the simulated payment fails, the case stays open.

## Design patterns
| Pattern | Main classes | Purpose |
|---|---|---|
| State | `CaseState` and five concrete states | Allow only valid status changes |
| Strategy | `IEligibilityPolicy`, `ReturnPolicy`, `WarrantyPolicy` | Separate return and warranty rules |
| Factory Method | `ResolutionCreator` and three creators | Create the refund, replacement or repair action |
| Observer | `ICaseObserver`, `CustomerNotifier` | Notify the customer about changes |
| Adapter | `FakeBankAdapter`, `FakeCargoAdapter` | Connect the simulated bank and courier |

Details and reasons: [docs/DESIGN-PATTERNS.md](docs/DESIGN-PATTERNS.md).

## API
Except for register, login and health, every request needs the header `Authorization: Bearer <token>`.

| Method and route | Access |
|---|---|
| `POST /api/auth/register`, `POST /api/auth/login` | Anyone |
| `GET /api/auth/me` | Signed in |
| `GET /api/cases/policies` | Signed in |
| `GET /api/cases/my-orders`, `GET /api/cases/my-cases` | Customer |
| `POST /api/cases/photos` (multipart `file`) | Customer |
| `POST /api/cases` | Customer |
| `GET /api/cases/{id}` | Owner or Staff |
| `GET /api/cases/{id}/photos/{fileName}` | Owner or Staff |
| `GET /api/cases`, `/api/cases/open`, `/api/cases/dashboard` | Staff |
| `POST /api/cases/{id}/authorize`, `/reject`, `/receive`, `/resolve` | Staff |
| `POST /api/cases/{id}/shipment/advance` | Staff |
| `GET /health` | Anyone |

## Tests
```bash
dotnet test
```
There are 30 tests: 21 domain, payment and service tests, and 9 integration tests that use the real migrations and a real SQLite database. They cover normal and error scenarios. See [docs/TEST-REPORT.md](docs/TEST-REPORT.md) for the results.

## Troubleshooting
| Problem | Solution |
|---|---|
| "Could not connect to the server" | Check that the API is running on port 5027 |
| My Orders is empty | Only the first registered customer receives the sample orders. Sign in with that account or reset the demo |
| "Too many failed attempts" | The account is locked for 5 minutes after 5 wrong passwords |
| A port is already in use | Stop the other program. If you change a port, also update the API address in `src/ReturnDesk.Web/Program.cs` and the CORS list in `src/ReturnDesk.Api/Program.cs` |
| The API stops while applying a migration | An old local database may hold two open cases for one item. Reset the demo |

**Reset the demo:** stop the API, delete `src/ReturnDesk.Api/returndesk.db` and start the API again. This deletes all local accounts and requests.

## Known limitations
- Payment, delivery and notifications are simulated. No real bank, courier, email or SMS service is connected.
- There are no automated API tests for JWT roles and ownership.
- Photos are stored on the API server's local disk without a virus scan, and their metadata is not removed.
- The JWT is kept in browser `localStorage`.
- `appsettings.Development.json` contains a demo JWT key and staff password. Use them only for local development.

## Documents
- [UML diagrams](docs/UML.md)
- [Design patterns](docs/DESIGN-PATTERNS.md)
- [Requirements checklist](docs/REQUIREMENTS-CHECKLIST.md)
- [Test report](docs/TEST-REPORT.md)
- [AI use log](AI-USE-LOG.md)
