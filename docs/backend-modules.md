# Backend Modules, Operations & Feature Guide

**Project:** Haramaya University — Lost & Found Item Management System (Group 20)  
**Scope:** Backend (`backend/src/LostAndFound.Api`) — modules, operations, business rules, and how each feature works  
**Related docs:** [`api-contract.md`](./api-contract.md) (request/response contract) · [`demo-data.md`](./demo-data.md) (seeded accounts/data) · [`../backend/README.md`](../backend/README.md) (setup & structure) · `/swagger` (live OpenAPI in Development)

> **Verification status:** `dotnet test LostAndFound.sln` passed **71 tests** on `backend` (`ed3b068`): 58 HTTP integration tests and 13 direct service tests. Coverage includes role/ownership restrictions, validation, conflicts, error envelopes, core user workflows, reports, audit, and notifications. Swagger lists the generated `/api` operations with access notes and declared response codes; health routes are documented separately in [`api-contract.md`](./api-contract.md). See [`gap-analysis.md`](./gap-analysis.md) for the module-by-module audit and deferred backlog.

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
| `Program.cs` | `backend/src/LostAndFound.Api/Program.cs` | DI registration, SQLite `AppDbContext`, JWT config fail-fast, live user/role revalidation on every validated token, 401/403 envelope events, CORS, Swagger + XML docs + access filter, static `/uploads`, model-validation envelope, startup migration/seeding |
| `ApiResponse<T>` | `DTOs/Common/ApiResponse.cs` | Every success/error response: `{ success, message, data, errors }` |
| `PagedResult<T>` | `DTOs/Common/PagedResult.cs` | `{ items, totalCount, page, pageSize, totalPages }` |
| `PaginationHelper` | `Helpers/PaginationHelper.cs` | Shared clamps: `page >= 1`, `pageSize` 1–100 (default 12), safe skip overflow |
| `ClaimsPrincipalExtensions` | `Helpers/ClaimsPrincipalExtensions.cs` | `User.GetUserId()` parses the JWT `sub`/`NameIdentifier` claim consistently |
| `DbUpdateExceptionExtensions` | `Helpers/DbUpdateExceptionExtensions.cs` | Detects SQLite UNIQUE constraint violations so duplicate races map to `409`, not `500` |
| `ReferenceValidationHelper` | `Helpers/ReferenceValidationHelper.cs` | Shared category/location existence (`404`) and active (`400`) validation |
| `SwaggerAuthorizationFilter` | `Helpers/SwaggerAuthorizationFilter.cs` | Appends `**Access:**` / role info to Swagger operation descriptions |
| `GlobalExceptionMiddleware` | `Middleware/GlobalExceptionMiddleware.cs` | Converts `AppException` to its status/message and unexpected exceptions to safe `500` |
| `AppException` | `Helpers/AppException.cs` | Typed business error with HTTP status code and optional field errors |
| `JwtTokenHelper` | `Helpers/JwtTokenHelper.cs` | Issues HS256 JWT with `sub` = userId, `email`, role claim, issuer/audience from config, expiry from `Jwt:ExpiryHours` (24h) |
| `ReferenceCodeHelper` | `Helpers/ReferenceCodeHelper.cs` | Generates `LR-YYYY-XXXXXX` / `FI-YYYY-XXXXXX` (6 random digits) |
| `AppDbContext` | `Data/AppDbContext.cs` | 11 runtime tables including audit and notifications; foreign keys use `ON DELETE NO ACTION`, with CHECK constraints and filtered unique indexes |
| `SeedData` | `Data/SeedData.cs` | Auto-migrates DB; seeds 3 roles and default admin (`admin@haramaya.edu.et` / `ChangeMe@123`) |
| `DemoDataSeeder` | `Data/DemoDataSeeder.cs` | Development-only idempotent demo users, categories, locations, reports (ids `LR-DEMO-*`, `FI-DEMO-*`) |

### Role Model

| Role string | Capabilities |
| :--- | :--- |
| `Campus User` | Register/login, profile/change-password, read reference options, create lost/found reports, list/detail/edit/cancel own lost reports, edit/withdraw own Pending Verification found report, search/view Available found items, submit/withdraw own Pending claims, view own activity |
| `Lost & Found Officer` | Everything an authenticated user can do for reference/reporting/search/activity, plus pending verification queue, verify/reject, found-item inventory/detail, matching + match records, claim review/approve/reject + approved-claim queue, handover + history/receipts, summary reports |
| `System Administrator` | Admin users (list/filter/create/update/reset password) & roles + reference-data CRUD, summary reports; also authenticated reference/reporting/search/activity |

> `POST/DELETE /api/claims` is restricted to `Campus User` only. Other role-restricted routes return `403` envelope. All other protected routes accept any authenticated role unless noted.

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
| `FoundItem` | `Pending Verification`, `Available`, `Claimed`, `Returned`, `Rejected` | created `Pending Verification` (reporter may edit or delete while still pending); deleted = withdrawn; officer verify → `Available` (+ storage bin); officer reject → `Rejected` (+ note); claim approve → `Claimed`; handover → `Returned` |
| `Claim` | `Pending`, `Approved`, `Rejected` | submitted `Pending` (claimant may delete while pending); officer approve → `Approved` (others pending on same item auto-`Rejected`); officer reject → `Rejected` (+ reason); handover does **not** add a status — completion is derived from `Handover` (`isHandedOver`, `handoverId`, `handedOverAt`) |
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
| `POST /api/auth/register` | Public | `201` + `UserSummaryDto` | `400` validation envelope (fullName/email/phone required, phone format 7–25, email format, password 8–72); `409` `"Email is already registered."` |
| `POST /api/auth/login` | Public | `200` + `{ token, expiresAt, user }` | `400` validation; `401` `"Invalid email or password."` (wrong password, unknown email, or `IsActive = false`) |
| `GET /api/auth/me` | Any authenticated role | `200` `UserProfileDto` (`userId`, `fullName`, `email`, `phoneNumber`, `roleId`, `roleName`, `isActive`, `createdAt`) | `401` |
| `PATCH /api/auth/me` | Any authenticated role | `200` updated `UserProfileDto` | `400` `"Provide at least one field to update."`, blank/too-long name, invalid phone; `401` |
| `POST /api/auth/change-password` | Any authenticated role | `200` `data: null` | `400` wrong current password, new password 8–72, same as current; `401` |

**How it works**
- Register normalizes email to trimmed lowercase, always assigns the `Campus User` role, hashes password with BCrypt, stores `IsActive = true`, returns safe summary (no password hash). Concurrent duplicate registrations are caught via the SQLite UNIQUE violation and mapped to `409`.
- Login loads the user with role, rejects inactive accounts and mismatched BCrypt passwords with the same generic `401` message, then `JwtTokenHelper` signs a token containing `sub` (userId), `email`, and `ClaimTypes.Role` = role name, expiring after `Jwt:ExpiryHours` (default 24h).
- **Startup JWT fail-fast:** `Program.cs` validates `Jwt:Issuer`, `Jwt:Audience`, and `Jwt:Key` (≥ 32 UTF-8 bytes) after building the app and throws a clear `InvalidOperationException` instead of failing at first login.
- **Live account revalidation:** the JWT `OnTokenValidated` event loads the live `User` + `Role` from the DB on every authenticated request. Missing/inactive user → `401` (via challenge envelope); active user gets a rebuilt principal whose role claim is the **current** DB role, so deactivation/demotion/promotion applies immediately without re-login.
- Protected controllers parse `sub` (fallback `ClaimTypes.NameIdentifier`) via `User.GetUserId()`; non-numeric token → `401` `"Invalid user token."`.
- `Program.cs` JWT events write `401`/`403` responses in the standard `ApiResponse` envelope (`401` `"Authentication is required, or the token is invalid or expired."`; `403` `"You do not have permission to access this resource."`).

---

### 3.2 Reporting Module — US-03, US-04
**Files:** `Controllers/ReportingController.cs`, `Services/ReportingService.cs`, `Services/Interfaces/IReportingService.cs`, `DTOs/Reporting/ReportingDtos.cs`

**Purpose:** Create lost report (with optional photo) and found item report (queued for officer verification).

| Operation | Access | Content type | Success | Main errors |
| :--- | :--- | :--- | :--- | :--- |
| `POST /api/lost-reports` | Any authenticated role | `multipart/form-data` | `201` + `LostReportResponseDto` | `400` missing/zero ids, missing `dateLost`, future date, invalid/spoofed photo, > 2 MB, inactive reference, missing/invalid fields; `404` category or location not found |
| `POST /api/found-items` | Any authenticated role | `application/json` | `201` + `FoundItemResponseDto` (includes `categoryName`/`locationName`) | `400` missing/zero ids, missing `dateFound`, future date, inactive reference, missing/invalid fields; `404` category or location not found |

**How it works**
- Shared reference validation (`ReferenceValidationHelper.EnsureActiveReferencesAsync`): both category and location must exist (else `404` `"Selected category does not exist."` / location equivalent) and be active (else `400` same message).
- DTO validation: `DateLost`/`DateFound` are nullable `DateOnly?` with `[Required]` so missing dates return a model-validation `400` envelope instead of `0001-01-01`; `CategoryId`/`LocationId` carry positive-id `[Range]` validation.
- Lost report: rejects `dateLost` after today (`400` `"Date lost cannot be in the future."`). Optional photo: client `Content-Type` must be `image/jpeg` or `image/png` (`400` `"Only JPG and PNG images are allowed."`), size ≤ 2 MB (`400` `"Photo size must be 2 MB or less."`), and **file bytes must match JPEG/PNG magic bytes** (`400` `"File content does not match a valid JPEG or PNG image."`). Stored as `Uploads/lost-photos/{guid}.{png|jpg}` and exposed as `/uploads/lost-photos/...` (DB metadata: path/contentType/size). If DB save fails, the uploaded file is deleted. Status starts `Open`; reference `LR-YYYY-XXXXXX`.
- Found item: trims text, stores `privateDetails` only when non-blank; status starts `Pending Verification` (hidden from public search until verified); reference `FI-YYYY-XXXXXX`. Response DTO intentionally omits `privateDetails` and now includes `categoryName`/`locationName`.
- Reference-code generation retries up to 10 times when the random code already exists (lost reports / found items) before failing with `500`; the unique DB index remains the final guard.
- Both set `CreatedAt`/`UpdatedAt` to UTC now.

---

### 3.3 Lost Report Lifecycle Module — US-05
**Files:** `Controllers/LostReportsController.cs`, `Services/LostReportService.cs`, `Services/Interfaces/ILostReportService.cs`, `DTOs/LostReports/LostReportDtos.cs`

**Purpose:** Owner can list/view their own lost reports and edit or cancel them while still `Open`.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/lost-reports?status=&page=&pageSize=` | Authenticated, owner-scoped | `200` + `PagedResult<LostReportDetailDto>` newest first | `400` invalid status filter; `401` |
| `GET /api/lost-reports/{id}` | Authenticated, owner only | `200` + `LostReportDetailDto` (includes `categoryName`, `locationName`, `photoUrl`, `matchId`, matched found item id/reference) | `401`; `403` `"You can only view your own lost reports."`; `404` |
| `PUT /api/lost-reports/{id}` | Authenticated, owner only | `200` + `UpdatedLostReportResponseDto` (includes `updatedAt`) | `400` missing/zero ids, missing `dateLost`, validation/future date/inactive ref; `403` `"You can only modify your own lost reports."`; `404` report/category/location not found; `409` `"Matched or resolved reports cannot be modified."` when status is not Open |
| `PATCH /api/lost-reports/{id}/cancel` | Authenticated, owner only | `200` + `{ lostReportId, status: "Cancelled", updatedAt }` | `401`, `403`, `404`, `409` `"Matched or resolved reports cannot be modified."` when status is not Open |

**How it works**
- List/detail project `LostReportDetailDto` including match linkage and photo URL; list filters optional exact status and paginates with `PaginationHelper` (`totalPages` included).
- Loads report → checks existence → checks `ReporterUserId == caller` → checks `Status == "Open"` → validates `dateLost` nullable/not future, non-blank title/description (DTO also enforces max lengths 100/1000), and active category/location.
- Edit mutates fields and `UpdatedAt = UTC now`; cancel only flips status to `Cancelled` and updates `UpdatedAt`. Existing photo is preserved on edit (no photo replacement endpoint yet).

---

### 3.4 Found Item Search Module — US-06
**Files:** `Controllers/FoundItemsController.cs`, `Services/FoundItemService.cs`, `Services/Interfaces/IFoundItemService.cs`, `DTOs/FoundItems/FoundItemDtos.cs`

**Purpose:** Public (authenticated) browse/search/view verified `Available` found items, plus reporter edit/withdraw for `Pending Verification` reports.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/found-items` | Any authenticated role | `200` + `PagedResult<PublicFoundItemDto>` | `400` invalid date range/sort/keyword too long; `401` |
| `GET /api/found-items/{id}` | Any authenticated role | `200` + `PublicFoundItemDto` | `401`; `404` item not found or not `Available` |
| `PUT /api/found-items/{id}` | Authenticated reporter only, `Pending Verification` | `200` + `FoundItemResponseDto` (with category/location names) | `400` missing/zero ids, missing `dateFound`, validation/future date/inactive ref; `403` `"You can only modify your own found item reports."`; `404`; `409` `"Only found items pending verification can be modified."` |
| `DELETE /api/found-items/{id}` | Authenticated reporter only, `Pending Verification` | `200` `{ success: true, message: "Found item report withdrawn.", data: null }` | `401`; `403` `"You can only withdraw your own found item reports."`; `404`; `409` `"Only found items pending verification can be withdrawn."` |

**Query parameters:** `keyword` (max 100 chars, case-insensitive match on title, public description, reference code), `categoryId`, `locationId`, `fromDate`, `toDate` (inclusive on `DateFound`), `sort` (`newest` default / `oldest` / `title` / `reference`), `page` (default 1, min 1), `pageSize` (default 12, clamped 1–100).

**How it works**
- Base query filters `Status == "Available"` only (pending/rejected/claimed/returned never appear publicly; officers use `/api/officer/found-items/{id}`).
- Applies optional filters; counts total; orders by `sort` with `FoundItemId` tie-break; safe skip/paging via `PaginationHelper`; projects to `PublicFoundItemDto` (now includes `categoryId`, `locationId`, `createdAt` and `totalPages` in the page wrapper).
- `privateDetails` is never part of the selected DTO.
- Pending reporter edit replaces title/description/privateDetails/category/location/date; withdraw deletes the pending report row (no claims/matches can exist yet).

---

### 3.5 Claims Module — US-09
**Files:** `Controllers/ClaimsController.cs`, `Services/ClaimService.cs`, `Services/Interfaces/IClaimService.cs`, `DTOs/Claims/ClaimDtos.cs`

**Purpose:** A Campus User submits, or withdraws before review, proof of ownership for an `Available` found item.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `POST /api/claims` | `Campus User` only | `201` + `{ claimId, foundItemId, status: "Pending", submittedAt }` | `400` non-positive id, proof `< 15` or `> 1000` chars, missing/too-long/invalid phone format; `403` non-Campus role; `404` item not found; `409` item not `Available`, self-claim (`"You cannot claim a found item that you reported."`), reserved matched item (`"This found item is reserved for the reporter of its matched lost report."`), duplicate active claim |
| `DELETE /api/claims/{id}` | `Campus User` only (owner) | `200` + `{ claimId, foundItemId }` | `403` `"You can only withdraw your own claims."`; `404` claim not found; `409` `"Only pending claims can be withdrawn."` |

**How it works**
- Validates trimmed proof length 15–1000 and contact phone required ≤ 25 with regex `^\+?[0-9][0-9\s\-()]{5,23}$` (`"Contact phone must be 7 to 25 valid characters."`).
- Loads found item with reporter id and matched lost-report reporter id (via `Match.LostReport`). Must exist and be `Available`; cannot claim your own found report; if the item is matched, only the matched lost-report reporter may claim it.
- Pre-checks for an existing `Pending`/`Approved` claim by same user on same item, then inserts `Pending` claim at UTC now. The partial unique index `UX_Claims_ActivePerUser` is a second guard; only real SQLite UNIQUE violations (`DbUpdateExceptionExtensions.IsUniqueConstraintViolation`) are mapped to the same `409` message.
- Withdraw deletes the caller's own `Pending` claim; `Approved`/`Rejected` claims stay in history and cannot be deleted.

---

### 3.6 Officer Verification & Queue — US-07
**Files:** `Controllers/OfficerController.cs`, `Services/OfficerService.cs`, `DTOs/Officer/OfficerVerificationDtos.cs`

**Purpose:** Officer reviews user-submitted found items (including `privateDetails`) and publishes or rejects them.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/officer/found-items/pending` | Officer | `200` list `PendingFoundItemDto` ordered oldest first | `401`, `403` |
| `GET /api/officer/found-items?status=&keyword=&page=&pageSize=` | Officer | `200` `PagedResult<OfficerFoundItemDto>` newest first | `400` invalid status filter; `401`, `403` |
| `GET /api/officer/found-items/{id}` | Officer | `200` `OfficerFoundItemDto` (any status) | `401`, `403`, `404` |
| `PATCH /api/officer/found-items/{id}/verify` | Officer | `200` `{ foundItemId, status: "Available", storageBinCode, checkedByUserId, checkedAt }` | `400` `"Storage location code is required."` / > 40 chars; `404`; `409` `"Only items pending verification can be verified."` |
| `PATCH /api/officer/found-items/{id}/reject` | Officer | `200` `{ foundItemId, status: "Rejected", rejectionNote, checkedByUserId, checkedAt }` | `400` `"Rejection note is required."` / > 500 chars; `404`; `409` `"Only items pending verification can be rejected."` |

**How it works**
- Queue returns every `Pending Verification` item with private details and reporter name.
- Inventory list supports exact `status` (`Pending Verification`, `Available`, `Claimed`, `Returned`, `Rejected`), `keyword` search on title/public description/reference code, and pagination. `OfficerFoundItemDto` includes officer-only fields: `privateDetails`, `storageBinCode`, `rejectionNote`, checker info, match id/ref, `claimCount`, `approvedClaimId`, `handoverId`. `GET /api/officer/found-items/{id}` returns the same shape for any status.
- Verify requires trimmed bin code; sets status `Available`, bin, checker id/time; clears rejection note.
- Reject requires trimmed note; sets status `Rejected`, note, checker id/time, clears storage bin. DB CHECK constraints enforce this workflow shape.
- Once processed, item cannot be verified/rejected again (`409`).

---

### 3.7 Matching Module — US-08
**Files:** `Controllers/OfficerController.cs`, `Services/OfficerService.cs`, `DTOs/Officer/OfficerOperationsDtos.cs`

**Purpose:** Officer finds candidate lost reports for a found item and confirms a one-to-one match.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/officer/found-items/{id}/suggested-matches` | Officer | `200` ranked `SuggestedMatchDto[]` | `401`, `403`, `404` found item not found; `409` `"Suggested matches are only available for an unmatched Available found item."` |
| `POST /api/officer/matches` | Officer | `201` `{ matchId, lostReportId, foundItemId, lostReportStatus: "Matched", matchedAt }` | `400` non-positive ids; `401`, `403`, `404` report/item not found; `409` status/already-matched conflicts |
| `GET /api/officer/matches?page=&pageSize=` | Officer | `200` `PagedResult<MatchDetailDto>` newest first | `401`, `403` |
| `GET /api/officer/matches/{id}` | Officer | `200` `MatchDetailDto` | `401`, `403`, `404` match not found |

**How it works**
- Suggestions: verify found item exists and is `Available` with no existing match (else `409`), then load unmatched `Open` lost reports in the same category (with category/location). Score = `50` (same category) + `30` (same location) + `max(0, 20 - |DateFound - DateLost| days)`; sorted by score desc then date gap asc.
- Confirm match runs in a transaction: validates both records exist, lost report is not `Resolved`/`Cancelled` and not already matched, found item is `Available` and unmatched; inserts `Match` with `MatchedByUserId`, sets lost report status `Matched`, commits. Unique constraints on `Match.LostReportId`/`FoundItemId` backstop races (`409`).
- Match records list/detail join lost report, found item, category/location, and officer name for the officer “Match Records” view.
- **Reservation consequence:** a matched `Available` item remains public but is reserved for the matched lost-report reporter when submitting/approving claims; handover resolves the linked lost report.

---

### 3.8 Claim Review Module — US-10
**Files:** `Controllers/OfficerController.cs`, `Services/OfficerService.cs`, `DTOs/Officer/OfficerOperationsDtos.cs`

**Purpose:** Officer compares pending claims with item private details, approves one claimant, or rejects with a reason.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/officer/claims/pending` | Officer | `200` list `PendingClaimReviewDto` (claimant, proof, phone, item public + private details, bin) ordered oldest first | `401`, `403` |
| `GET /api/officer/claims/approved?readyOnly=` | Officer | `200` list `ApprovedClaimDto` ordered most recently reviewed first; `readyOnly=true` hides handed-over claims | `401`, `403` |
| `PATCH /api/officer/claims/{id}/approve` | Officer | `200` `{ claimId, status: "Approved", itemStatus: "Claimed", autoRejectedCount, reviewedAt }` | `401`, `403`, `404` claim not found, `409` claim not pending / item not `Available` / matched reservation conflict |
| `PATCH /api/officer/claims/{id}/reject` | Officer | `200` `{ claimId, status: "Rejected", rejectionReason, reviewedAt }` | `400` `"Rejection reason is required."` / > 500 chars; `401`, `403`, `404`, `409` not pending |

**How it works**
- Approved-claim queue: returns all `Approved` claims with item reference/title, category/location, storage bin, claimant contact/proof, reviewer/time, and derived handover fields `isHandedOver`, `handoverId`, `handedOverAt`. `readyOnly=true` is the officer's pickup/handover worklist.
- Approve (transaction): claim must be `Pending` and its item `Available`; sets claim `Approved` + reviewer id/time; sets item `Claimed`; auto-rejects every other `Pending` claim on the item with reason `"Approved for another verified claimant."`; returns count. Unique index `UX_Claims_OneApproved` protects concurrency (`409`). Matched items are reserved for the matched lost-report reporter (enforced at submission and approval).
- Reject: validates reason, claim must be `Pending`; sets `Rejected`, reason, reviewer id/time.

---

### 3.9 Handover Module — US-11
**Files:** `Controllers/OfficerController.cs`, `Services/OfficerService.cs`, `DTOs/Officer/OfficerOperationsDtos.cs`

**Purpose:** Officer records physical handover of an approved claim's item with ID verification and traceability.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `POST /api/officer/handovers` | Officer | `201` full `HandoverResponseDto` receipt (claimant/item/lost report info; ID number masked) | `400` non-positive `claimId`, missing/too-long `idDocumentType` (≤ 50), `idDocumentNumber` (≤ 60), `notes` (≤ 500); `401`, `403`, `404` claim not found; `409` `"An approved claim is required before handover."` · `409` `"Handover has already been recorded for this item."` |
| `GET /api/officer/handovers?page=&pageSize=` | Officer | `200` `PagedResult<HandoverResponseDto>` newest first | `401`, `403` |
| `GET /api/officer/handovers/{id}` | Officer | `200` `HandoverResponseDto` receipt | `401`, `403`, `404` handover not found |

**How it works**
- Transaction: load claim with Handover, FoundItem, and `FoundItem.Match.LostReport`.
- Requires an existing claim, no existing handover and item not already `Returned`, claim `Approved`, and item `Claimed`; otherwise `409`.
- Creates `Handover` with officer id, doc type/number, notes, UTC timestamp; sets item `Returned`; if the item is matched to a lost report that is not `Cancelled`, sets that report `Resolved` and returns its status (otherwise `lostReportStatus = null`). Unique index on `Handovers(ClaimId)` backstops concurrent submission (`409`).
- Receipt mapping (`HandoverResponseDto`) includes `handoverId`, `claimId`, `claimStatus`, `foundItemId`/reference/title, `itemStatus`, claimant id/name/email, `idDocumentType`, **`idDocumentNumberMasked`** (`"****"` + last 4 chars, never raw), `notes`, `handedByUserId`/`handedByName`, `lostReportId`/reference/status, `handedOverAt`. The same shape is returned by create, history list, and detail.

---

### 3.10 Personal Activity Dashboard — US-12
**Files:** `Controllers/MyActivityController.cs`, `Services/MyActivityService.cs`, `Services/Interfaces/IMyActivityService.cs`, `DTOs/Dashboard/MyActivityDtos.cs`

**Purpose:** One call returns the logged-in user's three dashboard tabs, strictly scoped to their own records.

| Operation | Access | Success | Errors |
| :--- | :--- | :--- | :--- |
| `GET /api/my-activity` | Any authenticated role | `200` `{ lostReports, foundReports, claims }` | `401` |

**How it works**
- `lostReports`: user's reports newest first, each with description, category/location names, `dateLost`, `photoUrl`, status, `isMatched = (Match != null)`, and status-aware `matchNotice` (`Matched` = potential-match text; `Resolved` = returned/resolved text; `null` when unmatched/`Cancelled`), plus `matchId`, `matchedFoundItemId`, `matchedFoundItemReferenceCode`, `createdAt`, `updatedAt`.
- `foundReports`: user's submitted found items newest first with publicDescription, status/category/location, `dateFound`, and `rejectionNote` only when `Rejected`.
- `claims`: user's claims newest first with found item reference/title/category/location/date; `storageBinCode` and `pickupInstructions` (fixed office-pickup instruction) only while `Approved` **and not yet handed over**; after handover both are `null` and `isHandedOver = true`, `handoverId`, `handedOverAt` are populated. `rejectionReason` only when `Rejected`.
- Never includes `privateDetails`, `passwordHash`, or other users' data.

---

### 3.11 Admin Reference Data — US-13
**Files:** `Controllers/AdminController.cs`, `Services/AdminService.cs`, `Services/Interfaces/IAdminService.cs`, `DTOs/Admin/RefDataDtos.cs`

**Purpose:** System Administrator maintains categories and campus locations used by all reporting/filtering forms.

| Operation | Request body | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/admin/categories` | — | `200` all categories incl. inactive (`categoryId`, `name`, `isActive`, `createdAt`) | `401`, `403` |
| `POST /api/admin/categories` | `{ name }` (required, ≤ 100) | `201` created category | `400`, `409` `"Name already exists."` |
| `PUT /api/admin/categories/{id}` | `{ name?, isActive? }` (at least one field) | `200` updated category | `400` `"Provide at least one field to update."` / blank name, `404` `"Category not found."`, `409` `"Name already exists."` |
| `DELETE /api/admin/categories/{id}` | — | `200` deleted | `404`, `409` `"Category is in use and cannot be deleted. Deactivate it instead."` |
| `GET /api/admin/locations` | — | `200` all locations incl. inactive (`locationId`, `name`, `isActive`, `createdAt`) | `401`, `403` |
| `POST /api/admin/locations` | `{ name }` (required, ≤ 120) | `201` created location | `400`, `409` `"Name already exists."` |
| `PUT /api/admin/locations/{id}` | `{ name?, isActive? }` (at least one field) | `200` updated location | `400` `"Provide at least one field to update."` / blank name, `404` `"Location not found."`, `409` `"Name already exists."` |
| `DELETE /api/admin/locations/{id}` | — | `200` deleted | `404`, `409` `"Location is in use and cannot be deleted. Deactivate it instead."` |

**How it works**
- All routes require `System Administrator`.
- Names are trimmed, required on create, max length enforced by DataAnnotations and service checks; duplicates detected case-insensitively (`ToLower()`) against other records (excluding self on update) → `409`. Concurrent duplicate create/update races are caught via `DbUpdateExceptionExtensions.IsUniqueConstraintViolation` and also mapped to `409`.
- Creates start `IsActive = true`; update accepts `name` and/or `isActive` (omitted field unchanged; empty body → `400`).
- Delete checks existence then blocks if referenced by any `LostReport` or `FoundItem` (categories and locations respectively); otherwise deletes.

### 3.11b Reference Module — Authenticated Read-Only Options
**Files:** `Controllers/ReferenceController.cs`, `Services/ReferenceService.cs`, `Services/Interfaces/IReferenceService.cs`, `DTOs/Reference/ReferenceDtos.cs`

**Purpose:** Provide active category/location dropdown options for all authenticated roles (report forms, filters) without exposing admin-only inactive rows.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/reference/categories` | Any authenticated role | `200` array `{ categoryId, name }` sorted by name, active only | `401` |
| `GET /api/reference/locations` | Any authenticated role | `200` array `{ locationId, name }` sorted by name, active only | `401` |

**How it works:** Reads `ItemCategories`/`CampusLocations` filtered by `IsActive == true`; no mutation endpoints; admin CRUD remains under `/api/admin/*`.

---

### 3.12 Admin Users — US-13
**Files:** `Controllers/AdminUsersController.cs`, `Services/AdminUserService.cs`, `Services/Interfaces/IAdminUserService.cs`, `DTOs/Admin/AdminUserDtos.cs`

**Purpose:** Administrator lists/filters/creates accounts, changes role or active status, resets passwords, and reads role ids.

| Operation | Access | Success | Main errors |
| :--- | :--- | :--- | :--- |
| `GET /api/admin/users?search=&roleId=&isActive=` | System Administrator | `200` users newest first (`userId`, `fullName`, `email`, `phoneNumber`, `roleId`, `roleName`, `isActive`, `createdAt`; never `passwordHash`) | `401`, `403` |
| `GET /api/admin/roles` | System Administrator | `200` roles sorted by id (`roleId`, `roleName`) | `401`, `403` |
| `POST /api/admin/users` | System Administrator | `201` created user (`AdminUserDto`) | `400` validation / `"Selected role does not exist."`; `409` `"Email is already registered."` |
| `PATCH /api/admin/users/{id}` | System Administrator | `200` updated user same shape | `400` empty body `"Provide roleId, isActive, or both."` / `"Selected role does not exist."`; `401`, `403`; `404` `"User not found."`; `409` last-admin guard |
| `POST /api/admin/users/{id}/reset-password` | System Administrator | `200` `{ success: true, message: "Password reset successfully.", data: null }` | `400` new password 8–72 (`"New password must be between 8 and 72 characters."`); `401`, `403`; `404` `"User not found."` |

**How it works**
- List supports optional case-insensitive `search` (full name/email), `roleId`, and `isActive` filters; role ids come from `GET /api/admin/roles`.
- Create validates role, normalizes email lowercase, hashes password with BCrypt, sets `IsActive = true`; concurrent duplicate email races map to `409` via the SQLite UNIQUE check.
- Update requires at least one field; optional `roleId` validated against `Roles`; optional `isActive` updates the flag. Deactivated users fail login with `401`, and existing tokens immediately fail via live token revalidation. Update runs in a transaction.
- **Last-admin guard:** if the target user is an active System Administrator and the update would deactivate them or move them to another role, the service checks for another active System Administrator inside the transaction; if none exists it returns `409` `"At least one active System Administrator account must remain."`
- Reset password validates length, re-hashes with BCrypt.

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
- `privateDetails` appears only in officer-only DTOs (`GET /api/officer/found-items`, `GET /api/officer/found-items/{id}`, `GET /api/officer/found-items/pending`, `GET /api/officer/claims/pending`); never in US-04/06/12 responses.
- `PasswordHash` is never mapped into any DTO.
- Handover responses never return the raw `idDocumentNumber`; only `idDocumentNumberMasked` (`"****"` + last 4 chars).
- `/api/claims` is Campus User-only; `/api/officer/*` Officer-only; `/api/admin/*` Administrator-only; `/api/reports/*` Officer or Administrator; `/api/reference/*` any authenticated role.

### Reference Codes & Seeding
- Reference codes: `LR-YYYY-XXXXXX` / `FI-YYYY-XXXXXX` generated with `Random.Shared.Next(0, 1_000_000)`.
- Startup: `SeedData.InitializeAsync` runs `Database.MigrateAsync()` (auto-creates/updates SQLite), seeds 3 roles + default admin; in Development only, `DemoDataSeeder.InitializeAsync` adds demo users/categories/locations/sample lost & found records idempotently.

---

## 5. Endpoint Quick Reference

| US | Method & Route | Role | Module |
| :--- | :--- | :--- | :--- |
| US-01 | `POST /api/auth/register` | Public | Auth |
| US-02 | `POST /api/auth/login` | Public | Auth |
| — | `GET /api/auth/me` | Any authenticated | Auth Profile |
| — | `PATCH /api/auth/me` | Any authenticated | Auth Profile |
| — | `POST /api/auth/change-password` | Any authenticated | Auth Profile |
| — | `GET /api/reference/categories` | Any authenticated | Reference |
| — | `GET /api/reference/locations` | Any authenticated | Reference |
| US-03 | `POST /api/lost-reports` | Any authenticated | Reporting |
| US-04 | `POST /api/found-items` | Any authenticated | Reporting |
| US-05 | `GET /api/lost-reports` | Any authenticated (own only) | Lost Reports |
| US-05 | `GET /api/lost-reports/{id}` | Authenticated owner | Lost Reports |
| US-05 | `PUT /api/lost-reports/{id}` | Authenticated owner | Lost Reports |
| US-05 | `PATCH /api/lost-reports/{id}/cancel` | Authenticated owner | Lost Reports |
| US-06 | `GET /api/found-items` | Any authenticated | Found Search |
| US-06 | `GET /api/found-items/{id}` | Any authenticated | Found Search |
| — | `PUT /api/found-items/{id}` | Authenticated reporter (Pending) | Found Search |
| — | `DELETE /api/found-items/{id}` | Authenticated reporter (Pending) | Found Search |
| US-07 | `GET /api/officer/found-items/pending` | Officer | Officer Verification |
| US-07 | `GET /api/officer/found-items` | Officer | Officer Inventory |
| US-07 | `GET /api/officer/found-items/{id}` | Officer | Officer Inventory |
| US-07 | `PATCH /api/officer/found-items/{id}/verify` | Officer | Officer Verification |
| US-07 | `PATCH /api/officer/found-items/{id}/reject` | Officer | Officer Verification |
| US-08 | `GET /api/officer/found-items/{id}/suggested-matches` | Officer | Matching |
| US-08 | `POST /api/officer/matches` | Officer | Matching |
| US-08 | `GET /api/officer/matches` | Officer | Match Records |
| US-08 | `GET /api/officer/matches/{id}` | Officer | Match Records |
| US-09 | `POST /api/claims` | Campus User | Claims |
| — | `DELETE /api/claims/{id}` | Campus User (owner, Pending) | Claims |
| US-10 | `GET /api/officer/claims/pending` | Officer | Claim Review |
| US-10 | `GET /api/officer/claims/approved` | Officer | Claim Review / Handover |
| US-10 | `PATCH /api/officer/claims/{id}/approve` | Officer | Claim Review |
| US-10 | `PATCH /api/officer/claims/{id}/reject` | Officer | Claim Review |
| US-11 | `POST /api/officer/handovers` | Officer | Handover |
| US-11 | `GET /api/officer/handovers` | Officer | Handover History |
| US-11 | `GET /api/officer/handovers/{id}` | Officer | Handover Receipt |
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
| US-13 | `GET /api/admin/roles` | Administrator | Admin Users |
| US-13 | `POST /api/admin/users` | Administrator | Admin Users |
| US-13 | `PATCH /api/admin/users/{id}` | Administrator | Admin Users |
| US-13 | `POST /api/admin/users/{id}/reset-password` | Administrator | Admin Users |
| US-14 | `GET /api/reports/summary` | Officer or Administrator | Reports |

---

## 6. How to Check Operations (Backend & Frontend)

1. From `backend/src/LostAndFound.Api/`, ensure `Jwt:Key` is set via `dotnet user-secrets`, then run `ASPNETCORE_ENVIRONMENT=Development dotnet run`.
2. Open `/swagger` — generated `/api` operations show summaries, request schemas, access notes, and declared response codes. Health routes are documented separately in [`api-contract.md`](./api-contract.md); generic framework status responses are not listed on every operation. Use `POST /api/auth/login` + **Authorize**.
3. Demo accounts (see [`demo-data.md`](./demo-data.md)):
   - Admin: `admin@haramaya.edu.et` / `ChangeMe@123`
   - Officer: `officer@haramaya.edu.et` / `Demo@123`
   - Campus Users: `abebe.demo@haramaya.edu.et` / `Demo@123`, `chaltu.demo@haramaya.edu.et` / `Demo@123`
4. Suggested end-to-end smoke flow: register/login → fetch reference options (`/api/reference/*`) → create lost report (multipart) → create found item → list/detail/edit/cancel lost report → edit/withdraw pending found report → search/detail found items → officer pending queue + inventory/detail → verify/reject → suggestions + confirm match → list/detail matches → submit claim (reserved for matched owner) → list approved claims → approve claim (auto-reject) → reject another claim → handover → list/detail handover receipts → my-activity (post-handover hides pickup fields) → admin users/roles/reference CRUD → summary report → check 401/403 envelopes and live token deactivation/demotion.
5. **Automated verification:** from `backend/`, run `dotnet test LostAndFound.sln`. Latest run on `backend` (`ed3b068`): **71/71 passed** (58 HTTP integration and 13 direct service tests).

---

## 7. Known Limitations & Analysis Notes

These are current implementation facts worth knowing before integration/demo; none break the verified flows.

| Area | Observation | Impact / Suggestion |
| :--- | :--- | :--- |
| Test coverage | `backend/tests/LostAndFound.Tests/` has 71 passing tests: 58 HTTP integration tests plus 13 direct service tests. Coverage includes core workflows, role restrictions, audit, notifications, uploads, and validation. | Expand edge-case coverage for concurrency and upload rollback as stories evolve. |
| Reference codes | `ReportingService` retries random 6-digit code generation up to 10 times when a code already exists; a race between check and insert can still hit the unique index. | Collision would surface as `500`; consider retrying on `DbUpdateException` or using a DB sequence. |
| Claims | Self-claims and non-owner claims on matched items are blocked (`409`); pending claims can be withdrawn. Claimants receive in-app notifications on submit, approve/reject, and handover; officers do not receive a submission notification. No claim editing (withdraw + resubmit instead). | Officer alerts, email/SMS delivery, and further notification events remain open. |
| Suggested matches | Restricted to unmatched `Available` found items (`409` otherwise). Still ranks only same-category Open reports using location/date; no title/keyword similarity. | Confirm baseline scoring; optional future enhancement to consider title keywords. |
| Match lifecycle | Match records list/detail exist; unmatch/revert is not implemented (matched report cannot be edited/cancelled). | Treat match confirmation as final; add explicit unmatch flow only after contract agreement. |
| Admin safety | Last-active-admin guard runs inside a transaction and blocks deactivating/demoting the only active System Administrator (`409`). An admin can still change their own role/status when another active admin exists. | Acceptable; optionally block self-modification entirely. |
| Reports performance | `ReportService` loads filtered lost/found rows into memory for aggregation; aging query ignores date range. No CSV/PDF export, monthly trends, or detailed report endpoints. | Acceptable at demo scale; use DB-side `GroupBy`/aggregates as data grows. Add exports/trends as P1 backlog. |
| Uploads | `/uploads` is still unauthenticated static content; MIME type is now checked against JPEG/PNG magic bytes on lost-report upload, but no image processing/AV/cleanup job; found items have no photo upload. | Protect/sign upload URLs if sensitive; add orphan cleanup and found-item photos if required. |
| Audit / Notifications | Audit and in-app notification tables/endpoints are implemented in the SQLite runtime. Audit snapshots and email/SMS delivery remain open. | Frontend can use live audit and notification endpoints; mock only delivery features not implemented. |
| Auth tokens | Live DB revalidation makes deactivation/demotion immediate, but tokens are still 24h stateless JWTs with no refresh/rotation or logout blacklist. Production per-IP rate limits are implemented; persistent account lockout is not. | Add refresh-token rotation and account lockout for production hardening. |
| Secrets/CORS/headers | `Jwt:Key` is validated fail-fast (≥ 32 bytes) and comes from user-secrets/env; default admin seed password `ChangeMe@123` is for local setup. `Cors:AllowedOrigins` is configurable and empty by default; `Https:Enabled` controls HTTPS redirection/HSTS; security response headers and JSON console logging are implemented. | Set the frontend origin and HTTPS configuration for deployment; change the seeded admin password before shared use. |
| Errors | `SignIn`/`JwtBearer` and `UseStatusCodePages` emit `ApiResponse` envelopes for auth failures and routing errors (`404`/`405`/`415`). HTTP `413`/`431` produced before middleware runs may still be framework-generated. | Frontend should treat non-2xx JSON as `ApiResponse` when present, otherwise generic HTTP error. |
| Docs drift to watch | Root `README.md` still lists SQL Server while backend uses SQLite for local development. | Keep backend docs (`backend/README.md`, `api-contract.md`, this file) authoritative for API work; align root README when deployment target is decided. |
