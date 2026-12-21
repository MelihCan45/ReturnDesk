# Test Report

## Environment
- OS: [fill in]
- .NET SDK: [fill in exact version]
- Database: SQLite
- Test command: `dotnet test`

## Unit test scenarios
| Scenario | Expected result | Actual result | Status |
|---|---|---|---|
| Eligible return request | Case created | Run locally | Pending |
| Return window expired | Request rejected | Run locally | Pending |
| Warranty eligibility | Warranty rules applied | Run locally | Pending |
| Duplicate open case | Second open case blocked | Run locally | Pending |
| Duplicate refund | Second payment blocked | Run locally | Pending |
| Refund after warehouse receipt | Simulated payment succeeds once | Run locally | Pending |
| Replacement resolution | Case resolved without payment | Run locally | Pending |
| Repair resolution | Case resolved without payment | Run locally | Pending |
| Customer accesses another customer's order | Access denied | Run locally | Pending |
| Customer calls Staff endpoint | HTTP 403 | Run locally | Pending |
| Missing/invalid JWT | HTTP 401 | Run locally | Pending |

## Execution result
Do not fill in a passing count until the current recovered source has been built and the tests have actually been run. A previous local development state was reported as 20/20 passing, but this recovery archive has not been compiled in the recovery environment.
