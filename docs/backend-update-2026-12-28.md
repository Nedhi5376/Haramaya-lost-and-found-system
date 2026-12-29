# Backend Update Summary — 2026-12-28

> **Historical update; superseded.** For current roles, endpoints, database status, and test results, use [Backend Integration Update — 2026-12-30](./backend-update-2026-12-30.md). This older snapshot is retained only as history.

**Branch:** `be/module-hardening-docs-tests`  
**Commit:** `63884de` (this document and any follow-up doc commit are on the same branch)  
**PR link:** https://github.com/Nedhi5376/haramaya-lost-and-found-system/pull/new/be/module-hardening-docs-tests  
**Verification:** `dotnet build` → 0 warnings / 0 errors · `dotnet test` → **34/34 passed** · Swagger → **50 operations**

> **Audience:** Frontend developers (Nedhi, Nejash), backend developers (Burka), and project coordinator (Yihune).  
> **Read before wiring live API:** [`docs/api-contract.md`](./api-contract.md) — especially **§6 Frontend Integration Notes**.  
> **Full module behavior:** [`docs/backend-modules.md`](./backend-modules.md) · **Gap backlog:** [`docs/gap-analysis.md`](./gap-analysis.md).

---

## 1. What Was Updated Today

### 1.1 New Endpoints Available Now
| Area | Endpoint | Access / Purpose |
| :--- | :--- | :--- |
| Reference options | `GET /api/reference/categories` · `GET /api/reference/locations` | Any authenticated role; active options only (`{ categoryId/locationId, name }`) |
| Account profile | `GET /api/auth/me` · `PATCH /api/auth/me` · `POST /api/auth/change-password` | Any authenticated role |
| Lost reports | `GET /api/lost-reports?status=&page=&pageSize=` · `GET /api/lost-reports/{id}` | Owner only; paginated list/detail |
| Found items | `GET /api/found-items/{id}` · `PUT /api/found-items/{id}` · `DELETE /api/found-items/{id}` | Public detail = `Available` only; edit/delete = reporter only while `Pending Verification` |
| Claims | `DELETE /api/claims/{id}` | Campus User withdraws own `Pending` claim |
| Officer inventory | `GET /api/officer/found-items?status=&keyword=&page=&pageSize=` · `GET /api/officer/found-items/{id}` | Officer; all statuses with officer-only fields |
| Match records | `GET /api/officer/matches` · `GET /api/officer/matches/{id}` | Officer; paginated match list/detail |
| Approved claims | `GET /api/officer/claims/approved?readyOnly=` | Officer; `readyOnly=true` = pickup/handover queue |
| Handover receipts | `GET /api/officer/handovers` · `GET /api/officer/handovers/{id}` | Officer; paginated history and single receipt |
| Admin users/roles | `GET /api/admin/roles` · `POST /api/admin/users` · `POST /api/admin/users/{id}/reset-password` | System Administrator; existing `GET /api/admin/users` now supports `search`, `roleId`, `isActive` filters |

### 1.2 Security & Validation Fixes
- Missing `dateLost`/`dateFound` now returns `400` validation envelope (no more `0001-01-01`).
- Non-positive ids (`categoryId`, `locationId`, `foundItemId`, `lostReportId`, `claimId`, `roleId`) rejected with `400`.
- Passwords limited to **8–72 characters**; phone format validated (7–25 valid characters).
- Lost-report photo uploads checked against **JPEG/PNG magic bytes** (not only `Content-Type`).
- JWT configuration validated at startup fail-fast (`Jwt:Issuer`, `Jwt:Audience`, `Jwt:Key` ≥ 32 bytes).
- **Live token revalidation:** every authenticated request checks the live user + role in the DB.
  - Deactivated/deleted user’s existing token → `401`
  - Role changed/demoted → `403` on routes no longer allowed; new role applies immediately
- SQLite UNIQUE constraint races now map to `409` instead of `500`.

### 1.3 Business Rule Updates
- Users cannot claim a found item they reported themselves (`409`).
- A matched `Available` item is **reserved for the reporter of its matched lost report**; other claimants get `409` `"This found item is reserved for the reporter of its matched lost report."`
- Suggested matches only work for an unmatched `Available` found item (`409` otherwise).
- Claim statuses remain `Pending | Approved | Rejected`; handover completion is exposed through derived fields:
  - `MyActivity` claims and officer approved-claims list include `isHandedOver`, `handoverId`, `handedOverAt`.
  - After handover, `MyActivity` hides `storageBinCode` and `pickupInstructions`.
- Handover responses return **`idDocumentNumberMasked`** (`"****"` + last 4 chars); raw ID document number is never returned.
- Last active System Administrator guard runs inside a transaction; empty admin user PATCH is rejected `400`.
- Pending found reports can be edited or withdrawn by the reporter before officer verification.

### 1.4 Response Shape Changes Frontend Must Handle
- **Paginated endpoints** return `data = { items, totalCount, page, pageSize, totalPages }`:
  - `GET /api/found-items`
  - `GET /api/lost-reports`
  - `GET /api/officer/found-items`
  - `GET /api/officer/matches`
  - `GET /api/officer/handovers`
- `FoundItemResponseDto` (create/update) now includes `categoryName` and `locationName`.
- `MyActivity` rows now include richer fields:
  - Lost reports: `description`, `photoUrl`, `matchId`, `matchedFoundItemId`, `matchedFoundItemReferenceCode`, `updatedAt`, status-aware `matchNotice`.
  - Found reports: `publicDescription`, `rejectionNote`.
  - Claims: found item reference/title/category/location/date, handover fields.
- `HandoverResponseDto` is now a full receipt shape (claimant, item, lost report, notes, masked ID, officer/time).
- Swagger includes `**Access:**` role notes and all 50 operations.

---

## 2. Frontend — What To Apply / Update

1. **Read** [`docs/api-contract.md`](./api-contract.md) **§6 Frontend Integration Notes** before wiring live API.
2. Replace hardcoded category/location options with:
   - `GET /api/reference/categories`
   - `GET /api/reference/locations`
3. Update paginated screens to read `data.items` and `data.totalPages` (do not expect a bare array).
4. Wire these screens/actions:
   - Profile view/update + change password
   - Lost report list/detail screen
   - Public found item detail
   - Edit/withdraw pending found report
   - Withdraw pending claim button
   - Officer inventory filtered by status + officer item detail
   - Match Records list/detail
   - Approved-claims pickup queue using `readyOnly=true`
   - Handover receipt/history using masked ID
   - Admin Users create/filter/reset and roles from `/api/admin/roles`
5. Use `isHandedOver` to show claim as **Completed / Collected**; do **not** wait for a new `Completed` status.
6. Handle auth transitions:
   - On `401`: clear stored token and redirect to login (could mean deactivated account).
   - On `403`: refresh current user via `GET /api/auth/me` and update UI/navigation.
7. Handle new validation errors: missing dates/ids, invalid phone, password > 72 chars, invalid/spoofed image.
8. Keep mock data only for the not-yet-implemented features in Section 3, and clearly label those screens as planned/mock.

---

## 3. NOT Implemented Yet (Still Deferred / Mock Only)

> These items are **not** in this branch. Frontend should keep mock data or hide/label them as not yet available. Do not assume these endpoints exist.

### 3.1 Not Implemented — Backend Features
| Feature | Status / Notes |
| :--- | :--- |
| **Audit log** (`/api/admin/audit` or audit events) | ❌ Not implemented. No audit table/endpoint. Frontend Admin AuditLog screen remains mock/planned. |
| **Notifications** (`GET /api/notifications`, mark read, email/SMS) | ❌ Not implemented. No notifications table/endpoint. Frontend notification bell remains mock/planned. |
| **Unmatch / revert confirmed match** | ❌ Not implemented. Match confirmation is final; matched lost report cannot be edited/cancelled. |
| **Found-item photo upload** | ❌ Not implemented. Found items have no photo field/upload endpoint. |
| **Lost-report photo replace/remove on edit** | ❌ Not implemented. Photo is preserved on edit; only optional photo on create exists. |
| **Officer editing found-item details/privateDetails or intake metadata** | ❌ Not implemented. Officer only verifies (bin code) or rejects (note); no received date/time/place or private-details edit endpoint. |
| **Reopen/revert rejected found item or restore cancelled/resolved lost report** | ❌ Not implemented. |
| **Report exports (CSV/PDF), monthly trends, detailed/breakdown reports** | ❌ Not implemented. Only `GET /api/reports/summary` exists. |
| **User forgot-password / email verification / refresh tokens / logout blacklist** | ❌ Not implemented. Admin reset-password exists only. |
| **Request more claim evidence flow** | ❌ Not implemented. Claims support approve/reject/withdraw only. |
| **Void/correct handover** | ❌ Not implemented. Handover is final; receipt history is read-only. |
| **Claim expiry/auto-release for uncollected items** | ❌ Not implemented. |
| **Authenticated/signed upload downloads + orphan cleanup** | ❌ Not implemented. `/uploads/*` is still public static content. |
| **PDF/print handover receipt endpoint** | ❌ Not implemented. Receipt data is available via JSON; frontend prints client-side. |
| **Rate limiting, account lockout, strict CORS, HTTPS/HSTS/security headers** | ❌ Not implemented (production hardening backlog). |
| **Health checks, structured logging/metrics, CI workflow** | ❌ Not implemented. |
| **SQL Server deployment path/migrations** | ❌ Not implemented. Local runtime remains SQLite; Deliverable 2 SQL Server schema is conceptual baseline. |
| **Database schema changes** | None made. 9-table baseline preserved. Any new module (audit/notifications) needs team agreement and contract update first. |

### 3.2 Remaining Partial / Known Limitations
- `GET /api/officer/found-items/pending`, `GET /api/officer/claims/pending`, `GET /api/officer/claims/approved`, and `GET /api/admin/users` remain **unpaginated** (the new inventory/matches/handovers/lost-reports/found-search endpoints are paginated).
- `GET /api/my-activity` remains **unpaginated** and returns the caller’s full lists.
- Keyword search uses SQLite `ToLower()` behavior; non-ASCII (Amharic/Afaan Oromo) search should be tested.
- Suggested matches still rank only **same-category** open reports by location/date; no title/keyword similarity.
- Matched items still appear `Available` in public search (reservation enforced on claim submission/approval).
- Handover raw ID document number is stored plaintext in SQLite (masked in all API responses only).
- Timezone for date-only comparisons uses UTC `DateOnly`; confirm if Addis Ababa local-day policy is needed.
- Seeded/default admin password `ChangeMe@123` remains for local demo; change before shared deployment.

---

## 4. Verification / How To Check

1. Checkout branch `be/module-hardening-docs-tests`.
2. From `backend/`: run `dotnet build` and `dotnet test` → expect 0 warnings/errors and **34/34 tests passed**.
3. Run API in Development: `ASPNETCORE_ENVIRONMENT=Development dotnet run` from `backend/src/LostAndFound.Api/` (ensure `Jwt:Key` is set in user-secrets).
4. Open `/swagger`, login with a demo account, inspect new endpoints and `**Access:**` descriptions.
5. Review docs:
   - [`docs/api-contract.md`](./api-contract.md) §6 Frontend Integration Notes
   - [`docs/backend-modules.md`](./backend-modules.md)
   - [`docs/gap-analysis.md`](./gap-analysis.md)
   - [`backend/README.md`](../backend/README.md)

---

## 5. Team Notification Message (SMS / WhatsApp / Slack)

Copy-paste this message to the team chat to clearly communicate what is and is NOT implemented on branch `be/module-hardening-docs-tests`:

```
📢 Backend Update — 2026-12-29 (branch be/module-hardening-docs-tests)

✅ Implemented & tested (34/34 tests passed):
- Reference endpoints: GET /api/reference/categories, GET /api/reference/locations
- Auth: GET/PATCH /api/auth/me, POST /api/auth/change-password
- Lost reports: GET list/detail, owner edit/cancel
- Found items: GET detail, PUT/DELETE pending item by reporter
- Claims: DELETE withdraw own pending claim
- Officer: inventory list/detail, matches list/detail, approved-claims queue (readyOnly=true), handover history/receipts
- Admin: roles list, create user, reset password, user list filters
- Pagination: totalPages on main lists; live token revalidation; masked handover ID numbers
- Swagger: 50 operations with access notes

❌ NOT Implemented Yet (Still Deferred / Mock Only):
- Audit log /admin/audit
- Notifications GET /api/notifications + email/SMS
- Unmatch / revert confirmed match
- Found-item photo upload
- Lost-report photo replace/remove on edit
- Officer editing found-item details / intake metadata / privateDetails
- Reopen/revert rejected item; restore cancelled/resolved report
- Report exports CSV/PDF, monthly trends, detailed reports
- Forgot-password / email verification / refresh tokens / logout blacklist
- Request more claim evidence flow
- Void/correct handover
- Claim expiry/auto-release for uncollected items
- Authenticated/signed upload downloads + orphan cleanup
- PDF/print handover receipt endpoint
- Rate limiting, account lockout, strict CORS, HTTPS/HSTS/security headers
- Health checks, structured logging/metrics, CI workflow
- SQL Server deployment path/migrations (runtime stays SQLite)
- No schema changes (9-table baseline preserved)

⚠️ Frontend: keep mock data or hide/label these as not yet available. Do not assume these endpoints exist.
📄 Full details: docs/backend-update-2026-12-28.md | PR: https://github.com/Nedhi5376/haramaya-lost-and-found-system/pull/new/be/module-hardening-docs-tests
```

## 6. Coordination Rule

Per `docs/api-contract.md`: **do not silently change agreed endpoints, field names, status strings, or error formats.** Any further feature/contract change (including audit log, notifications, exports, unmatch, photos, or status additions) must be agreed with **Yihune (Backend Core)** and **Nedhi (Frontend Core)** and documented in `docs/api-contract.md` first.
