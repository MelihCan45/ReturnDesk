# Requirements Checklist

The requirements come from the ReturnDesk project brief.

## Functional requirements
| Requirement | Implementation | Checked by |
|---|---|---|
| Register, sign in, Customer and Staff roles | ASP.NET Core Identity, JWT, role policies | Manual API test: 401, 403 |
| Customers see only their own orders and cases | Queries filter by the user ID in the token | Unit test, manual API test: 404 |
| Select an item, describe the problem, add photos | New Request page, JPEG/PNG upload up to 5 MB | Manual browser test |
| Check the purchase record and policy | Strategy pattern | Unit and integration tests |
| Separate, configurable return and warranty rules | `Policies` section in `appsettings.json` | Integration test |
| Authorize, reject, record receipt and condition | State pattern | Unit and integration tests |
| Refund, replacement or repair | Factory Method | Unit and integration tests |
| Status updates for the customer | Observer pattern, `Notifications` table | Integration test |
| Reason, responsible employee and evidence for each decision | `Decisions` table; the employee comes from the JWT | Unit tests, manual API test |
| Prevent duplicate claims, repeated refunds and conflicting decisions | Unique index, `Refunds` primary key, `Version` token | Integration tests |
| Partially returned orders | Every purchased unit is a separate `OrderItem` | Unit test |
| Simulated payment and delivery updates | Adapter pattern | Unit and integration tests |
| Dashboard | Open and overdue cases, processing time, products, reasons | Integration test |

## Core rules
- Requests and refunds are tracked per purchased unit, not per order.
- A unit can have only one open request at a time.
- A refunded unit cannot be refunded or claimed again.
- Every case stores the name of the policy that was applied.

## Still open
- Automated API tests for JWT roles and ownership
- Removing metadata from uploaded photos
