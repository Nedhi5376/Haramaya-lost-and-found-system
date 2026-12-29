# Implementation Plan — NOT Implemented Features

**Branch:** `be/module-hardening-docs-tests` (commit `a577405`)  
**Date:** 2026-12-29  
**Status:** Planning — not yet implemented  
**Verification baseline:** `dotnet build` 0 warnings/0 errors, `dotnet test` 34/34 passed

---

## Engineering Principles (follow these for every item)

1. **Contract first:** Update `docs/api-contract.md` before writing code. No silent contract changes.
2. **Established pattern:** `Controller` (thin, HTTP only) → `Service` (business logic) → `DTOs` → `AppException` for errors → `GlobalExceptionMiddleware` wraps to `ApiResponse` envelope.
3. **Every new endpoint needs:** DTO + interface + service impl + controller + DI registration + Swagger XML docs + integration test(s).
4. **Schema changes require:** EF Core migration, team agreement (Yihune + Nedhi), update `docs/api-contract.md`, preserve 9-table baseline unless formally migrated.
5. **Authentication:** All new mutating endpoints use `[Authorize]` with appropriate roles; JWT live revalidation already applies.
6. **Tests:** Add xUnit integration tests using `WebApplicationFactory<Program>` + isolated temp SQLite (same as `P0FixesTests`, `OfficerWorkflowTests`).
7. **Pagination:** New list endpoints return `PagedResult<T>` with `totalPages` (use `PaginationHelper`).

---

## Priority Tiers

| Tier | Focus | Items |
| :--- | :--- | :--- |
| **P0** | Security & operations hardening (do before production) | Rate limiting, account lockout, strict CORS, HTTPS/HSTS/security headers, health checks, structured logging, CI workflow |
| **P1** | Product completeness (user-facing features) | Audit log, notifications, found-item photos, lost-report photo replace/remove, officer intake metadata edit, report exports, forgot-password/refresh tokens |
| **P2** | Lifecycle & workflow completeness | Unmatch/revert match, reopen/revert/restore reports, claim evidence flow, void/correct handover, claim expiry, authenticated uploads + cleanup |
| **P3** | Platform & deployment | SQL Server migration path, PDF receipt endpoint |

---

## P0 — Security & Operations Hardening

### P0-1: Rate Limiting & Account Lockout

**Description:** Prevent brute-force on login/register and limit claim/report submission rates. Lock accounts after N failed attempts.

**Schema impact:** Add columns to `Users`: `FailedLoginAttempts` (int, default 0), `LockedUntil` (datetime, nullable). Migration required.

**Contract impact:** New error responses on login: `429 Too Many Requests` or `403 "Account temporarily locked."` Document in `docs/api-contract.md`.

**Implementation steps:**
1. Add `FailedLoginAttempts`, `LockedUntil` to `User` model + EF migration.
2. Create `RateLimitHelper` or use ASP.NET Core `AspNetCoreRateLimit` package (or simple middleware with `MemoryCache`).
3. Middleware: track failed login attempts by email/IP; lock after 5 failures for 15 minutes.
4. `AuthService.LoginAsync`: reset `FailedLoginAttempts` on success; increment + set `LockedUntil` on failure.
5. `AuthController` returns `429` when locked.
6. Admin unlock endpoint: `POST /api/admin/users/{id}/unlock` (System Administrator).
7. Tests: lock after failures, unlock via admin, successful login resets counter.

**Effort:** Medium (2-3 days)  
**Dependencies:** None

---

### P0-2: Strict CORS, HTTPS/HSTS, Security Headers

**Description:** Replace `AllowAnyOrigin` with frontend-specific origin; add HSTS, CSP, X-Content-Type-Options, X-Frame-Options, Referrer-Policy headers.

**Schema impact:** None.

**Contract impact:** None (behavioral only).

**Implementation steps:**
1. Update `Program.cs` CORS policy: `WithOrigins("https://frontend-domain")` (configurable via `Cors:AllowedOrigins`).
2. Add `app.UseHsts()` and `app.UseHttpsRedirection()` in production.
3. Add security headers middleware (custom `SecurityHeadersMiddleware`) setting:
   - `X-Content-Type-Options: nosniff`
   - `X-Frame-Options: DENY`
   - `Referrer-Policy: strict-origin-when-cross-origin`
   - `Content-Security-Policy` (appropriate for SPA)
4. Config in `appsettings.json`: `Cors:AllowedOrigins`, `Https:Enabled`.
5. Tests: verify CORS preflight, headers present.

**Effort:** Small (1 day)  
**Dependencies:** None

---

### P0-3: Health Checks

**Description:** Add `/health` endpoint for DB connectivity and app status.

**Schema impact:** None.

**Contract impact:** New `GET /health` returning `{ status, checks: { database: healthy } }`.

**Implementation steps:**
1. Add `Microsoft.Extensions.Diagnostics.HealthChecks` package.
2. `builder.Services.AddHealthChecks().AddDbContextCheck<AppDbContext>();`
3. `app.MapHealthChecks("/health");`
4. Optional: UI at `/health/ui` in Development.
5. Tests: verify `/health` returns 200 when DB reachable.

**Effort:** Small (0.5 day)  
**Dependencies:** None

---

### P0-4: Structured Logging & Correlation IDs

**Description:** Replace console-only logging with structured logging (Serilog or built-in `ILogger` with JSON format) + correlation ID middleware.

**Schema impact:** None.

**Contract impact:** Response header `X-Correlation-Id` on all responses.

**Implementation steps:**
1. Add Serilog + `Serilog.AspNetCore` package; configure in `Program.cs` (`Log.Logger = new LoggerConfiguration()...WriteTo.Console()`).
2. Create `CorrelationIdMiddleware`: generate or read `X-Correlation-Id` header, add to `Logs` scope, echo in response header.
3. Register middleware early in pipeline.
4. Update `GlobalExceptionMiddleware` to log exceptions with correlation ID.
5. Tests: verify correlation ID header echoed.

**Effort:** Small (1 day)  
**Dependencies:** None

---

### P0-5: CI Workflow (GitHub Actions)

**Description:** Add `.github/workflows/dotnet.yml` running `dotnet build` and `dotnet test` on push/PR.

**Schema impact:** None.

**Contract impact:** None.

**Implementation steps:**
1. Create `.github/workflows/dotnet.yml`.
2. Trigger on `push` and `pull_request` to `main`/`backend`/`be/*`.
3. Steps: checkout, setup dotnet 8, restore, build, test.
4. Optionally: publish Swagger JSON as artifact.

**Effort:** Small (0.5 day)  
**Dependencies:** None

---

## P1 — Product Completeness

### P1-1: Audit Log Module

**Description:** Record create/update/delete/delete events for reports, items, claims, matches, handovers, users. Admin query endpoint.

**Schema impact:** NEW table `AuditEvents`: `AuditId`, `EntityType`, `EntityId`, `Action` (Create/Update/Delete), `UserId`, `OldValues` (JSON text), `NewValues` (JSON text), `CreatedAt`. Migration required. Team agreement needed (schema change).

**Contract impact:** `GET /api/admin/audit?entityType=&entityId=&userId=&startDate=&endDate=&page=&pageSize=` returning `PagedResult<AuditEventDto>`. System Administrator only.

**Implementation steps:**
1. Create `AuditEvent` model + EF migration.
2. Create `IAuditService` + `AuditService` with `LogAsync(entityType, entityId, action, userId, oldValues, newValues)`.
3. Call `LogAsync` from services on create/update/delete (report, item, claim, match, handover, user).
4. Create `AuditController` with list endpoint + filters + pagination.
5. DTOs: `AuditEventDto`, `PagedResult<AuditEventDto>`.
6. DI registration, Swagger docs.
7. Integration tests.

**Effort:** Medium-Large (3-4 days)  
**Dependencies:** Schema change approval

---

### P1-2: Notifications Module

**Description:** `Notifications` table + `GET /api/notifications`, mark-read, creation on claim/match/review/handover/rejection. Optional email/SMS later.

**Schema impact:** NEW table `Notifications`: `NotificationId`, `UserId`, `Type`, `Title`, `Message`, `IsRead`, `CreatedAt`, `RelatedEntityId`, `RelatedEntityType`. Migration required. Team agreement needed.

**Contract impact:**
- `GET /api/notifications?unreadOnly=&page=&pageSize=` (any authenticated role, own notifications)
- `PATCH /api/notifications/{id}/read` (mark read)
- `POST /api/notifications` (internal/system only, or officer for manual)

**Implementation steps:**
1. Create `Notification` model + EF migration.
2. Create `INotificationService` + `NotificationService` with `CreateAsync(userId, type, title, message, relatedEntityId, relatedEntityType)`.
3. Call from ClaimService, OfficerService, Handover on relevant events.
4. Create `NotificationsController` with list (own only), mark-read, count-unread.
5. DTOs, DI, Swagger, tests.

**Effort:** Medium (2-3 days)  
**Dependencies:** Schema change approval

---

### P1-3: Found-Item Photo Upload

**Description:** Allow found items to have a photo (like lost reports). JPEG/PNG magic-byte validation, max 2 MB, stored under `Uploads/found-photos/`.

**Schema impact:** Add `PhotoPath`, `PhotoContentType`, `PhotoSizeBytes` (nullable) to `FoundItem`. Migration required. Update CHECK constraint for photo validation.

**Contract impact:**
- `POST /api/found-items` multipart (add optional `photo` field)
- `PUT /api/found-items/{id}` multipart (replace photo)
- `DELETE /api/found-items/{id}/photo` (remove photo)
- `FoundItemResponseDto` adds `photoUrl`.

**Implementation steps:**
1. Add photo fields to `FoundItem` model + migration.
2. Update `FoundItemService.CreateFoundItemAsync` and `UpdateFoundItemAsync` to accept `IFormFile? photo`; validate magic bytes + size; store file; delete old file on replace; delete file if DB save fails.
3. `FoundItemsController` change `[FromBody]` to `[FromForm]` for create/update (multipart).
4. DTO `FoundItemResponseDto` add `photoUrl`.
5. Tests: valid/invalid photo, replace, remove, orphan cleanup on DB failure.

**Effort:** Medium (2-3 days)  
**Dependencies:** None (but `/uploads` auth is P2)

---

### P1-4: Lost-Report Photo Replace/Remove on Edit

**Description:** Currently photo is preserved on edit with no replace/remove. Add ability to replace or remove the photo when editing a lost report.

**Schema impact:** None (columns already exist).

**Contract impact:**
- `PUT /api/lost-reports/{id}` multipart: optional `photo` (replace), optional `removePhoto=true` (remove).
- `LostReportResponseDto` already has `photoUrl`.

**Implementation steps:**
1. `LostReportService.UpdateLostReportAsync`: accept `IFormFile? photo`, `bool removePhoto`.
2. If `removePhoto`, delete file + clear DB fields.
3. If `photo` provided, validate magic bytes/size, store, update DB fields.
4. If neither, preserve existing photo.
5. Delete orphan file if DB save fails.
6. Tests.

**Effort:** Small-Medium (1-2 days)  
**Dependencies:** None

---

### P1-5: Officer Intake Metadata Edit

**Description:** Officer can edit found-item `PrivateDetails`, received date/time/place, and other intake metadata beyond verify/reject.

**Schema impact:** Add `ReceivedAt` (datetime nullable), `ReceivedPlace` (string nullable) to `FoundItem`. Migration required.

**Contract impact:**
- `PATCH /api/officer/found-items/{id}/intake` with `{ privateDetails, receivedAt, receivedPlace }`
- Officer-only; item can be any status (or restrict to Pending Verification).

**Implementation steps:**
1. Add fields to `FoundItem` model + migration.
2. `OfficerService.UpdateFoundItemIntakeAsync`.
3. `OfficerController.PatchFoundItemIntake`.
4. DTO `FoundItemIntakeDto`.
5. Tests.

**Effort:** Small-Medium (1-2 days)  
**Dependencies:** None

---

### P1-6: Report Exports (CSV/PDF) & Monthly Trends

**Description:** Export summary data as CSV; monthly trends; status/claim/handover breakdowns.

**Schema impact:** None (read-only aggregation).

**Contract impact:**
- `GET /api/reports/export?format=csv&startDate=&endDate=` (returns file)
- `GET /api/reports/trends?month=` (aggregated trends)
- Officer or Administrator only.

**Implementation steps:**
1. `ReportService.AddExportAsync(format, startDate, endDate)` → generate CSV bytes.
2. `ReportsController.GetExport` → `File()` result with `text/csv`.
3. `ReportService.GetTrendsAsync(month)` → aggregated DTOs.
4. DTOs for trends.
5. Tests: verify CSV content, date filtering, auth.

**Effort:** Medium (2 days)  
**Dependencies:** None

---

### P1-7: Forgot-Password / Email Verification / Refresh Tokens

**Description:** User self-service password reset via email token; refresh token rotation; optional email verification.

**Schema impact:** Add `PasswordResetToken`, `PasswordResetTokenExpiresAt`, `RefreshToken`, `RefreshTokenExpiresAt`, `IsEmailVerified` to `Users`. Migration required.

**Contract impact:**
- `POST /api/auth/forgot-password` (email → send reset token)
- `POST /api/auth/reset-password` (token + new password)
- `POST /api/auth/refresh` (expired access + refresh token → new tokens)
- `POST /api/auth/verify-email` (token)

**Implementation steps:**
1. Add token fields to `User` model + migration.
2. `AuthService` methods: generate secure token, store hash+expiry, send email (stub/SMTP config), validate token.
3. `AuthController` endpoints.
4. Refresh token: `JwtTokenHelper` generates pair; store refresh token hash; rotate on use.
5. Email sending: interface `IEmailService` with SMTP mock for dev.
6. Tests: token expiry, invalid token, refresh rotation.

**Effort:** Medium-Large (3-4 days)  
**Dependencies:** Email provider config

---

## P2 — Lifecycle & Workflow Completeness

### P2-1: Unmatch / Revert Confirmed Match

**Description:** Allow officer to unmatch a match, reverting lost report to `Open` and found item to `Available`. Audit trail + notification to lost-report owner.

**Schema impact:** None (existing tables). Could add `UnmatchedAt`, `UnmatchedByUserId`, `UnmatchReason` to `Match` or new `MatchHistory` table. Migration optional.

**Contract impact:**
- `DELETE /api/officer/matches/{id}` or `POST /api/officer/matches/{id}/unmatch` with reason.
- Officer only; match must exist; lost report not `Resolved`/`Cancelled`.

**Implementation steps:**
1. `OfficerService.UnmatchAsync(matchId, officerId, reason)`.
2. Transaction: delete `Match`, set lost report `Open`, set found item `Available`.
3. Optional: write audit event.
4. Controller endpoint.
5. Tests: unmatch rules, status reversion, audit.

**Effort:** Small-Medium (1-2 days)  
**Dependencies:** P1-1 Audit log (optional)

---

### P2-2: Reopen/Revert Rejected / Restore Cancelled/Resolved

**Description:** Allow reopening rejected found items; restoring cancelled/resolved lost reports (with constraints).

**Schema impact:** None.

**Contract impact:**
- `POST /api/officer/found-items/{id}/reopen` (Rejected → Pending Verification)
- `POST /api/lost-reports/{id}/restore` (Cancelled → Open; Resolved → Open only if no handover)

**Implementation steps:**
1. Service methods with validation (e.g., Resolved cannot restore if handover exists).
2. Controller endpoints.
3. Tests: valid/invalid transitions.

**Effort:** Small (1 day)  
**Dependencies:** None

---

### P2-3: Request More Claim Evidence Flow

**Description:** Officer can request additional evidence from claimant instead of approve/reject.

**Schema impact:** Add `Status = "EvidenceRequested"` to Claims CHECK constraint; `EvidenceRequestedAt`, `EvidenceRequestedByUserId`, `EvidenceRequestNote` to `Claim`. Migration required.

**Contract impact:**
- `PATCH /api/officer/claims/{id}/request-evidence` with note.
- Claimant can resubmit proof: `PATCH /api/claims/{id}/supplement` with new proof.

**Implementation steps:**
1. Add `EvidenceRequested` status to CHECK constraint + fields + migration.
2. `ClaimService.RequestEvidenceAsync`, `SupplementEvidenceAsync`.
3. Controllers.
4. Tests.

**Effort:** Small-Medium (1-2 days)  
**Dependencies:** None

---

### P2-4: Void / Correct Handover

**Description:** Allow officer to void or correct a handover (with audit trail) within a time window.

**Schema impact:** Add `VoidedAt`, `VoidedByUserId`, `VoidReason`, `IsVoided` to `Handover`. Migration required.

**Contract impact:**
- `POST /api/officer/handovers/{id}/void` with reason.
- Sets claim back to `Approved`, item back to `Claimed`, lost report back to `Matched` (if was Resolved).

**Implementation steps:**
1. Add fields to `Handover` + migration.
2. `OfficerService.VoidHandoverAsync` with transaction.
3. Controller.
4. Tests.

**Effort:** Small-Medium (1-2 days)  
**Dependencies:** P1-1 Audit log (recommended)

---

### P2-5: Claim Expiry / Auto-Release

**Description:** Auto-release `Claimed` items if claimant doesn't collect within X days; revert item to `Available`, claim to `Expired`.

**Schema impact:** Add `Status = "Expired"` to Claims CHECK; `ExpiresAt` to `Claim`. Migration required.

**Contract impact:** Background service (timer/hosted service) checks expired claims daily; marks `Expired`, sets item `Available`.

**Implementation steps:**
1. Add `Expired` status + `ExpiresAt` + migration.
2. `ClaimExpiryBackgroundService` (`IHostedService` + `Timer`) runs daily.
3. Logic: claims `Approved` with `ExpiresAt < now` and no handover → `Expired`, item `Available`.
4. Tests with mocked time.

**Effort:** Medium (2 days)  
**Dependencies:** None

---

### P2-6: Authenticated/Signed Upload Downloads + Orphan Cleanup

**Description:** Protect `/uploads/*` behind auth; signed URLs; cleanup orphan files when reports/items cancelled/deleted.

**Schema impact:** None.

**Contract impact:**
- `GET /api/uploads/{fileName}` (authenticated, returns file stream or 404/403)
- Cleanup runs on cancel/delete.

**Implementation steps:**
1. Replace `app.UseStaticFiles` for `/uploads` with controller action `UploadsController.GetFile(fileName)` with `[Authorize]`.
2. Serve file with `PhysicalFileResult`; check ownership/role (owner or officer/admin).
3. Orphan cleanup: when lost report cancelled or found item deleted, delete associated photo file.
4. Tests: auth required, owner access, other user 403, cleanup.

**Effort:** Medium (2 days)  
**Dependencies:** None

---

## P3 — Platform & Deployment

### P3-1: PDF Print Handover Receipt

**Description:** Generate PDF receipt for handover (claimant, item, ID masked, officer, time).

**Schema impact:** None.

**Contract impact:**
- `GET /api/officer/handovers/{id}/receipt.pdf` → `application/pdf` file.

**Implementation steps:**
1. Add `QuestPDF` or `iTextSharp` or `PdfPig` package.
2. `HandoverService.GenerateReceiptPdfAsync(handoverId)` → bytes.
3. Controller `File()` result.
4. Tests: verify PDF header bytes.

**Effort:** Small-Medium (1-2 days)  
**Dependencies:** None

---

### P3-2: SQL Server Deployment Path / Migrations

**Description:** Runtime is SQLite; Deliverable 2 SQL Server schema is conceptual. Decide deployment target, create SQL Server migrations, update root README.

**Schema impact:** Migration scripts for SQL Server (separate from SQLite migrations).

**Contract impact:** None (behavioral/deployment).

**Implementation steps:**
1. Team decision: SQLite vs SQL Server for production.
2. If SQL Server: `Add-Migration` for SQL Server, update `Program.cs` to use `UseSqlServer` conditionally.
3. Connection string config for both providers.
4. Update root `README.md` badge (SQL Server → SQLite or vice versa).
5. Test with SQL Server container in CI.

**Effort:** Medium (2-3 days)  
**Dependencies:** Team decision

---

## Recommended Implementation Sequence

| Order | Item | Tier | Reason |
| :--- | :--- | :--- | :--- |
| 1 | CI workflow | P0 | Fast win; protects all future work |
| 2 | Health checks | P0 | Fast win; ops visibility |
| 3 | Security headers + strict CORS | P0 | Production hardening |
| 4 | Structured logging + correlation IDs | P0 | Debuggability |
| 5 | Found-item photo upload | P1 | High user value; no schema change complexity |
| 6 | Lost-report photo replace/remove | P1 | High user value; no schema change |
| 7 | Audit log | P1 | Enables accountability; needed by P2 items |
| 8 | Notifications | P1 | Frontend bell currently mock |
| 9 | Officer intake metadata edit | P1 | Officer workflow gap |
| 10 | Report exports | P1 | Reporting completeness |
| 11 | Forgot-password / refresh tokens | P1 | Auth self-service |
| 12 | Unmatch/revert match | P2 | Lifecycle completeness |
| 13 | Reopen/revert/restore | P2 | Lifecycle completeness |
| 14 | Claim evidence flow | P2 | Claim workflow completeness |
| 15 | Void/correct handover | P2 | Handover completeness |
| 16 | Claim expiry | P2 | Automated ops |
| 17 | Authenticated uploads + cleanup | P2 | Security + storage hygiene |
| 18 | PDF receipt | P3 | Nice-to-have |
| 19 | SQL Server path | P3 | Deployment decision |
| 20 | Rate limiting + lockout | P0 | **Should be before production launch** |

> **Note:** Rate limiting/account lockout (P0-1) is listed first in tier but should be completed before any production deployment, even if implemented later in sequence.

---

## Definition of Done (per item)

- [ ] `docs/api-contract.md` updated with endpoint, request/response, errors
- [ ] Model + EF migration (if schema change)
- [ ] Service interface + implementation
- [ ] Controller with `[Authorize]`, Swagger XML docs, `ProducesResponseType`
- [ ] DI registration in `Program.cs`
- [ ] Integration test(s) in `tests/LostAndFound.Tests/` (34+ count grows)
- [ ] `dotnet build`: 0 warnings / 0 errors
- [ ] `dotnet test`: all pass
- [ ] `docs/backend-modules.md` updated if module behavior changes
- [ ] `docs/gap-analysis.md` status updated (Fixed → verify, or Deferred → In Progress)

---

## Immediate Next Step

Pick one item to start with. Recommended first: **CI workflow (P0-5)** — it's low-risk, fast, and protects every change that follows.

Which item would you like me to implement first? I can start with the contract update in `docs/api-contract.md`, then the code, tests, and docs for that single item.