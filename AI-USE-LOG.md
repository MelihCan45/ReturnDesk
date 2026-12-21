# AI Use Log – ReturnDesk

## AI-assisted work

| Date | Tool / model | Area | Summary of assistance | Verification |
|---|---|---|---|---|
| 2026-12-17 to 2026-12-21 | Claude Opus 5.5 | Project structure, database, UI, file uploads and documentation | Assisted with the initial solution structure, Domain layer, database integration, Blazor pages, evidence-photo handling, reviews and project documentation. Later sessions also helped identify and address implementation gaps. | Builds and tests were run during development. Database behaviour, browser workflows and documentation were checked by the team. Some final team verification is still pending, as noted below. |
| 2026-12-19 | Gemini 2.5 | Pre-submission review | Assisted with reviewing the project against the course requirements and checking the setup instructions. | README setup steps were tested on a clean clone and a pull request was opened. |
| 2026-12-18 | ChatGPT 5.5 | **Authentication and roles** | Add sign-in with ASP.NET Identity and JWT, and the Customer and Staff roles. Take the user's identity from the token. Let customers see only their own cases (404 for others). Protect every endpoint and lock the account after 5 failed logins. | The build and tests were run. In Swagger, 404 was returned for another customer's case and 403 for a Staff endpoint called by a customer. Two points did not work in this version and were fixed on 2026-12-21: the employee name still came from the request, and the account lock was off. |
| 2026-12-19 | ChatGPT (model version not recorded) | **Recover earlier changes** | Summarize and reconstruct previously discussed ReturnDesk changes (authentication, roles, English UI, documentation). | The code was reviewed, built and checked in the browser. |

## Prompts and screenshots

The following screenshots document earlier AI-assisted discussions. The screenshots were taken on 21 December 2026 and do not show the tool/model or the date on which each original prompt was sent. Their attribution is therefore not specified.

### 1. Project architecture

**Prompt:**
> I am developing a return management system called ReturnDesk using ASP.NET Core and Blazor. Help me plan a clean project architecture with separate Domain, Infrastructure, API and Web layers. Explain which responsibilities should belong to each layer and suggest suitable design patterns. I want to understand the structure before implementing it.

**Response (summary):** Recommended a layered architecture that separates business rules, database operations, API endpoints and the user interface.

![Prompt and response: project architecture](docs/screenshots/ai/01-architecture.png)

### 2. Database and data integrity

**Prompt:**
> I want to implement the database layer for my ReturnDesk project using Entity Framework Core and SQLite. Help me design the database entities and relationships for customers, products and return cases. I also need to prevent duplicate open return cases for the same item and ensure that refunds cannot be processed twice. Explain how to handle data integrity and concurrent updates.

**Response (summary):** Recommended EF Core with SQLite and said that duplicate cases and refunds must also be prevented on the server and, where possible, in the database.

![Prompt and response: database and data integrity](docs/screenshots/ai/02-database.png)

### 3. Authentication and roles

**Prompt:**
> I need to implement authentication and role-based authorization in my ReturnDesk application using ASP.NET Core Identity and JWT. There are two roles: Customer and Staff. Customers should only be able to access their own return cases, while Staff members should have access to staff-specific endpoints. Explain how to secure the API, obtain the user's identity from JWT claims, and handle unauthorized access correctly. Also explain how to implement account lockout after repeated failed login attempts.

**Response (summary):** Recommended ASP.NET Core Identity with JWT and role-based authorization, and listed the permissions of the two roles.

![Prompt and response: authentication and roles](docs/screenshots/ai/03-authentication.png)

### 4. Blazor user interface

**Prompt:**
> I am building the frontend of my ReturnDesk application using Blazor. I need a clean and user-friendly interface for two roles: Customer and Staff. Customers should be able to register, log in, create return requests and track their cases. Staff members should have a separate dashboard where they can review requests, update case statuses and manage refunds. Help me organize the Blazor pages, components and navigation. Also explain how to communicate securely with the ASP.NET Core API.

**Response (summary):** Recommended role-based navigation, security on the backend and a folder structure for the pages.

![Prompt and response: blazor user interface](docs/screenshots/ai/04-blazor-ui.png)

### 5. Evidence photo upload

**Prompt:**
> I want to add evidence photo uploads to ReturnDesk. Customers should be able to attach photos to their return requests, and only the case owner and authorized Staff members should be able to view them. Help me design a secure upload system with file type validation, file size limits and private storage. Explain how to prevent users from uploading disguised or invalid files.

**Response (summary):** Recommended private storage outside `wwwroot`, managed by the API.

![Prompt and response: evidence photo upload](docs/screenshots/ai/05-photo-upload.png)

### 6. Error handling

**Prompt:**
> I am reviewing error handling in my ReturnDesk application. The Blazor frontend should distinguish between HTTP 401 Unauthorized, 403 Forbidden and API connection failures. Currently, some authorization errors are displayed as generic connection errors. Help me design a consistent error-handling approach between the ASP.NET Core API and Blazor frontend. Explain how to display clear and user-friendly error messages without exposing sensitive technical details.

**Response (summary):** Recommended one central approach and a separate user message for each HTTP status code.

![Prompt and response: error handling](docs/screenshots/ai/06-error-handling.png)

### 7. Testing checklist

**Prompt:**
> I want to review and test my ReturnDesk application before submission. Help me create a testing checklist covering the Domain layer, database operations, authentication, role-based authorization, return-case workflows, photo uploads and refund processing. Include positive and negative test scenarios, especially security and data-integrity cases. Also explain how to identify missing requirements and verify that the application works correctly with SQLite.

**Response (summary):** Suggested a checklist with seven test areas, starting with the Domain layer.

![Prompt and response: testing checklist](docs/screenshots/ai/07-testing.png)

### 8. Documentation

**Prompt:**
> I am preparing the documentation for my ReturnDesk project before submission. Help me organize and improve the README and Software Design Document so they accurately describe the current implementation. The documentation should explain the project architecture, technologies, database design, authentication, user roles, return workflows and design patterns. Make sure the UML diagrams and technical explanations are consistent with the actual code. Avoid documenting features that have not been implemented.

**Response (summary):** Described the README and the Software Design Document as complementary documents that must match the source code.

![Prompt and response: documentation](docs/screenshots/ai/08-documentation.png)

## Limitations and human responsibility

- **Incorrect claims:** AI output can describe features that are not in the code. An earlier version of this log listed a version column, a unique index and a `Contracts` project that did not exist.
- **Incorrect code:** All 21 earlier tests passed, but they used an in-memory store. Lost notifications and duplicate requests appeared only with the real SQLite database.
- **Security:** The employee name was first accepted from the request, so a decision could be recorded under another name.
- **Review:** AI suggestions may not fit the project's actual requirements and must be checked against the implementation.
- **Team responsibility:** The team is responsible for the submitted code and documentation. Every member should be able to explain the implementation and verify the final result.

## Pending verification

- The requirements and fixes completed on 2026-12-21 still require final team verification.
- The documentation updates completed on 2026-12-21 still require final team verification.
