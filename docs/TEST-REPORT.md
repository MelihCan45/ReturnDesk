# Test Report

## Environment of the results below
- OS: Ubuntu 24.04
- .NET: SDK 10.0.116 with the project's EF Core 9 libraries (the .NET 9 SDK was not available there)
- Database: SQLite
- Method: all test methods compiled from the current source and executed; API scenarios sent to the running API over HTTP

`docs/screenshots/dotnet_test.png` shows an earlier run on .NET 9, when the project had 21 tests.

## Scenarios
| Scenario | Expected result | Actual result | Status |
|---|---|---|---|
| Eligible return request | Case created | Created | Pass |
| Return window expired | Request rejected | Rejected | Pass |
| Warranty eligibility | Warranty rules applied | Accepted for an item outside the return window | Pass |
| Duplicate open case | Second open case blocked | Blocked | Pass |
| 8 simultaneous create requests, 15 rounds | One case per round | One case per round | Pass |
| Simultaneous conflicting resolutions | Only one saved | Only one saved | Pass |
| Duplicate refund | Second payment blocked | Blocked | Pass |
| Failed payment | Case stays open, retry possible | As expected | Pass |
| Refund after warehouse receipt | Simulated payment succeeds once | One payment | Pass |
| Replacement resolution | Resolved without payment, shipment to customer | As expected | Pass |
| Delivery simulation | Label created, in transit, delivered | As expected | Pass |
| Rejection after receipt | Rejected, item shipped back | As expected | Pass |
| Customer accesses another customer's case | HTTP 404 | 404 | Pass |
| Customer calls Staff endpoint | HTTP 403 | 403 | Pass |
| Missing JWT | HTTP 401 | 401 | Pass |

## Execution result
30 of 30 tests passed on 2026-12-21 in the environment above.
