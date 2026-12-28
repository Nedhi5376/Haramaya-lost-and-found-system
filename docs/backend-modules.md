# Backend Modules, Operations & Feature Guide

**Project:** Haramaya University — Lost & Found Item Management System (Group 20)  
**Scope:** Backend (`backend/src/LostAndFound.Api`) — modules, operations, business rules, and how each feature works  
**Related docs:** [`api-contract.md`](./api-contract.md) (request/response contract) · [`demo-data.md`](./demo-data.md) (seeded accounts/data) · [`../backend/README.md`](../backend/README.md) (setup & structure) · `/swagger` (live OpenAPI in Development)

> **Verification status:** Automated integration tests in `backend/tests/LostAndFound.Tests/` (`dotnet test`: **22/22 passed**) cover US-01–US-14 happy paths, role/ownership restrictions, validation, conflicts, and error envelopes against the real API with an isolated temporary SQLite database per test class. Swagger exposes all 28 operations with summaries, roles, request schemas, and response codes.

---

## 1. Architecture at a Glance

```text
HTTP request
   │
   ▼
GlobalExceptionMiddleware ──► catches AppException / unhandled errors → ApiResponse error envelope
   │
   ▼
JWT Authentication (Program.cs) ──► validates Bearer token; 401/403 returned in ApiResponse envelope
   │
   ▼
Authorization ([Authorize] / [Authorize(Roles = "...")])
   │
   ▼
Controller (thin HTTP layer) ──► model binding/validation → calls Service → wraps result in ApiResponse<T>
   │
   ▼
Service (business rules, ownership checks, state transitions, DB transactions) ──► AppDbContext (EF Core / SQLite)
```

**Shared building blocks**

| Piece | Location | Responsibility |
| :--- | :--- | :--- |
| `Program.cs` | `backend/src/LostAndFound.Api/Program.cs` | DI registration, SQLite `AppDbContext`, JWT auth + 401/403 envelope events, CORS, Swagger + XML docs, static `/uploads`, model-validation envelope, startup migration/seeding |
| `ApiResponse<T>` | `DTOs/Common/ApiResponse.cs` | Every success/error response: `{ success, message, data, errors }` |
| `PagedResult<T>` | `DTOs/Common/PagedResult.cs` | `{ items, totalCount, page, pageSize }` |
| `GlobalExceptionMiddleware` | `Middleware/GlobalExceptionMiddleware.cs` | Converts `AppException` to its status/message and unexpected exceptions to safe `500` |
| `AppException` | `Helpers/AppException.cs` | Typed business error with HTTP status code and optional field errors |
| `JwtTokenHelper` | `Helpers/JwtTokenHelper.cs` | Issues HS256 JWT with `sub` = userId, `email`, role claim, issuer/audience from config, expiry from `Jwt:ExpiryHours` (24h) |
| `ReferenceCodeHelper` | `Helpers/ReferenceCodeHelper.cs` | Generates `LR-YYYY-XXXXXX` / `FI-YYYY-XXXXXX` (6 random digits) |
| `AppDbContext` | `Data/AppDbContext.cs` | 9 tables, 16 FKs (`ON DELETE NO ACTION`), CHECK constraints, filtered unique indexes |
| `SeedData` | `Data/SeedData.cs` | Auto-migrates DB; seeds 3 roles and default admin (`admin@haramaya.edu.et` / `ChangeMe@123`) |
| `DemoDataSeeder` | `Data/DemoDataSeeder.cs` | Development-only idempotent demo users, categories, locations, reports (ids `LR-DEMO-*`, `FI-DEMO-*`) |

### Role Model

| Role string | Capabilities |
| :--- | :--- |
| `Campus User` | Register/login, create lost/found reports, edit/cancel own Open lost reports, search Available found items, submit claims, view own activity |
| `Lost & Found Officer` | Everything a logged-in user can do for reporting/search/activity, plus pending verification queue, verify/reject, matching, claim review/approve/reject, handover, summary reports |
| `System Administrator` | Admin users & reference-data CRUD, summary reports; also authenticated reporting/search/activity |

> `POST /api/claims` is restricted to `Campus User` only. Other role-restricted routes return `403` envelope. All other protected routes accept any authenticated role unless noted.

---

## 2. Domain Model & Lifecycles

**Tables (9):** `Roles`, `Users`, `ItemCategories`, `CampusLocations`, `LostReports`, `FoundItems`, `Matches`, `Claims`, `Handovers`.

```text
Role 1──* User
User 1──* LostReport   ItemCategory 1──* LostReport   CampusLocation 1──* LostReport
User 1──* FoundItem    ItemCategory 1──* FoundItem    CampusLocation 1──* FoundItem
LostReport 1──0..1 Match 0..1──1 FoundItem
User 1──* Claim (claimant)      User 0..1──* Claim (reviewer)
FoundItem 1──* Claim            Claim 1──0..1 Handover
User 1──* Match (matched by)    User 1──* Handover (handed by)
```

**Status lifecycles**

| Entity | Allowed statuses | Transitions implemented |
| :--- | :--- | :--- |
| `LostReport` | `Open`, `Matched`, `Resolved`, `Cancelled` | `Open → Matched` (officer confirms match); `Open → Cancelled` (owner cancels); `Matched → Resolved` (handover of matched found item); `Matched/Cancelled/Resolved` cannot be edited/cancelled |
| `FoundItem` | `Pending Verification`, `Available`, `Claimed`, `Returned`, `Rejected` | created `Pending Verification`; officer verify → `Available` (+ storage bin); officer reject → `Rejected` (+ note); claim approve → `Claimed`; handover → `Returned` |
| `Claim` | `Pending`, `Approved`, `Rejected` | submitted `Pending`; officer approve → `Approved` (others pending on same item auto-`Rejected`); officer reject → `Rejected` (+ reason) |
| `Match` / `Handover` | created once | unique indexes enforce one match per lost report/found item and one handover per claim; claim approval enforces one approved claim per item and one active claim per user/item |

**Database-guard rules (`AppDbContext`)**
- `Users.Email`, `LostReports.ReferenceCode`, `FoundItems.ReferenceCode`, category/location names are unique.
- CHECK constraints enforce allowed status values, claim proof length ≥ 15, claim review workflow fields, found-item verification workflow fields, and lost-report photo metadata consistency (JPG/PNG, 1–2,097,152 bytes).
- Partial unique indexes: `UX_Claims_ActivePerUser` on `(FoundItemId, ClaimantUserId)` where `Status IN ('Pending','Approved')`; `UX_Claims_OneApproved` on `FoundItemId` where `Status = 'Approved'`; unique `Matches(LostReportId)`, `Matches(FoundItemId)`, `Handovers(ClaimId)`.
- Services translate unique-index `DbUpdateException` conflicts into `409 Conflict` messages.

---

## 3. Modules & Operations

### 3.1 Authentication Module — US-01, US-02
**Files:** `Controllers/AuthController.cs`, `Services/AuthService.cs`, `Services/Interfaces/IAuthService.cs`, `Helpers/JwtTokenHelper.cs`, `DTOs/Auth/AuthDtos.cs`

**Purpose:** Self-service Campus User registration and JWT login for all roles. No protected route works without a valid token.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `POST /api/auth/register` | Public | `201` + `UserSummaryDto` | `400` validation envelope (fullName/email/phone required, email format, password ≥ 8); `409` `"Email is already registered."` |
| `POST /api/auth/login` | Public | `200` + `{ token, expiresAt, user }` | `400` validation; `401` `"Invalid email or password."` (wrong password, unknown email, or `IsActive = false`) |

**How it works**
- Register normalizes email to trimmed lowercase, always assigns the `Campus User` role, hashes password with BCrypt, stores `IsActive = true`, returns safe summary (no password hash).
- Login loads the user with role, rejects inactive accounts and mismatched BCrypt passwords with the same generic `401` message, then `JwtTokenHelper` signs a token containing `sub` (userId), `email`, and `ClaimTypes.Role` = role name, expiring after `Jwt:ExpiryHours` (default 24h).
- Protected controllers parse `sub` (fallback `ClaimTypes.NameIdentifier`) into the caller's userId; non-numeric token → `401` `"Invalid user token."`.
- `Program.cs` JWT events write `401`/`403` responses in the standard `ApiResponse` envelope (`401` `"Authentication is required, or the token is invalid or expired."`; `403` `"You do not have permission to access this resource."`).

---

### 3.2 Reporting Module — US-03, US-04
**Files:** `Controllers/ReportingController.cs`, `Services/ReportingService.cs`, `Services/Interfaces/IReportingService.cs`, `DTOs/Reporting/ReportingDtos.cs`

**Purpose:** Create lost report (with optional photo) and found item report (queued for officer verification).

| Operation | Access | Content type | Success | Main errors |
| :--- | :--- | :--- | :--- | :--- |
| `POST /api/lost-reports` | Any authenticated role | `multipart/form-data` | `201` + `LostReportResponseDto` | `400` future date / invalid photo type or > 2 MB / inactive reference / missing fields; `404` category or location not found |
| `POST /api/found-items` | Any authenticated role | `application/json` | `201` + `FoundItemResponseDto` | `400` future date / inactive reference / missing fields; `404` category or location not found |

**How it works**
- Shared reference validation (`EnsureActiveReferencesAsync`): both category and location must exist (else `404` `"Selected category does not exist or is inactive."` / location equivalent) and be active (else `400` same message).
- Lost report: rejects `dateLost` after today (`400` `"Date lost cannot be in the future."`). Optional photo: client `Content-Type` must be `image/jpeg` or `image/png` (`400` `"Only JPG and PNG images are allowed."`), size ≤ 2 MB (`400` `"Photo size must be 2 MB or less."`); stored as `Uploads/lost-photos/{guid}.{png|jpg}` and exposed as `/uploads/lost-photos/...` (DB metadata: path/contentType/size). If DB save fails, the uploaded file is deleted. Status starts `Open`; reference `LR-YYYY-XXXXXX`.
- Found item: trims text, stores `privateDetails` only when non-blank; status starts `Pending Verification` (hidden from public search until verified); reference `FI-YYYY-XXXXXX`. Response DTO intentionally omits `privateDetails`.
- Reference-code generation retries up to 10 times when the random code already exists (lost reports / found items) before failing with `500`; the unique DB index remains the final guard.
- Both set `CreatedAt`/`UpdatedAt` to UTC now.

---

### 3.3 Lost Report Lifecycle Module — US-05
**Files:** `Controllers/LostReportsController.cs`, `Services/LostReportService.cs`, `Services/Interfaces/ILostReportService.cs`, `DTOs/LostReports/LostReportDtos.cs`

**Purpose:** Owner can edit or cancel their own lost report while it is still `Open`.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `PUT /api/lost-reports/{id}` | Authenticated, owner only | `200` + `UpdatedLostReportResponseDto` (includes `updatedAt`) | `400` validation/future date/inactive ref; `403` `"You can only modify your own lost reports."`; `404` report/category/location not found; `409` `"Matched or resolved reports cannot be modified."` |
| `PATCH /api/lost-reports/{id}/cancel` | Authenticated, owner only | `200` + `{ lostReportId, status: "Cancelled", updatedAt }` | `401`, `403`, `404`, `409` (status not `Open`) |

**How it works**
- Loads report → checks existence → checks `ReporterUserId == caller` → checks `Status == "Open"` → validates date not future, non-blank title/description (DTO also enforces max lengths 100/1000), and active category/location.
- Edit mutates fields and `UpdatedAt = UTC now`; cancel only flips status to `Cancelled` and updates `UpdatedAt`. Existing photo is preserved on edit (no photo replacement endpoint).

---

### 3.4 Found Item Search Module — US-06
**Files:** `Controllers/FoundItemsController.cs`, `Services/FoundItemService.cs`, `Services/Interfaces/IFoundItemService.cs`, `DTOs/FoundItems/FoundItemDtos.cs`

**Purpose:** Public (authenticated) browse/search of verified `Available` found items.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/found-items` | Any authenticated role | `200` + `PagedResult<PublicFoundItemDto>` | `400` `"Start date must be on or before end date."` when `fromDate > toDate`; `401` |

**Query parameters:** `keyword` (case-insensitive match on title, public description, reference code), `categoryId`, `locationId`, `fromDate`, `toDate` (inclusive on `DateFound`), `page` (default 1, min 1), `pageSize` (default 12, clamped 1–100).

**How it works**
- Base query filters `Status == "Available"` only (pending/rejected/claimed/returned never appear).
- Applies optional filters; counts total; orders by `DateFound` desc then `FoundItemId` desc; skips/takes page; projects to `PublicFoundItemDto` with category/location names.
- `privateDetails` is never part of the selected DTO.

---

### 3.5 Claims Module — US-09
**Files:** `Controllers/ClaimsController.cs`, `Services/ClaimService.cs`, `Services/Interfaces/IClaimService.cs`, `DTOs/Claims/ClaimDtos.cs`

**Purpose:** A Campus User submits proof of ownership for an `Available` found item.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `POST /api/claims` | `Campus User` only | `201` + `{ claimId, foundItemId, status: "Pending", submittedAt }` | `400` proof `< 15` or `> 1000` chars, missing phone or phone `> 25`; `403` non-Campus role; `404` item not found; `409` `"Claims can only be submitted for available items."`; `409` `"You already have an active claim for this item."` |

**How it works**
- Validates trimmed proof length 15–1000 and contact phone required ≤ 25.
- Loads found item (must exist and be `Available`; other states conflict).
- Pre-checks for an existing `Pending`/`Approved` claim by same user on same item, then inserts `Pending` claim at UTC now. The partial unique index `UX_Claims_ActivePerUser` is a second guard; a race-condition `DbUpdateException` is mapped to the same `409` message.

---

### 3.6 Officer Verification & Queue — US-07
**Files:** `Controllers/OfficerController.cs`, `Services/OfficerService.cs`, `DTOs/Officer/OfficerVerificationDtos.cs`

**Purpose:** Officer reviews user-submitted found items (including `privateDetails`) and publishes or rejects them.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/officer/found-items/pending` | Officer | `200` list `PendingFoundItemDto` ordered oldest first | `401`, `403` |
| `PATCH /api/officer/found-items/{id}/verify` | Officer | `200` `{ foundItemId, status: "Available", storageBinCode, checkedByUserId, checkedAt }` | `400` `"Storage location code is required."` / > 40 chars; `404`; `409` `"Only items pending verification can be verified."` |
| `PATCH /api/officer/found-items/{id}/reject` | Officer | `200` `{ foundItemId, status: "Rejected", rejectionNote, checkedByUserId, checkedAt }` | `400` `"Rejection note is required."` / > 500 chars; `404`; `409` `"Only items pending verification can be rejected."` |

**How it works**
- Queue returns every `Pending Verification` item with private details and reporter name.
- Verify requires trimmed bin code; sets status `Available`, bin, checker id/time; clears rejection note.
- Reject requires trimmed note; sets status `Rejected`, note, checker id/time, clears storage bin. DB CHECK constraints enforce this workflow shape.
- Once processed, item cannot be verified/rejected again (`409`).

---

### 3.7 Matching Module — US-08
**Files:** `Controllers/OfficerController.cs`, `Services/OfficerService.cs`, `DTOs/Officer/OfficerOperationsDtos.cs`

**Purpose:** Officer finds candidate lost reports for a found item and confirms a one-to-one match.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/officer/found-items/{id}/suggested-matches` | Officer | `200` ranked `SuggestedMatchDto[]` | `401`, `403`, `404` found item not found |
| `POST /api/officer/matches` | Officer | `201` `{ matchId, lostReportId, foundItemId, lostReportStatus: "Matched", matchedAt }` | `401`, `403`, `404` report/item not found, `409` status/already-matched conflicts |

**How it works**
- Suggestions: verify found item exists, then load unmatched `Open` lost reports in the same category (with category/location). Score = `50` (same category) + `30` (same location) + `max(0, 20 - |DateFound - DateLost| days)`; sorted by score desc then date gap asc.
- Confirm match runs in a transaction: validates both records exist, lost report is not `Resolved`/`Cancelled` and not already matched, found item is `Available` and unmatched; inserts `Match` with `MatchedByUserId`, sets lost report status `Matched`, commits. Unique constraints on `Match.LostReportId`/`FoundItemId` backstop races (`409`).

---

### 3.8 Claim Review Module — US-10
**Files:** `Controllers/OfficerController.cs`, `Services/OfficerService.cs`, `DTOs/Officer/OfficerOperationsDtos.cs`

**Purpose:** Officer compares pending claims with item private details, approves one claimant, or rejects with a reason.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/officer/claims/pending` | Officer | `200` list `PendingClaimReviewDto` (claimant, proof, phone, item public + private details, bin) ordered oldest first | `401`, `403` |
| `PATCH /api/officer/claims/{id}/approve` | Officer | `200` `{ claimId, status: "Approved", itemStatus: "Claimed", autoRejectedCount, reviewedAt }` | `401`, `403`, `404` claim not found, `409` claim not pending / item not `Available` |
| `PATCH /api/officer/claims/{id}/reject` | Officer | `200` `{ claimId, status: "Rejected", rejectionReason, reviewedAt }` | `400` `"Rejection reason is required."` / > 500 chars; `401`, `403`, `404`, `409` not pending |

**How it works**
- Approve (transaction): claim must be `Pending` and its item `Available`; sets claim `Approved` + reviewer id/time; sets item `Claimed`; auto-rejects every other `Pending` claim on the item with reason `"Approved for another verified claimant."`; returns count. Unique index `UX_Claims_OneApproved` protects concurrency (`409`).
- Reject: validates reason, claim must be `Pending`; sets `Rejected`, reason, reviewer id/time.

---

### 3.9 Handover Module — US-11
**Files:** `Controllers/OfficerController.cs`, `Services/OfficerService.cs`, `DTOs/Officer/OfficerOperationsDtos.cs`

**Purpose:** Officer records physical handover of an approved claim's item with ID verification and traceability.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `POST /api/officer/handovers` | Officer | `201` `{ handoverId, claimId, itemStatus: "Returned", lostReportStatus, handedOverAt }` | `400` missing/too-long `idDocumentType` (≤ 50), `idDocumentNumber` (≤ 60), `notes` (≤ 500); `401`, `403`, `404` claim not found; `409` `"An approved claim is required before handover."` · `409` `"Handover has already been recorded for this item."` |

**How it works**
- Transaction: load claim with Handover, FoundItem, and `FoundItem.Match.LostReport`.
- Requires an existing claim, no existing handover and item not already `Returned`, claim `Approved`, and item `Claimed`; otherwise `409`.
- Creates `Handover` with officer id, doc type/number, notes, UTC timestamp; sets item `Returned`; if the item is matched to a lost report that is not `Cancelled`, sets that report `Resolved` and returns its status (otherwise `lostReportStatus = null`). Unique index on `Handovers(ClaimId)` backstops concurrent submission (`409`).

---

### 3.10 Personal Activity Dashboard — US-12
**Files:** `Controllers/MyActivityController.cs`, `Services/MyActivityService.cs`, `Services/Interfaces/IMyActivityService.cs`, `DTOs/Dashboard/MyActivityDtos.cs`

**Purpose:** One call returns the logged-in user's three dashboard tabs, strictly scoped to their own records.

| Operation | Access | Success | Errors |
| :--- | :--- | :--- | :--- |
| `GET /api/my-activity` | Any authenticated role | `200` `{ lostReports, foundReports, claims }` | `401` |

**How it works**
- `lostReports`: user's reports newest first, each with category/location names, status, `isMatched = (Match != null)`, and `matchNotice` text when matched.
- `foundReports`: user's submitted found items newest first with status/category/location.
- `claims`: user's claims newest first; `storageBinCode` and `pickupInstructions` (fixed office-pickup instruction) only when `Approved`; `rejectionReason` only when `Rejected`.
- Never includes `privateDetails`, `passwordHash`, or other users' data.

---

### 3.11 Admin Reference Data — US-13
**Files:** `Controllers/AdminController.cs`, `Services/AdminService.cs`, `Services/Interfaces/IAdminService.cs`, `DTOs/Admin/RefDataDtos.cs`

**Purpose:** System Administrator maintains categories and campus locations used by all reporting/filtering forms.

| Operation | Request body | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/admin/categories` | — | `200` all categories incl. inactive (`categoryId`, `name`, `isActive`, `createdAt`) | `401`, `403` |
| `POST /api/admin/categories` | `{ name }` (required, ≤ 100) | `201` created category | `400`, `409` `"Name already exists."` |
| `PUT /api/admin/categories/{id}` | `{ name, isActive? }` | `200` updated category | `400`, `404` `"Category not found."`, `409` `"Name already exists."` |
| `DELETE /api/admin/categories/{id}` | — | `200` deleted | `404`, `409` `"Category is in use and cannot be deleted. Deactivate it instead."` |
| `GET /api/admin/locations` | — | `200` all locations incl. inactive (`locationId`, `name`, `isActive`, `createdAt`) | `401`, `403` |
| `POST /api/admin/locations` | `{ name }` (required, ≤ 120) | `201` created location | `400`, `409` `"Name already exists."` |
| `PUT /api/admin/locations/{id}` | `{ name, isActive? }` | `200` updated location | `400`, `404` `"Location not found."`, `409` `"Name already exists."` |
| `DELETE /api/admin/locations/{id}` | — | `200` deleted | `404`, `409` `"Location is in use and cannot be deleted. Deactivate it instead."` |

**How it works**
- All routes require `System Administrator`.
- Names are trimmed, required, max length enforced by DataAnnotations and service checks; duplicates detected case-insensitively (`ToLower()`) against other records (excluding self on update) → `409`.
- Creates start `IsActive = true`; update leaves `isActive` unchanged when omitted.
- Delete checks existence then blocks if referenced by any `LostReport` or `FoundItem` (categories and locations respectively); otherwise deletes.

---

### 3.12 Admin Users — US-13
**Files:** `Controllers/AdminUsersController.cs`, `Services/AdminUserService.cs`, `Services/Interfaces/IAdminUserService.cs`, `DTOs/Admin/AdminUserDtos.cs`

**Purpose:** Administrator lists accounts and changes role or active status.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/admin/users` | System Administrator | `200` users newest first (`userId`, `fullName`, `email`, `phoneNumber`, `roleId`, `roleName`, `isActive`, `createdAt`; never `passwordHash`) | `401`, `403` |
| `PATCH /api/admin/users/{id}` | System Administrator | `200` updated user same shape | `400` `"Selected role does not exist."`; `401`, `403`; `404` `"User not found."`; `409` `"At least one active System Administrator account must remain."` |

**How it works**
- Optional `roleId` validated against `Roles`; optional `isActive` updates the flag. Omitted fields remain unchanged. Deactivated users fail login with `401`.
- **Last-admin guard:** if the target user is an active System Administrator and the update would deactivate them or move them to another role, the service checks for another active System Administrator; if none exists it returns `409` `"At least one active System Administrator account must remain."` (so an admin also cannot lock themselves out when they are the only admin).

---

### 3.13 Reports Module — US-14
**Files:** `Controllers/ReportsController.cs`, `Services/ReportService.cs`, `Services/Interfaces/IReportService.cs`, `DTOs/Reports/ReportDtos.cs`

**Purpose:** Officers and administrators generate summary KPIs, category/location breakdowns, and aging unclaimed items with optional date range.

| Operation | Access | Success | Errors |
| :--- | :--- | :--- | :--- |
| `GET /api/reports/summary?startDate=&endDate=` | Officer or System Administrator | `200` `SummaryReportDto` | `400` `"Start date must be on or before end date."`; `401`; `403` |

**How it works**
- Query filters (inclusive) apply to `LostReports.DateLost` and `FoundItems.DateFound` when provided.
- Metrics: `totalLostReports` (filtered lost reports); `totalVerifiedFoundItems` (filtered found items with status `Available`, `Claimed`, or `Returned`); `totalReturnedItems` (`Returned`); `totalPendingItems` (`Pending Verification`); `recoveryRatePercent` = returned / verified × 100 rounded to 2 decimals (`0` if no verified).
- `byCategory` / `byLocation`: distinct names from filtered lost reports + verified found items (case-insensitive), sorted alphabetically, with lost/found/returned counts.
- `agingUnclaimedItems`: all currently `Available` items with `DateFound` older than 30 days (UTC today), sorted by `daysSinceFound` desc then id; **not affected by date range**. Each row: `foundItemId`, `referenceCode`, `title`, `storageBinCode`, `dateFound`, `daysSinceFound`.

---

## 4. Cross-Cutting Behaviour

### Response & Error Conventions
- **Success:** `{ success: true, message, data, errors: null }` with `200` or `201`.
- **Business errors (`AppException`):** service throws message + status (`400/401/403/404/409`); `GlobalExceptionMiddleware` serializes `{ success: false, message, data: null, errors }` in camelCase.
- **Validation errors:** `[ApiController]` invalid `ModelState` is customized in `Program.cs` to `400` with field-keyed `errors`.
- **Auth errors:** JWT events produce `401`/`403` in the same envelope; missing role returns `403`, missing/invalid/expired token returns `401`.
- **Routing errors:** `UseStatusCodePages` wraps bare framework responses in the envelope — `404` `"Resource not found."`, `405` `"Method not allowed."`, `415` `"Unsupported media type."`, other status codes `"Request failed with status code {code}."`.
- **Unhandled exceptions:** logged server-side, returned to clients as `500` `"An unexpected error occurred. Please try again later."` — no stack traces/SQL/paths.

### Privacy Rules (`NFR-03`)
- `privateDetails` appears only in officer-only DTOs (`GET /api/officer/found-items/pending`, `GET /api/officer/claims/pending`); never in US-04/06/12 responses.
- `PasswordHash` is never mapped into any DTO.
- `/api/claims` is Campus User-only; `/api/officer/*` Officer-only; `/api/admin/*` Administrator-only; `/api/reports/*` Officer or Administrator.

### Reference Codes & Seeding
- Reference codes: `LR-YYYY-XXXXXX` / `FI-YYYY-XXXXXX` generated with `Random.Shared.Next(0, 1_000_000)`.
- Startup: `SeedData.InitializeAsync` runs `Database.MigrateAsync()` (auto-creates/updates SQLite), seeds 3 roles + default admin; in Development only, `DemoDataSeeder.InitializeAsync` adds demo users/categories/locations/sample lost & found records idempotently.

---

## 5. Endpoint Quick Reference (28 operations)

| US | Method & Route | Role | Module |
| :--- | :--- | :--- | :--- |
| US-01 | `POST /api/auth/register` | Public | Auth |
| US-02 | `POST /api/auth/login` | Public | Auth |
| US-03 | `POST /api/lost-reports` | Any authenticated | Reporting |
| US-04 | `POST /api/found-items` | Any authenticated | Reporting |
| US-05 | `PUT /api/lost-reports/{id}` | Authenticated owner | Lost Reports |
| US-05 | `PATCH /api/lost-reports/{id}/cancel` | Authenticated owner | Lost Reports |
| US-06 | `GET /api/found-items` | Any authenticated | Found Search |
| US-07 | `GET /api/officer/found-items/pending` | Officer | Officer Verification |
| US-07 | `PATCH /api/officer/found-items/{id}/verify` | Officer | Officer Verification |
| US-07 | `PATCH /api/officer/found-items/{id}/reject` | Officer | Officer Verification |
| US-08 | `GET /api/officer/found-items/{id}/suggested-matches` | Officer | Matching |
| US-08 | `POST /api/officer/matches` | Officer | Matching |
| US-09 | `POST /api/claims` | Campus User | Claims |
| US-10 | `GET /api/officer/claims/pending` | Officer | Claim Review |
| US-10 | `PATCH /api/officer/claims/{id}/approve` | Officer | Claim Review |
| US-10 | `PATCH /api/officer/claims/{id}/reject` | Officer | Claim Review |
| US-11 | `POST /api/officer/handovers` | Officer | Handover |
| US-12 | `GET /api/my-activity` | Any authenticated | Dashboard |
| US-13 | `GET /api/admin/categories` | Administrator | Admin Reference Data |
| US-13 | `POST /api/admin/categories` | Administrator | Admin Reference Data |
| US-13 | `PUT /api/admin/categories/{id}` | Administrator | Admin Reference Data |
| US-13 | `DELETE /api/admin/categories/{id}` | Administrator | Admin Reference Data |
| US-13 | `GET /api/admin/locations` | Administrator | Admin Reference Data |
| US-13 | `POST /api/admin/locations` | Administrator | Admin Reference Data |
| US-13 | `PUT /api/admin/locations/{id}` | Administrator | Admin Reference Data |
| US-13 | `DELETE /api/admin/locations/{id}` | Administrator | Admin Reference Data |
| US-13 | `GET /api/admin/users` | Administrator | Admin Users |
| US-13 | `PATCH /api/admin/users/{id}` | Administrator | Admin Users |
| US-14 | `GET /api/reports/summary` | Officer or Administrator | Reports |

---

## 6. How to Check Operations (Backend & Frontend)

1. From `backend/src/LostAndFound.Api/`, ensure `Jwt:Key` is set via `dotnet user-secrets`, then run `ASPNETCORE_ENVIRONMENT=Development dotnet run`.
2. Open `/swagger` — every operation shows summary, request schema/example fields, and all response codes; use `POST /api/auth/login` + **Authorize**.
3. Demo accounts (see [`demo-data.md`](./demo-data.md)):
   - Admin: `admin@haramaya.edu.et` / `ChangeMe@123`
   - Officer: `officer@haramaya.edu.et` / `Demo@123`
   - Campus Users: `abebe.demo@haramaya.edu.et` / `Demo@123`, `chaltu.demo@haramaya.edu.et` / `Demo@123`
4. Suggested end-to-end smoke flow: register/login → fetch reference data via admin → create lost report (multipart) → create found item → edit/cancel lost report → search found items → officer pending queue → verify/reject → suggestions + confirm match → submit claim (two users) → approve claim (auto-reject) → reject another claim → handover → my-activity → admin CRUD → summary report → check 401/403 envelopes.
5. **Automated verification:** from `backend/`, run `dotnet test` (22 xUnit integration tests using `WebApplicationFactory<Program>`, isolated temp SQLite per test class). Latest run: **22/22 passed** in ~4s.

---

## 7. Known Limitations & Analysis Notes

These are current implementation facts worth knowing before integration/demo; none break the verified flows.

| Area | Observation | Impact / Suggestion |
| :--- | :--- | :--- |
| Test coverage | `backend/tests/LostAndFound.Tests/` has 22 xUnit integration tests (all passing) covering US-01–US-14 happy paths and key error branches. No isolated unit tests exist for services yet. | Add unit tests for service edge cases (e.g., concurrency conflicts, upload rollback) as the code evolves. |
| Reference codes | `ReportingService` retries random 6-digit code generation up to 10 times when a code already exists; a race between check and insert can still hit the unique index. | Collision would surface as `500`; consider retrying on `DbUpdateException` or using a DB sequence. |
| Claims | No rule preventing a user from claiming a found item they themselves reported; only `Campus User` role enforced. | Consider blocking self-claims if required by SRS. |
| Suggested matches | Service returns candidates for any found item id regardless of current item status (e.g., already returned/rejected). | Filter to `Available`/unmatched items for cleaner UI behaviour. |
| Admin safety | Last-active-admin guard blocks deactivating/demoting the only active System Administrator (`409`). An admin can still change their own role/status when another active admin exists. | Acceptable; optionally block self-modification entirely. |
| Reports performance | `ReportService` loads filtered lost/found rows into memory for aggregation; aging query ignores date range. | Acceptable at demo scale; use DB-side `GroupBy`/aggregates as data grows. Document aging intention (currently "snapshot of items > 30 days old"). |
| Uploads | `/uploads` is unauthenticated static content and photo MIME is validated only from the client-provided `Content-Type`. | Validate magic bytes; protect uploads if sensitive; CORS is `AllowAnyOrigin` (fine for local dev). |
| Secrets | `Jwt:Key` must be set via user-secrets/env; default admin seed password `ChangeMe@123` is hardcoded for local setup. | Change admin password before any shared deployment; enforce stronger secret handling in production. |
| Errors | `SignIn`/`JwtBearer` and `UseStatusCodePages` now emit `ApiResponse` envelopes for auth failures and routing errors (`404`/`405`/`415`). HTTP `413`/`431` produced before middleware runs (e.g., oversized request bodies) may still be framework-generated. | Frontend should treat non-2xx JSON as `ApiResponse` when present, otherwise generic HTTP error. |
| Docs drift to watch | Root `README.md` still lists SQL Server while backend uses SQLite for local development. | Keep backend docs (`backend/README.md`, `api-contract.md`, this file) authoritative for API work. |
