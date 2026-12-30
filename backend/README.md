<div align="center">

# ⚙️ Backend — ASP.NET Core Web API (`LostAndFound.Api`)

![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-Web%20API-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)
![SQLite](https://img.shields.io/badge/SQLite-11%20Runtime%20Tables-003B57?style=for-the-badge&logo=sqlite&logoColor=white)
![JWT Auth](https://img.shields.io/badge/Auth-JWT%20%2B%20RBAC-000000?style=for-the-badge&logo=jsonwebtokens&logoColor=white)
![Swagger](https://img.shields.io/badge/Docs-Swagger%20%2F%20OpenAPI-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)
![Status](https://img.shields.io/badge/Status-US--01%20to%20US--14%20Implemented-2EA44F?style=for-the-badge)

*Layered REST API for the Haramaya University — Lost and Found Item Management System.*

[Root README](../README.md) · [API Contract](../docs/api-contract.md) · [Backend Modules Guide](../docs/backend-modules.md) · [Latest Backend Update](../docs/backend-update-2026-12-30.md) · [Gap Analysis](../docs/gap-analysis.md) · [Demo Data](../docs/demo-data.md) · [Git Workflow](../docs/contributing.md)

</div>

---

## 📌 Overview

This folder contains the ASP.NET Core Web API for the core workflows in **US-01 through US-14**, backed by **SQLite** for local development. Deliverable 2 is the original nine-relation SQL Server logical schema. The SQLite runtime has the nine core tables plus `AuditEvents` and `Notifications` (11 total); SQL Server deployment migrations are not yet implemented. See the gap analysis for deferred product and deployment work.

- **Layered Architecture:** `Middleware` → `Controllers` → `Services` (`Interfaces` + Implementations) → `Data` / `Models`
- **Database:** 9 core normalized tables from Deliverable 2 plus 2 runtime tables (`AuditEvents`, `Notifications`); 18 runtime foreign keys, `CHECK` constraints, and filtered unique indexes
- **14 User Stories:** `US-01` through `US-14` — live contract in [`docs/api-contract.md`](../docs/api-contract.md)
- **Strict Separation:** Controllers handle HTTP only; Services own business rules, validations, and DB transactions
- **Contract-First Swagger:** XML comments and `ProducesResponseType` annotations keep `/swagger` in sync with the API contract

---

## 🔗 Key Backend Rules & Links

| Topic | Reference / Rule |
| :--- | :--- |
| **API Contract** | [`docs/api-contract.md`](../docs/api-contract.md) — exact routes, roles, status codes, DTO fields, `camelCase` JSON envelopes |
| **Module & Operation Guide** | [`docs/backend-modules.md`](../docs/backend-modules.md) — how each module/feature works, business rules, status flows, and verification notes |
| **Latest Backend Update** | [`docs/backend-update-2026-12-30.md`](../docs/backend-update-2026-12-30.md) — current roles, endpoints, frontend integration notes, and verification |
| **Gap Analysis & Backlog** | [`docs/gap-analysis.md`](../docs/gap-analysis.md) — module-by-module audit, what is fixed vs. deferred, remaining risks |
| **Live Swagger** | `/swagger` (Development) — generated `/api` operations list summaries, `**Access:**` notes, request schemas, and controller-declared response codes. Health routes are documented separately and are not currently in generated OpenAPI. |
| **Demo Data** | [`docs/demo-data.md`](../docs/demo-data.md) — seeded accounts, categories, locations, and sample records |
| **Git Workflow** | [`docs/contributing.md`](../docs/contributing.md) — branch from `backend`, open `be/us-xx-*` PRs into `backend` |
| **Protected Shared Files** | Only **Yihune Belay** edits `Program.cs` and `AppDbContext.cs` directly (coordinate before changes) |
| **Security & Privacy** | Never expose `PasswordHash`, raw handover ID numbers, or `PrivateDetails` to `Campus User` endpoints (`NFR-03`); every token is revalidated against the live user/role on each request |
| **Secrets & Uploads** | Never commit passwords, JWT keys, DB credentials, or files inside `Uploads/lost-photos/` |

---

## 🏗 Layer Responsibilities

| Layer | Purpose |
| :--- | :--- |
| **`Middleware/`** | `GlobalExceptionMiddleware` catches `AppException` and unhandled errors and returns the standard JSON error envelope (`NFR-09`) |
| **`Controllers/`** | Thin HTTP endpoints only — routing, model binding, `[Authorize]` roles, `ProducesResponseType` docs, and status codes |
| **`Services/`** | Business rules, validations, photo upload checks, and database transactions (with `Interfaces/` for DI) |
| **`DTOs/`** | Request & response contracts (`Common/` for `ApiResponse<T>` and `PagedResult<T>` with `totalPages`; `Reference/` for active dropdown options) |
| **`Helpers/`** | Reusable utilities (`JwtTokenHelper`, `ReferenceCodeHelper`, `AppException`, `PaginationHelper`, `ReferenceValidationHelper`, `ClaimsPrincipalExtensions`, `DbUpdateExceptionExtensions`, `SwaggerAuthorizationFilter`) |
| **`Data/`** | `AppDbContext`, `SeedData`, `DemoDataSeeder`, and EF Core `Migrations/` |
| **`Models/`** | 9 database entity classes mapped 1:1 with Deliverable 2 |
| **`Uploads/lost-photos/`** | Local JPG/PNG photo storage (`<= 2 MB`, ignored via `.gitignore`) |
| **`tests/LostAndFound.Tests/`** | xUnit integration tests using `WebApplicationFactory<Program>` against an isolated temporary SQLite database per test class |

---

## 👥 Backend Ownership (`US-01` – `US-14`)

| Member | Role | Assigned Ownership | Primary Files |
| :--- | :--- | :--- | :--- |
| **Yihune Belay** | Backend Core | Foundation scaffold, `Program.cs`, `AppDbContext`, `SeedData`, `Middleware`, `Helpers`, Auth (`US-01`, `US-02`), Claim Review (`US-10`), Handover (`US-11`), Dashboard (`US-12`), Reports (`US-14`), BE PR reviews | `Auth*`, `Officer*`, `MyActivity*`, `Report*`, `Data/`, `Helpers/`, `Middleware/` |
| **Burka Mahammed** | Backend Developer | SQLite migration & seed verification, Lost/Found Reports (`US-03`–`US-05`), Search (`US-06`), Verification (`US-07`), Matching (`US-08`), Submit Claim (`US-09`), Admin Users & Ref Data (`US-13`) | `LostReport*`, `FoundItem*`, `Reporting*`, `Officer*`, `Claim*`, `Admin*`, `Data/Migrations/` |

---

## 🚀 Backend Setup & Current Status

- **Branch:** `backend`
- **Database (local dev):** SQLite — `Data Source=haramaya_lost_found.db` via `appsettings.json`
- **Prerequisite:** .NET 8 SDK
- **Required local secret:** `Jwt:Key` (not committed). Set it once from `backend/src/LostAndFound.Api/`:
  ```bash
  dotnet user-secrets set "Jwt:Key" "<at-least-32-characters-long-secret>"
  ```
- **Run API:** from `backend/src/LostAndFound.Api/`:
  ```bash
  ASPNETCORE_ENVIRONMENT=Development dotnet run
  ```
  `SeedData` auto-applies EF migrations on startup (3 roles + default Admin `admin@haramaya.edu.et` / `ChangeMe@123`, change before any shared demo). In Development, `DemoDataSeeder` also seeds demo accounts, categories, locations, and sample reports idempotently (see [`docs/demo-data.md`](../docs/demo-data.md)).
- **Build solution:** from `backend/`, `dotnet build` (builds both the API project and the test project in `LostAndFound.sln`).
- **Swagger:** open `/swagger` (URL printed by `dotnet run`) → `POST /api/auth/login` → copy `data.token` → **Authorize** → paste token.
- **Testing:** from `backend/`, run `dotnet test LostAndFound.sln` — 71 tests (58 HTTP integration tests and 13 direct service tests). Latest verified result: 71 passed, 0 failed, 0 skipped. Integration tests boot the API through `WebApplicationFactory<Program>` with temporary SQLite databases.
- **Uploaded photos:** served from `/uploads/lost-photos/` (only real JPEG/PNG bytes up to 2 MB accepted; `/uploads` is still public static content, documented limitation).
- **JWT config:** `Jwt:Issuer`/`Jwt:Audience` required; `Jwt:Key` required with ≥ 32 UTF-8 bytes and validated fail-fast at startup. Tokens are revalidated against the live user/role on every request, so deactivation and role changes take effect immediately.
- **Deployment config:** set `Cors:AllowedOrigins` to the frontend origin; it is empty by default. Set `Https:Enabled=true` to enable HTTPS redirection/HSTS outside Development. Production per-IP limits cover auth (30/min), report/claim submissions (10/min), and admin writes (20/min).

---

## 🧭 Endpoint Map (see [`docs/api-contract.md`](../docs/api-contract.md) for full schemas)

| User Story | Method & Endpoint | Access |
| :--- | :--- | :--- |
| US-01 | `POST /api/auth/register` | Public |
| US-02 | `POST /api/auth/login` | Public |
| — | `GET/PATCH /api/auth/me` · `POST /api/auth/change-password` | Any authenticated role |
| — | `GET /api/reference/categories` · `GET /api/reference/locations` | Any authenticated role |
| US-03 | `POST /api/lost-reports` (multipart/form-data) | Campus User only |
| US-04 | `POST /api/found-items` | Campus User only |
| US-05 | `GET /api/lost-reports` · `GET/PUT /api/lost-reports/{id}` · `PUT /api/lost-reports/{id}/photo` · `DELETE /api/lost-reports/{id}/photo` · `PATCH /api/lost-reports/{id}/cancel` | Campus User — owner only; report must be Open for edits, photo changes, and cancel |
| US-06 | `GET /api/found-items` · `GET /api/found-items/{id}` | Authenticated (any role) |
| — | `PUT/DELETE /api/found-items/{id}` | Authenticated reporter — `Pending Verification` only |
| US-07 | `GET /api/officer/found-items/pending` · `GET /api/officer/found-items` · `GET /api/officer/found-items/{id}` · `PATCH .../verify` · `PATCH .../reject` | Lost & Found Officer |
| US-08 | `GET /api/officer/found-items/{id}/suggested-matches` · `POST/GET /api/officer/matches` · `GET /api/officer/matches/{id}` | Lost & Found Officer |
| US-09 | `POST /api/claims` · `DELETE /api/claims/{id}` (withdraw pending) | Campus User only |
| US-10 | `GET /api/officer/claims/pending` · `GET /api/officer/claims/approved?readyOnly=` · `PATCH .../approve` · `PATCH .../reject` | Lost & Found Officer |
| US-11 | `POST/GET /api/officer/handovers` · `GET /api/officer/handovers/{id}` | Lost & Found Officer |
| US-12 | `GET /api/my-activity` · `GET /api/notifications?isRead=&page=&pageSize=` · `GET /api/notifications/unread-count` · `PATCH /api/notifications/{notificationId}/read` · `PATCH /api/notifications/read-all` | Authenticated (any role; own records/notifications only) |
| US-13 | `GET/POST /api/admin/categories` · `PUT/DELETE /api/admin/categories/{id}` · `GET/POST /api/admin/locations` · `PUT/DELETE /api/admin/locations/{id}` · `GET/POST /api/admin/users` · `PATCH /api/admin/users/{id}` · `POST /api/admin/users/{id}/reset-password` · `GET /api/admin/roles` · `GET /api/audit?action=&entityType=&userId=&from=&to=&page=&pageSize=` | System Administrator |
| US-14 | `GET /api/reports/summary?startDate=&endDate=` | Officer or System Administrator |

**Pagination:** Found search, lost-report list, officer inventory/matches/handovers, notifications, and audit return `PagedResult<T>` `{ items, totalCount, page, pageSize, totalPages }`. Standard lists and notifications default to `page=1&pageSize=12`; audit defaults to `page=1&pageSize=20`. Standard lists clamp page values; notification and audit callers should send `page >= 1` and `pageSize` from 1 to 100.

**Response envelope:** JSON API responses use `{ success, message, data, errors }` for success and errors, including `401`/`403` and model-validation failures. Health responses use the same envelope. Photo URLs return image bytes.

**Health routes:** `GET /health`, `/health/live`, and `/health/ready` are public. They return `200` when healthy and `503` when selected checks are unhealthy; these routes are not currently listed in generated Swagger.

---

## 📝 Maintaining Docs & Swagger Consistency

1. Change `docs/api-contract.md` first for any route/field/status change, then update code.
2. Keep XML `<summary>` / `<remarks>` comments and `[ProducesResponseType(...)]` on every controller action — Swagger reads them via the generated `LostAndFound.Api.xml` file (`GenerateDocumentationFile` in the `.csproj`).
3. Put XML docs on new/updated DTO properties so field descriptions and constraints appear in Swagger schemas.
4. Run the API in Development and verify `/swagger` before opening a PR into `backend`.

---

## 📂 Backend Structure

```text
backend/
├── LostAndFound.sln
├── database/
│   └── 01_initial_migration.sql          # Initial SQLite schema snapshot; current schema is maintained by EF migrations
├── src/
│   └── LostAndFound.Api/
│       ├── Controllers/                  # HTTP endpoints only (no business logic)
│       │   ├── AuthController.cs         # US-01, US-02 + profile/password
│       │   ├── ReferenceController.cs    # Active category/location options (any authenticated role)
│       │   ├── ReportingController.cs    # US-03, US-04
│       │   ├── LostReportsController.cs  # US-05 list/detail/edit/cancel
│       │   ├── FoundItemsController.cs   # US-06 search/detail + pending edit/withdraw
│       │   ├── ClaimsController.cs       # US-09 submit/withdraw
│       │   ├── MyActivityController.cs   # US-12
│       │   ├── OfficerController.cs      # US-07, US-08, US-10, US-11 + inventory/matches/handover history
│       │   ├── AdminController.cs        # US-13 categories & locations
│       │   ├── AdminUsersController.cs   # US-13 users/roles/reset-password
│       │   ├── AuditController.cs        # Administrator audit query
│       │   ├── NotificationController.cs # Caller-scoped in-app notifications
│       │   └── ReportsController.cs      # US-14
│       │
│       ├── Data/                         # Database setup & migrations
│       │   ├── AppDbContext.cs           # 11 runtime tables, 18 FKs, CHECKs, filtered unique indexes
│       │   ├── SeedData.cs               # Auto-migrates, seeds 3 Roles + default Admin
│       │   ├── DemoDataSeeder.cs         # Development-only idempotent demo data
│       │   └── Migrations/               # EF Core generated migration
│       │
│       ├── Models/                       # 9 core entities plus AuditEvent and Notification
│       │   ├── Role.cs, User.cs, ItemCategory.cs, CampusLocation.cs
│       │   ├── LostReport.cs, FoundItem.cs, Match.cs, Claim.cs
│       │   └── Handover.cs, AuditEvent.cs, Notification.cs
│       │
│       ├── DTOs/                         # Request/Response shapes (never expose PasswordHash / PrivateDetails)
│       │   ├── Common/                   # ApiResponse<T>, PagedResult<T>
│       │   ├── Auth/                     # US-01, US-02 + profile/password
│       │   ├── Reference/                # Active category/location option DTOs
│       │   ├── Reporting/                # US-03, US-04
│       │   ├── LostReports/              # US-05 list/detail/edit/cancel
│       │   ├── FoundItems/               # US-06 search/detail + pending edit
│       │   ├── Claims/                   # US-09 submit/withdraw
│       │   ├── Officer/                  # US-07, US-08, US-10, US-11 + inventory/matches/handover DTOs
│       │   ├── Dashboard/                # US-12
│       │   ├── Admin/                    # US-13
│       │   ├── Audit/                    # Audit event response/query DTOs
│       │   ├── Notification/             # Notification DTO
│       │   └── Reports/                  # US-14
│       │
│       ├── Services/                     # Business rules, validations & DB transactions
│       │   ├── Interfaces/               # IAuthService.cs, IClaimService.cs, etc.
│       │   ├── AuthService.cs            # US-01, US-02 + profile/password (Yihune)
│       │   ├── ReferenceService.cs       # Active category/location options for all roles
│       │   ├── ReportingService.cs       # US-03, US-04 + photo magic-byte validation (Burka)
│       │   ├── LostReportService.cs      # US-05 list/detail/edit/cancel (Burka)
│       │   ├── FoundItemService.cs       # US-06 search/detail + pending edit/withdraw (Burka)
│       │   ├── OfficerService.cs         # US-07, US-08 (Burka) · US-10, US-11 + inventory/matches/handover receipts (Yihune)
│       │   ├── ClaimService.cs           # US-09 submit/withdraw + reservation rules (Burka)
│       │   ├── MyActivityService.cs      # US-12 post-handover-aware dashboard (Yihune)
│       │   ├── AdminService.cs           # US-13 categories & locations (Burka)
│       │   ├── AdminUserService.cs       # US-13 users/roles/reset-password (Burka)
│       │   ├── ReportService.cs          # US-14 (Yihune)
│       │   ├── AuditService.cs           # Audit event queries and logging
│       │   └── NotificationService.cs    # In-app list/read/count operations
│       │
│       ├── Helpers/                      # Small reusable utilities
│       │   ├── JwtTokenHelper.cs         # Generates signed JWT with UserId, Email, Role claims
│       │   ├── ReferenceCodeHelper.cs    # Generates LR-YYYY-XXXXXX / FI-YYYY-XXXXXX
│       │   ├── PaginationHelper.cs       # Page/pageSize clamps + safe skip + totalPages
│       │   ├── ReferenceValidationHelper.cs # Shared category/location 404/400 checks
│       │   ├── ClaimsPrincipalExtensions.cs # User.GetUserId()
│       │   ├── DbUpdateExceptionExtensions.cs # SQLite UNIQUE violation detection
│       │   ├── SwaggerAuthorizationFilter.cs  # Appends access/role notes to Swagger
│       │   └── AppException.cs           # Typed business error -> GlobalExceptionMiddleware
│       │
│       ├── Middleware/                   # Error, audit action, correlation ID, security headers
│       │   ├── GlobalExceptionMiddleware.cs
│       │   ├── AuditActionFilter.cs
│       │   ├── CorrelationIdMiddleware.cs
│       │   └── SecurityHeadersMiddleware.cs
│       │
│       ├── Uploads/
│       │   └── lost-photos/              # Stored lost report photos (ignored in .gitignore)
│       │
│       ├── Program.cs                    # DI, SQLite, JWT events, CORS, Swagger + XML docs, Static Files, seeding
│       ├── LostAndFound.Api.csproj       # Packages + GenerateDocumentationFile for Swagger
│       └── appsettings.json              # SQLite connection string, JWT issuer/audience/expiry
│
└── tests/
    └── LostAndFound.Tests/               # xUnit integration tests (WebApplicationFactory + temp SQLite)
        ├── ApiFactory.cs                 # Boots API in Development with isolated DB + test JWT config
        ├── TestHelpers.cs                # Login/JSON/multipart/reference-data helpers
        ├── AuthTests.cs                  # US-01/02, 401/403/404/405 envelopes
        ├── ReportingTests.cs             # US-03–US-06
        ├── OfficerWorkflowTests.cs       # US-07–US-11 end-to-end
        ├── AdminAndReportsTests.cs       # US-12–US-14
        ├── P0FixesTests.cs               # Reference, validation dates, live tokens, list/detail/inventory/matches/approved/handover, upload signature, pagination
        └── ServiceModuleTests.cs          # 13 direct service tests, including audit and notifications
```
