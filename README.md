# ReturnDesk

ReturnDesk is a .NET 9 returns and warranty management application with a Blazor WebAssembly frontend, Minimal API backend, SQLite persistence, JWT authentication, and role-based access.

## Requirements
- .NET SDK 9.0.3xx or later in the .NET 9 feature band
- macOS, Windows, or Linux

## Run locally
1. Configure a strong JWT key (at least 32 random bytes):
   ```bash
   dotnet user-secrets init --project src/ReturnDesk.Api
   dotnet user-secrets set "Jwt:Key" "REPLACE_WITH_A_LONG_RANDOM_SECRET_AT_LEAST_32_BYTES" --project src/ReturnDesk.Api
   dotnet user-secrets set "Jwt:Issuer" "ReturnDesk" --project src/ReturnDesk.Api
   dotnet user-secrets set "Jwt:Audience" "ReturnDeskClient" --project src/ReturnDesk.Api
   # Optional demo staff account (choose your own credentials)
   dotnet user-secrets set "Staff:Email" "staff@example.com" --project src/ReturnDesk.Api
   dotnet user-secrets set "Staff:Password" "Choose-A-Strong-Password-123!" --project src/ReturnDesk.Api
   ```
2. Start the API in terminal 1: `dotnet run --project src/ReturnDesk.Api` (Swagger: `http://localhost:5027/swagger`).
3. Start the web app in terminal 2: `dotnet run --project src/ReturnDesk.Web` (usually `http://localhost:5164`).
4. Register a customer at `/register`, then sign in at `/login`.

The API creates and applies EF Core migrations on startup. The SQLite database is `returndesk.db` in the API working directory. Back it up before manual migration or schema operations.

## Roles
- Customer: register, view their own orders/cases, create return or warranty requests.
- Staff: view all cases, inspect cases, authorize/reject, record receipt, and resolve with refund/replacement/repair.
- Public registration always creates a Customer. To provision a demo Staff account securely, set `Staff:Email` and `Staff:Password` using API user-secrets before first startup; do not expose public staff registration or commit these secrets.

## API
- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET /api/auth/me` (Bearer token)
- `GET /api/cases/my-cases` (Customer)
- `POST /api/cases/photos` (Customer, multipart `file`, JPEG/PNG, max 5 MB)
- `POST /api/cases` (Customer)
- `GET /api/cases`, `/open`, `/dashboard` (Staff)
- `GET /api/cases/{id}` (owner Customer or Staff)
- `GET /api/cases/{id}/photos/{fileName}` (owner Customer or Staff)
- `POST /api/cases/{id}/authorize|reject|receive|resolve` (Staff)
- `GET /health`

## Design patterns
- Strategy: `IEligibilityPolicy`, `ReturnPolicy`, `WarrantyPolicy` select different eligibility rules.
- State: `CaseState` and concrete states control valid case transitions.
- Factory Method: `ResolutionCreator` implementations create refund/replacement/repair actions.
- Observer: `ICaseObserver` and `CustomerNotifier` record status notifications.
- Adapter: `FakeBankAdapter` adapts the simulated bank API to `IPaymentService`.

## Important demo note
The sample orders are assigned to the first registered customer to make the demo usable. Later customer accounts do not inherit those sample orders. Replace this demo seeding/assignment with real order-import integration for production.

## Verification
Run from the solution root:
```bash
dotnet build
dotnet test
```
All unit tests pass on .NET 9 SDK (see `docs/screenshots/dotnet-test.png`).

## Known limitations
- Evidence photos are stored on the API server's local disk (`App_Data/photos`); production should use private cloud storage and a virus scan.
- There are no API integration tests for JWT role and ownership rules yet; current coverage is unit tests.
- Sample orders are assigned to the first registered customer for demo purposes only.
- The demo Staff account and JWT key in `appsettings.Development.json` are for local development only and must be replaced with user-secrets or environment variables in production.