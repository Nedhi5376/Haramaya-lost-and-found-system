# Backend Integration Update — 2026-12-30

**For:** Frontend developers integrating the live API.

**Verification:** `dotnet test LostAndFound.sln` → **71 passed, 0 failed**. This includes HTTP integration tests and direct service-level tests.

**Story test cases:** [`US-01 and US-02`](./us-01-us-02-acceptance-tests.md), [`US-03 to US-05`](./us-03-us-05-acceptance-tests.md), [`US-06 and US-07`](./us-06-us-07-acceptance-tests.md), and [`US-08 to US-14`](./us-08-us-14-acceptance-tests.md).
**Source of truth:** [`api-contract.md`](./api-contract.md); use `/swagger` in Development to inspect the live request and response schemas.

> The older [2026-12-28 update](./backend-update-2026-12-28.md) is historical. This page has the current integration status.

## Role access

| Role | Current API access |
| --- | --- |
| Campus User | Register/login; create and manage own lost reports; submit found reports; search available found items; edit/withdraw own pending found reports; submit/withdraw own pending claims; view own activity and notifications. |
| Lost & Found Officer | Verify/reject found reports; view private details; search officer inventory; suggest/confirm matches; review claims; record/view handovers; search available items; view summary reports. |
| System Administrator | Manage users, roles assigned to users, categories and locations; view summary reports and audit events. |

Lost/found report creation and personal lost-report routes require the `Campus User` role. Found-item search/detail accepts any authenticated role. Pending found-item edit/withdraw requires `Campus User` and ownership. Officer and administrator routes enforce their named role.

## Integration endpoints

### Campus User

| Need | Endpoint | Integration notes |
| --- | --- | --- |
| Register/login | `POST /api/auth/register`, `POST /api/auth/login` | Passwords are hashed. Auth responses return the current role and a JWT. |
| Profile/password | `GET /api/auth/me`, `PATCH /api/auth/me`, `POST /api/auth/change-password` | Authenticated. PATCH only sends fields being changed. |
| Create lost report | `POST /api/lost-reports` | `multipart/form-data`; `title`, `categoryId`, `locationId`, `dateLost`, `description`, optional `photo`. Photo must be real JPEG/PNG bytes and at most 2 MB. |
| Own lost reports | `GET /api/lost-reports?status=&page=&pageSize=`, `GET /api/lost-reports/{id}`, `PUT /api/lost-reports/{id}`, `PATCH /api/lost-reports/{id}/cancel` | Campus User only; own reports only. Edit/cancel is allowed while status is `Open`. Photo can be replaced/removed through `/api/lost-reports/{id}/photo` while Open. |
| Create found report | `POST /api/found-items` | JSON. New item starts as `Pending Verification`. `privateDetails` is stored for officers and omitted from campus-facing responses. |
| Search/detail | `GET /api/found-items?keyword=&categoryId=&locationId=&fromDate=&toDate=&sort=&page=&pageSize=`, `GET /api/found-items/{id}` | Any authenticated role. Only `Available` items are returned; `privateDetails` is never returned. |
| Correct/withdraw pending found report | `PUT /api/found-items/{id}`, `DELETE /api/found-items/{id}` | Campus User owner only, and only while `Pending Verification`. |
| Claim | `POST /api/claims`, `DELETE /api/claims/{id}` | Campus User only. Proof and contact phone are required. Only own Pending claims can be withdrawn. Duplicate active claims, self-claims, non-Available items, and non-owner claims on matched items return `409`. |
| My Activity | `GET /api/my-activity` | Own lost reports, found reports, and claims. A rejected claim includes `rejectionReason`; rejected found report includes `rejectionNote`; approved uncollected claims include pickup instructions and bin code. After handover those pickup fields are null and `isHandedOver=true`. |
| Notifications | `GET /api/notifications?isRead=&page=&pageSize=`, `GET /api/notifications/unread-count`, `PATCH /api/notifications/{id}/read`, `PATCH /api/notifications/read-all` | Authenticated; results are scoped to the caller. In-app notifications only; no email/SMS delivery. |

### Lost & Found Officer

| Need | Endpoint | Integration notes |
| --- | --- | --- |
| Verification queue/inventory | `GET /api/officer/found-items/pending`, `GET /api/officer/found-items?status=&keyword=&page=&pageSize=`, `GET /api/officer/found-items/{id}` | Officer-only. Inventory/detail includes `privateDetails`, bin, rejection, match, claim, and handover fields. |
| Verify/reject found report | `PATCH /api/officer/found-items/{id}/verify`, `PATCH /api/officer/found-items/{id}/reject` | Verify requires `storageBinCode`; it changes status to `Available`. Reject requires a reason and changes status to `Rejected`. |
| Matches | `GET /api/officer/found-items/{id}/suggested-matches`, `POST /api/officer/matches`, `GET /api/officer/matches`, `GET /api/officer/matches/{id}` | Suggestions are same-category open lost reports ranked by location/date. Confirming a match updates the owner’s My Activity notice. Match list is paginated. |
| Claim review | `GET /api/officer/claims/pending`, `PATCH /api/officer/claims/{id}/approve`, `PATCH /api/officer/claims/{id}/reject` | Pending rows include private item details and claimant proof. Approval marks the item `Claimed` and auto-rejects other Pending claims. Rejection requires a reason. |
| Pickup queue | `GET /api/officer/claims/approved?readyOnly=true` | `readyOnly=true` omits handed-over claims. Claim status stays `Approved`; use `isHandedOver`, `handoverId`, and `handedOverAt` for completion. |
| Handover | `POST /api/officer/handovers`, `GET /api/officer/handovers?page=&pageSize=`, `GET /api/officer/handovers/{id}` | Record approved claim, ID document type/number, and optional notes. Response includes receipt fields and `idDocumentNumberMasked`; raw number is not returned. Item becomes `Returned`; linked lost report becomes `Resolved`. |
| Summary reports | `GET /api/reports/summary?startDate=&endDate=` | Officer and Administrator. See report fields below. |

### System Administrator

| Need | Endpoint | Integration notes |
| --- | --- | --- |
| Users and roles | `GET /api/admin/users?search=&roleId=&isActive=`, `GET /api/admin/roles`, `POST /api/admin/users`, `PATCH /api/admin/users/{id}`, `POST /api/admin/users/{id}/reset-password` | Admin-only. Roles are fixed system roles; admins assign roles to accounts and activate/deactivate users. |
| Categories/locations | `/api/admin/categories` and `/api/admin/locations` (`GET`, `POST`, `PUT`, `DELETE`) | Admin-only. In-use records cannot be deleted; deactivate them instead. Reference option endpoints return active records only. |
| Audit events | `GET /api/audit?action=&entityType=&userId=&from=&to=&page=&pageSize=` | Admin-only, paginated. Records successful selected writes; old/new value snapshots are not currently captured. |
| Summary reports | `GET /api/reports/summary?startDate=&endDate=` | Same report contract as Officer. |

The summary response contains `totalLostReports`, `totalVerifiedFoundItems`, `totalReturnedItems`, `recoveryRatePercent`, `byCategory`, `byLocation`, and `agingUnclaimedItems`. The aging list contains currently Available items older than 30 days and is **not filtered by** `startDate`/`endDate`.

## Response and UI behavior to preserve

- All endpoints use the standard `{ success, message, data, errors }` envelope.
- Paginated data is nested in `data`: `{ items, totalCount, page, pageSize, totalPages }`. Paginated endpoints include found search, lost-report list, officer inventory, match records, handover history, notifications, and audit events.
- A handed-over claim remains `Approved`; display it as collected using `isHandedOver` rather than expecting a `Completed` status.
- On `401`, clear the token and send the user to login. On `403`, refresh `/api/auth/me` if the role may have changed.
- Category/location form options should come from `GET /api/reference/categories` and `GET /api/reference/locations`, not hardcoded lists.
- New audit and notification endpoints are implemented. Found-item photos, unmatching, report exports, email/SMS notifications, and SQL Server deployment are not implemented.

## Database and verification

### Comparison with the supplied relational schema

The supplied nine core relations match the backend's original model: `Roles`, `Users`, `ItemCategories`, `CampusLocations`, `LostReports`, `FoundItems`, `Matches`, `Claims`, and `Handovers`. Their 16 foreign-key relationships and listed unique attributes are represented in EF Core. The two one-to-one match keys (`Matches.LostReportId`, `Matches.FoundItemId`) and the one-to-one handover key (`Handovers.ClaimId`) are unique in the model.

The current SQLite runtime adds `AuditEvents` and `Notifications`, each with a foreign key to `Users`, so the current model has 11 tables and 18 foreign keys. It also has additional database constraints beyond the supplied relational list: allowed-status/workflow checks for lost reports, found items, and claims; photo metadata checks; a minimum claim-proof length; and filtered unique indexes allowing only one active claim per user/item and one approved claim per item.

This comparison is against the relational design text, not a database file or full DDL. Column types, nullability, collation, actual indexes, and existing data still need checking against the database itself when it is supplied. The generated migrations target SQLite; they are not a ready SQL Server deployment path.

From `backend/`, run:

```sh
dotnet build LostAndFound.sln
dotnet test LostAndFound.sln
```

Current result on `be/reconcile-contract-acceptance-tests`: `dotnet build LostAndFound.sln` succeeded with **0 warnings, 0 errors** and `dotnet test LostAndFound.sln` completed with **71 passed, 0 failed, 0 skipped** (including 8 new HTTP integration tests in `AcceptanceGapTests.cs`).
