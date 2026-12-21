# AI Use Log – ReturnDesk

| Date | Tool / model | Purpose | Prompt / change summary | Result and human verification |
|---|---|---|---|---|
| 2026-12-17 | Claude Opus 5.5 | **Solution skeleton and Domain** | Create the solution projects.<br>Add the domain classes, business rules and the State, Strategy, Factory Method and Observer patterns.<br>Write xUnit tests. | `dotnet build` and `dotnet test` were run on the local machine. |
| 2026-12-18 | Claude Opus 5.5 | **Database** | Add EF Core with SQLite.<br>Protect data integrity in the database: one open case per item, no double refund, and a RowVersion for concurrent updates. | The build and tests were run.<br>The committed code used separate `*Record` classes and a mapper with reflection. The unique index and version check were not in this version; they were added on 2026-12-21. |
| 2026-12-18 | ChatGPT 5.5 | **Authentication and roles** | Add sign-in with ASP.NET Identity and JWT, and the Customer and Staff roles.<br>Take the user's identity from the token.<br>Let customers see only their own cases (404 for others).<br>Protect every endpoint and lock the account after 5 failed logins. | The build and tests were run.<br>In Swagger, 404 was returned for another customer's case and 403 for a Staff endpoint called by a customer.<br>Two points did not work in this version and were fixed on 2026-12-21: the employee name still came from the request, and the account lock was off. |
| 2026-12-18 | Claude Opus 5.5 | **Blazor UI** | Build the login, register, customer and staff pages.<br>Show pages by role, but keep the API as the real security check. | The build and tests were run. The pages were checked as Customer and as Staff.<br>The Web project keeps its own DTO records; there is no shared `Contracts` project. |
| 2026-12-19 | ChatGPT (model version not recorded) | **Recover earlier changes** | Summarize and reconstruct previously discussed ReturnDesk changes (authentication, roles, English UI, documentation). | The code was reviewed, built and checked in the browser. |
| 2026-12-19 | Claude Opus 5.5 | **Evidence photo upload** | Let customers upload photos and store them privately outside wwwroot.<br>Accept only real JPEG/PNG images and limit file size and count.<br>Show photos only to the case owner and Staff. | A real photo was uploaded and shown to the customer and Staff.<br>A text file renamed to .jpg and a file over 5 MB were rejected.<br>Photo metadata is not removed. |
| 2026-12-19 to 2026-12-20 | Claude Opus 5.5 | **Review and error messages** | "Compare the repo with the checklist."<br>"403 is shown as 'could not connect', fix it." | Build and tests were run. The 401, 403 and API-down cases were checked in the browser. |
| 2026-12-19 | Gemini 2.5 | **Pre-submission audit** | Run the build and tests. Check each course requirement and mark any gaps. | The README setup steps were tested on a clean clone. A PR to main was opened. |
| 2026-12-20 | Claude Opus 5.5 | **Software Design Document** | Restructure the document to the lecture outline and redraw the UML diagrams from the source code. | The content was checked against the repository by the team. |
| 2026-12-21 | Claude Opus 5.5 | **Requirements review and fixes** | Check whether the project meets all requirements and contains design patterns, then fix the problems found.<br>Claude added the database protection, simulated delivery, stored notifications, configurable periods, dashboard changes, account lock and 9 integration tests. | Claude ran all 30 tests and the main browser workflow on .NET 10.<br>**Team verification: TO BE COMPLETED** |
| 2026-12-21 | Claude Opus 5.5 | **Documentation** | Rewrite the README and bring the other `.md` files, including this log, in line with the code. | **Team verification: TO BE COMPLETED** |

## Prompt screenshots
**TO BE COMPLETED:** add the screenshots of important prompts and responses to `docs/screenshots/ai/` and list them here.

## How AI helped
AI tools were used for the project skeleton, database, sign-in, user interface, photo upload, tests, reviews and documentation, as listed above.

## Limitations
- **Incorrect claims:** AI output can describe features that are not in the code. An earlier version of this log listed a version column, a unique index and a `Contracts` project that did not exist.
- **Incorrect code:** All 21 earlier tests passed, but they used an in-memory store. Lost notifications and duplicate requests appeared only with the real SQLite database.
- **Security:** The employee name was first accepted from the request, so a decision could be recorded under another name.
- **Bias:** AI tools tend to suggest common solutions from their training data, which may not fit the project.
- **Over-dependence:** The team is responsible for all submitted code, and every member must be able to explain it.
