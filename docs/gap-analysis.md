# Backend Gap Analysis — Modules, Fixes & Remaining Risks

**Project:** Haramaya University — Lost & Found Item Management System (Group 20)  
**Scope:** `backend/src/LostAndFound.Api` compared against `docs/api-contract.md`, `backend/README.md`, `docs/backend-modules.md`, and the frontend branch (`origin/frontend`).  
**Date:** 2026-12-30

**Status:** Backend hardening and audit/notification work is build/test verified: all 63 tests pass (50 HTTP integration tests and 13 direct service tests). The original 9-table baseline has been extended by `AuditEvents` and `Notifications`.

> **Summary:** The original 9-table baseline now has `AuditEvents` and `Notifications` tables through an EF migration. Audit writes cover selected successful mutations; notifications cover claim and officer workflow events. Remaining work includes audit old/new snapshots, email/SMS, exports, unmatch, found photos, and other backlog items listed below.

---

## 1. Critical Blockers — Fixed & Verified

| # | Original Finding | Status | Fix & Verification |
| :-: | :--- | :--- | :--- |
| **G-01** | No category/location list for non-admins | **Fixed** | Added `GET /api/reference/categories` and `GET /api/reference/locations` (any authenticated role, active rows only). Verified in `P0FixesTests.ReferenceData_RequiresAuth_AndReturnsOnlyActiveOptions` and Swagger test. |
| **G-02** | Missing date accepted as `0001-01-01`; zero ids ineffective | **Fixed** | `DateLost`/`DateFound` changed to nullable `DateOnly?` with `[Required]`; positive-id `[Range]` added across report, claim, match, and handover DTOs; services also reject missing dates. Verified in `P0FixesTests.MissingDatesAndIds_Return400ValidationEnvelope` (JSON + multipart + edit + zero claim id). |
| **G-03** | Deactivated/demoted users keep privileges until JWT expiry | **Fixed** | `JwtBearerEvents.OnTokenValidated` loads live user + role on every request; inactive/missing user fails auth (`401`); active principal rebuilt with current DB role (`403` immediately after demotion). Verified in `P0FixesTests.TokenRevalidation_DeactivationAndRoleChangeTakeEffectImmediately`. |
| **G-04** | No approved-claim queue, handover history, or receipt | **Fixed** | Added `GET /api/officer/claims/approved?readyOnly=`, `GET /api/officer/handovers?page=&pageSize=`, `GET /api/officer/handovers/{id}`; `HandoverResponseDto` expanded with claimant/item/lost-report/notes/receipt fields and masked `idDocumentNumberMasked`. Verified in `OfficerWorkflowTests.FullFlow_...` (includes history/detail/masking). |
| **G-05** | Claim state stale after handover | **Fixed (derived fields, no schema change)** | `Claim.status` remains `Approved`; handover exposed via `isHandedOver`, `handoverId`, `handedOverAt` in `MyActivity` and approved-claims list; `MyActivity` hides `storageBinCode`/`pickupInstructions` once handed over. Verified in `OfficerWorkflowTests.FullFlow_...`. |
| **G-06** | Missing read/detail/list endpoints for UI | **Fixed** | Added `GET /api/lost-reports`, `GET /api/lost-reports/{id}`, `GET /api/found-items/{id}`, `GET /api/officer/found-items` (+ status/keyword/pagination), `GET /api/officer/found-items/{id}`, `GET /api/officer/matches`, `GET /api/officer/matches/{id}`. Verified in `P0FixesTests` and Swagger test. |
| **G-07** | Matched item claimable by any user | **Fixed** | `ClaimService` blocks self-claims (`FoundByUserId == claimant`) and non-owner claims on matched items (`"This found item is reserved for the reporter of its matched lost report."`); approval path enforces the same rule. Verified in `OfficerWorkflowTests` and `P0FixesTests.MatchedItemClaim_IsReservedForLostReportOwner_AndPhoneIsValidated`. |

### Additional Fixes Implemented This Pass

| Area | Fix |
| :--- | :--- |
| Auth/accounts | Added `GET/PATCH /api/auth/me`, `POST /api/auth/change-password`; password max 72 chars; phone regex validation; JWT config fail-fast (`Jwt:Issuer`/`Audience`/`Key` ≥ 32 bytes); concurrent duplicate register `409`; `User.GetUserId()` helper. Verified in `P0FixesTests.ProfileAndPassword_...` and `AuthTests`. |
| Found-item lifecycle | Reporter can `PUT`/`DELETE` own `Pending Verification` found item; `FoundItemResponseDto` includes `categoryName`/`locationName`; public detail returns `Available` only and never `privateDetails`. Verified in `P0FixesTests.FoundItemDetail_UpdateWithdraw_AndOfficerInventory`. |
| Lost-report lifecycle | List/detail owner-only with status filter + pagination; update/cancel messages clarified; `dateLost` nullable validation. Verified in `P0FixesTests.LostReportListAndDetail_OwnerOnly_WithPagination`. |
| Search | Added `sort` (`newest`/`oldest`/`title`/`reference`), keyword max 100, public detail, `totalPages`; safe huge-page handling. Verified in existing `ReportingTests` + `P0FixesTests`. |
| Matching | Suggested matches restricted to unmatched `Available` item (`409` otherwise); match records list/detail. Verified in `P0FixesTests.SuggestedMatches_...`. |
| Claims | Pending claim withdrawal `DELETE /api/claims/{id}`; phone format validation; SQLite UNIQUE-only `409` mapping; matched reservation + self-claim guard. Verified in `P0FixesTests.ClaimWithdraw_...` and `OfficerWorkflowTests.ApproveClaim_AutoRejectsOtherPendingClaims`. |
| Handover | Full receipt DTO, history/detail endpoints, raw ID number never returned (masked `"****"` + last 4 chars), UNIQUE-only conflict mapping. Verified in `OfficerWorkflowTests.FullFlow_...`. |
| Dashboard | Richer lost/found/claim rows (`description`, `photoUrl`, match linkage, `rejectionNote`, item category/location/date, handover fields); status-aware `matchNotice`. Verified in `OfficerWorkflowTests.FullFlow_...`. |
| Admin users/roles | `GET /api/admin/roles`, `POST /api/admin/users`, `POST /api/admin/users/{id}/reset-password`; user list `search`/`roleId`/`isActive` filters; update requires at least one field and runs transactionally; duplicate create race `409`. Verified in `P0FixesTests.AdminUsers_...`. |
| Admin reference | Update allows name and/or `isActive` (empty update `400`); duplicate race handling via UNIQUE violation check. Verified by existing `AdminAndReportsTests` + `P0FixesTests`. |
| Uploads | Lost-report photos validate JPEG/PNG magic bytes in addition to content type/size. Verified in `P0FixesTests.SuggestedMatches_...`. |
| Pagination | Shared `PaginationHelper` (`page >= 1`, pageSize 1–100 default 12, safe skip overflow) and `PagedResult.TotalPages`; applied to found search, lost-reports list, officer inventory, matches, handovers. Verified in `P0FixesTests` (including `page=2147483647`). |
| Errors | SQLite UNIQUE detection helper; duplicate create races map to `409`; Swagger access/role notes via `SwaggerAuthorizationFilter`; XML docs on new DTO/controller members. `dotnet build` 0 warnings. |

---

## 2. Module-by-Module Status

### 2.1 Authentication & Accounts — US-01, US-02
**Fixed:** live user/role revalidation, profile GET/PATCH, change password, password max 72, phone validation, duplicate race 409, JWT fail-fast, normal 401/403 envelopes.
**Remaining / Deferred:**
- No forgot/reset password flow for users (admin reset exists), email verification, refresh-token rotation, logout/blacklist.
- Production per-IP rate limits protect login and registration (30 requests/minute); persistent account lockout/brute-force counters are not implemented.
- No forced password change for default seeded admin password `ChangeMe@123` or admin-created temporary passwords.
- No university-domain (`@haramaya.edu.et`) restriction confirmed; currently any valid email allowed.
- Token remains stateless JWT (24h); live DB check mitigates revocation but every request hits DB.

### 2.2 Lost Report Creation — US-03
**Fixed:** missing `dateLost` rejected `400`; zero/missing category/location ids rejected; magic-byte photo validation; reference validation shared; reference-code retry.
**Remaining / Deferred:**
- `/uploads` static files remain unauthenticated (no signed URL/auth download; no orphan cleanup when report cancelled; no image dimension/pixel-bomb check).
- Timezone uses `DateOnly.FromDateTime(DateTime.UtcNow)` while server-local `DateTime.Today` not used; confirm UTC/Addis Ababa day boundary policy.
- No duplicate-report detection or per-user report rate limits.
- No lost-report photo replace/remove on edit.

### 2.3 Found Item Creation — US-04
**Fixed:** missing `dateFound` rejected; ids validated; response includes `categoryName`/`locationName`; pending edit/withdraw added.
**Remaining / Deferred:**
- No found-item photo upload (SRS/UI may expect photos).
- No officer intake metadata editing (received date/time/place, private notes edit) beyond verify bin/reject note.
- No duplicate/spam detection.

### 2.4 Lost Report Edit, Cancel & View — US-05
**Fixed:** owner-only list/detail; edit/cancel nullable date validation; clearer messages; matching info in detail.
**Remaining / Deferred:**
- No restore/reopen cancelled/resolved report; no delete endpoint.
- No optimistic concurrency token (`RowVersion`); concurrent officer match vs owner edit relies on SQLite write serialization.
- Lost-report photo replace/remove is available through the dedicated owner-only photo endpoints; uploaded files remain public static content and no orphan-cleanup job exists.

### 2.5 Found Item Search & Reporter Pending Management — US-06
**Fixed:** public detail; sort options; keyword length cap; `totalPages`; safe pagination; pending reporter edit/withdraw; reference options available via `/api/reference/*`.
**Remaining / Deferred:**
- Only `Available` items in public search; users see own pending/rejected via `/api/my-activity` and can edit/withdraw pending.
- Keyword search uses `ToLower()` (SQLite ASCII/basic case-insensitivity); Amharic/Afaan Oromo behavior should be validated; no full-text/similarity search.
- Matched items still show `Available` publicly (intentional reservation rule documented in contract).
- Still no unauthenticated browsing (contract says authenticated only; confirm if intended).
- No found-item photo URL (no photo upload).

### 2.6 Officer Verification & Inventory — US-07
**Fixed:** inventory list by status + keyword + pagination; officer detail for any status with `privateDetails`, bin, rejection note, match/claim/handover linkage.
**Remaining / Deferred:**
- `GET /api/officer/found-items/pending` remains unpaginated (legacy queue endpoint; new inventory endpoint is paginated).
- No revert/reopen after verify/reject; no rejection notification to reporter.
- Verify accepts any bin string; no bins master list or uniqueness.
- Verify/reject writes are present in the audit log; safe old/new snapshots and richer verification history are not recorded.
- No found-item photo/evidence upload.

### 2.7 Matching — US-08
**Fixed:** suggestions require unmatched `Available` item; match records list/detail; reservation rule; positive-id validation; duplicate/unmatched conflicts clarified.
**Remaining / Deferred:**
- Suggestions only consider same category, location, date; no title/keyword similarity (confirm baseline requirement).
- No unmatch/revert endpoint; mistaken match is still final.
- Suggestions list unpaginated (typically small same-category set).
- No notification to lost-report owner when matched.

### 2.8 Claims Submission — US-09
**Fixed:** self-claim blocked; matched-item reservation enforced; phone format validation; positive id validation; pending claim withdrawal; SQLite UNIQUE-only conflict mapping.
**Remaining / Deferred:**
- No claim edit (withdraw + resubmit covers correction) or claim detail endpoint beyond `my-activity`.
- Claimants receive in-app notifications on submission, approval, rejection, and handover. Officers do not receive an in-app notification when a claim is submitted; email/SMS delivery is not implemented. Production claim submissions are rate limited per IP.
- Claim stays `Approved` after handover (derived `isHandedOver` fields documented for frontend).

### 2.9 Claim Review — US-10
**Fixed:** approved-claim queue (`readyOnly`); reservation enforcement; handover-aware fields; auto-reject others still works.
**Remaining / Deferred:**
- Pending/approved claim lists unpaginated.
- No "request more evidence" flow; no reviewer notes beyond rejection reason.
- Claimants receive in-app approval/rejection notifications, and approve/reject writes are audited. Audit old/new snapshots are not captured.
- No expiry/release of a `Claimed` item if claimant never collects.
- No optimistic concurrency token; unique approved-claim index + transaction guard concurrency.

### 2.10 Handover — US-11
**Fixed:** full receipt DTO/history/detail; masked ID number; UNIQUE-only conflict mapping; linked lost report resolution unchanged.
**Remaining / Deferred:**
- Raw `IdDocumentNumber` still stored plaintext in SQLite (PII); mask in API only. Consider encryption/retention policy.
- No void/correct handover endpoint; no PDF/print endpoint (frontend can print receipt data).
- A claimant in-app notification is created when handover is recorded; email/SMS and PDF receipt delivery are not implemented.
- Matched-item reservation now prevents handing over to the wrong lost report owner.

### 2.11 Personal Activity Dashboard — US-12
**Fixed:** richer rows (lost description/photo/match info/updatedAt; found rejection note; claim item reference/category/location/date); status-aware match notice; post-handover handover fields and hidden pickup fields.
**Remaining / Deferred:**
- Still unpaginated/unfiltered (loads entire user history in one response).
- No profile section here (profile endpoints exist separately).
- Caller-scoped notification list, unread count, and mark-read endpoints are implemented; delivery is in-app only.

### 2.12 Admin Reference Data & Options — US-13
**Fixed:** read-only active reference endpoints for all roles; update allows name and/or `isActive`; duplicate race `409`; Swagger docs updated.
**Remaining / Deferred:**
- Admin lists unpaginated/no search/sort; category/location create, update, and delete mutations are audited, but reference rows have no usage counts or `createdBy` fields.

### 2.13 Admin Users — US-13
**Fixed:** create user with role, roles list, list filters, reset password, empty PATCH validation, last-admin guard transactional, live token invalidation.
**Remaining / Deferred:**
- No delete user endpoint (deactivation covers), no single-user GET, or forced password change on next login; list is unpaginated. User create/update/reset-password writes are audited, without old/new snapshots.
- Admin-created temporary password returned nowhere (admin communicates out-of-band); no email invite.
- Self-modification allowed when another active admin exists (acceptable; consider blocking).

### 2.14 Reports — US-14
**Remaining / Deferred (unchanged this pass):**
- Only `GET /api/reports/summary`; no CSV/PDF export, monthly trends, per-status/per-claim/handover/rejected detail reports, or officer performance metrics.
- In-memory aggregation acceptable at demo scale; push to DB aggregates later.
- Aging list ignores date range by design (documented).
- Timezone basis and extreme date ranges not hardened.

### 2.15 Cross-Cutting / Platform
**Fixed:** consistent pagination helper on main lists; SQLite UNIQUE detection for new create/update paths; Swagger XML docs + access role notes; startup JWT validation; live token checks; magic-byte uploads; 63 automated tests (50 HTTP integration + 13 direct service tests).

**Remaining / Deferred:**

| Area | Remaining Gap | Action / Status |
| :--- | :--- | :--- |
| **Database baseline** | Runtime SQLite vs root README/Deliverable 2 SQL Server | Deployment decision pending; SQLite migration now extends the local schema from 9 to 11 tables |
| **Notifications** | In-app list/unread/mark-read and claim/officer event creation implemented; no email/SMS | Add delivery integration if required; frontend can use live endpoints |
| **Audit log** | Admin query and successful mutation events implemented; old/new value snapshots are not captured | Expand event coverage and capture safe change summaries if required |
| **Uploads** | `/uploads` remains public; lost-report photo replace/remove now validates signatures and cleans up replaced/removed managed files; no found photos or AV scanning | Authenticated download and found-item photo support remain open |
| **Rate limiting / abuse** | Production per-IP limits cover login/registration (30/min), submissions (10/min), and admin writes (20/min); Development limits are permissive; persistent account lockout is not implemented | Review proxy/IP configuration and pursue account lockout with an approved schema migration |
| **CORS / transport** | Origin allowlist is configurable and empty by default; HTTPS/HSTS is opt-in via `Https:Enabled`; security headers are added (CSP outside Development) | Configure production frontend origins and enable HTTPS at deployment |
| **Observability** | `/health`, `/health/live`, `/health/ready`, built-in JSON console logging, and `X-Correlation-Id` are implemented; no metrics | Add metrics if operationally required |
| **Report features** | No exports/trends/detailed reports | P1 product feature |
| **Unmatch / lifecycle reversals** | No unmatch, reject reopen, report restore | Confirm with SRS before contract change |
| **Concurrency** | SQLite serializes writes; no explicit optimistic concurrency tokens on report/claim edits | Monitor; add tokens if moving to SQL Server |
| **CI/testing** | 63 tests verify current backend (50 HTTP integration + 13 direct service tests); no CI workflow | CI intentionally left unimplemented; expand edge-case coverage as new stories are reviewed |
| **Frontend alignment** | Frontend still on mock API for many screens; status/field mismatches (e.g., mock `LF-`/`FF-` vs `LR-`/`FI-`, `Completed` vs `isHandedOver`) | Use `docs/api-contract.md` §6 Frontend Integration Notes; approve changes with Nedhi before merging |

---

## 3. Prioritized Remaining Backlog

### P1 — Product Completeness
1. **Audit log completeness** — add safe old/new change snapshots and test all remaining mutation routes.
2. **Notification delivery** — email/SMS and further event coverage if needed.
3. **Found-item photos** + orphan cleanup/authenticated download.
4. **Officer intake metadata edit** (private details, received date/time/place) and **revert/reopen rejected** flow.
5. **Match unmatch/rematch** with audit trail and notification to lost-report owner.
6. **Report expansion/export**: CSV/PDF, monthly trends, status/claim/officer breakdowns, DB-side aggregation.
7. **Officer notification for incoming claims**, richer notification delivery/templates, and optional "request more evidence" flow.
8. **Pagination/filtering** on `my-activity`, pending claim/queue lists, admin lists if data grows.

### P2 — Hardening / Operations
9. Persistent account lockout, refresh tokens/revocation, and logout; configure the CORS allowlist and HTTPS/HSTS for deployment.
10. Password force-change for seeded/administrator-set passwords; optional email verification/forgot-password.
11. Encrypt/protect stored handover ID numbers; retention/cleanup policy.
12. Metrics and CI workflow remain deferred; expand service edge-case tests as the stories evolve. Health checks, JSON console logging, and correlation IDs are implemented.
13. Timezone policy (UTC vs Addis Ababa) for date-only validations/reports; keyword search behavior for non-ASCII languages.
14. SQL Server deployment path/migration decision; align root README baseline.

---

## 4. Verification Snapshot

- `dotnet build` (backend solution): **0 warnings, 0 errors**.
- `dotnet test`: **63 passed, 0 failed, 0 skipped** (50 HTTP integration + 13 direct service tests) on `main` commit `6e9e273`.
- Swagger `/swagger/v1/swagger.json`: 57 generated `/api` operations expose schemas and `**Access:**` descriptions. Health routes are documented separately in `api-contract.md` and are not currently in the generated OpenAPI document.
- Verified runtime behaviors (see `P0FixesTests`, `OfficerWorkflowTests`, `AuthTests`, `ReportingTests`, `AdminAndReportsTests`):
  - Reference endpoints require auth and exclude inactive rows.
  - Missing dates/zero ids return `400` validation envelope.
  - Deactivated token → `401`; demoted officer token → `403` while campus endpoints still work.
  - Owner-only lost list/detail, pagination `totalPages`, huge page safe.
  - Pending found detail hidden publicly; reporter edit/withdraw; officer inventory/detail includes `privateDetails`; edited response omits it.
  - Matched-item reservation + self-claim block + phone validation.
  - Suggested matches reject non-Available item; spoofed PNG bytes rejected.
  - Claim withdrawal own/pending only; approved cannot be withdrawn; resubmission works.
  - Auth profile/change-password validation; admin create/filter/reset-password works.
  - Handover full receipt masked ID; history/detail; MyActivity post-handover fields; approved-claim queue.
- See [`api-contract.md`](./api-contract.md) for the authoritative request/response contract and §6 Frontend Integration Notes.
