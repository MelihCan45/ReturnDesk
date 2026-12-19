# Recovery Notes — 2026-12-19

This archive is a recovery build reconstructed from the source ZIP and the development conversation. It includes Identity/JWT wiring, Customer/Staff role policies, customer order ownership, auth endpoints, migration files, and English UI text. It has not been compiled in the recovery environment because the .NET SDK is unavailable there.

## Before using this as the active project
1. Back up the current `returndesk.db` file.
2. Review the generated migration files and compare them with `__EFMigrationsHistory` in the local database. If the local DB already contains `AddIdentityTables` and `AddOrderCustomerUserId`, do not reapply or delete data.
3. Configure JWT user-secrets; never commit the signing key or bearer tokens.
4. Run `dotnet build` and `dotnet test`.
5. Test customer registration/login, `my-cases`, owner-only detail access, Staff-only endpoints, and unauthorized requests in Swagger.
6. Complete frontend login token persistence and staff account provisioning before demo. The WebAssembly pages in this recovery archive have translated UI strings, but a full login/session flow is not yet wired in this recovered frontend.

## Known items requiring local verification / completion
- The archive was not compiled in this environment. Validate all C# and Razor compilation on the target .NET 9 SDK.
- Update `ReturnDeskDbContextModelSnapshot.cs` by running `dotnet ef migrations add` only after verifying the two included migrations are already represented in the local migration history. Do not delete the existing database.
- The first-customer assignment of demo orders is intentionally a demo-only bootstrap. Replace it with real customer/order import in production.
- Photo evidence is currently represented by URLs/paths; a secure upload endpoint with file type/size validation and private storage is still needed for true photo upload.
- Dashboard metrics are staff-only. Customer dashboard shows only the authenticated customer's own requests.
- Add integration tests for JWT role/ownership rules and end-to-end browser tests before final submission.
