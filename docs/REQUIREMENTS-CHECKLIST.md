# Requirements Checklist

| Requirement | Current recovered implementation | Verification / remaining work |
|---|---|---|
| Customer registration and login | ASP.NET Core Identity + JWT endpoints and Blazor login/register screens | Run end-to-end browser test |
| Customer/staff roles | `Customer` and `Staff` role policies | Provision demo Staff with user-secrets and test 401/403 |
| Customer sees own orders/cases | Order ownership column and customer-scoped endpoints | Test two separate customer accounts |
| Submit return/warranty claim | Case creation with 14-day return and 24-month warranty strategies | Test valid and expired cases |
| Evidence photos | Current request model stores photo URL/path references | Secure file upload and private storage still required |
| Staff authorization/rejection/receipt | Staff-only endpoints and state transitions | Test all transitions in Swagger and UI |
| Refund/replacement/repair | Factory Method creators; refund uses simulated bank adapter | Test duplicate payment and failure scenarios |
| Duplicate open claims | Domain model blocks another open case for the same item | Unit/integration test |
| Dashboard | Staff metrics and customer-owned request summary | Test both roles |
| Design patterns | Strategy, State, Factory Method, Observer, Adapter | Team must explain classes and trade-offs |
| Unit/integration tests | Existing unit test project plus owner test to be added | Run current build/test; add API integration tests |
| UML / design docs | `UML.md`, `tasarim-oruntuleri.md`, architecture overview | Review diagrams against final code |
| AI use log | Template in `AI-USE-LOG-TEMPLATE.md` | Team must complete dates, prompts, screenshots, and verification honestly |
| README / setup | Root README updated | Validate setup on a clean machine |
