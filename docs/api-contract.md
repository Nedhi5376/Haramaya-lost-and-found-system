# Backend–Frontend API Contract Agreement

**Project:** Haramaya University — Lost and Found Item Management System (Group 20)  
**Contract Owners:** Yihune Belay (Backend Core) & Nedhi Jemal (Frontend Core)  
**Implementers:** Burka Mahammed (Backend Developer) & Nejash Anwar (Frontend Developer)  
**Baseline Documents:** `miniSRS_group20.pdf` (14 User Stories) · `Group20_Deliverable2.pdf` (Microsoft SQL Server, 9 Tables, 3NF)  
**Live Docs:** `/swagger` (enabled in Development once `backend/` is running; mirrors this contract)  
**Module Guide:** [`backend-modules.md`](./backend-modules.md) (how each backend module/feature works)  
**Latest Backend Integration Update (2026-12-30):** [`backend-update-2026-12-30.md`](./backend-update-2026-12-30.md) (current role access, endpoints, response behavior, database status, and verification)
**US-01 / US-02 test cases:** [`us-01-us-02-acceptance-tests.md`](./us-01-us-02-acceptance-tests.md) (criterion-by-criterion backend tests and frontend-only checks)
**US-03 to US-05 test cases:** [`us-03-us-05-acceptance-tests.md`](./us-03-us-05-acceptance-tests.md) (reporting, photo, ownership, and status behavior)
**US-06 / US-07 test cases:** [`us-06-us-07-acceptance-tests.md`](./us-06-us-07-acceptance-tests.md) (search filters, privacy, empty results, and officer verification)
**US-08 to US-14 test cases:** [`us-08-us-14-acceptance-tests.md`](./us-08-us-14-acceptance-tests.md) (matching, claims, handovers, dashboard, admin, and reports)

> **Rule:** Neither team silently changes an agreed endpoint, field name, status string, or error format. Any change requires approval from both Yihune and Nedhi and an update to this file first.

---

## 1. Base URL, Route Prefixes & Shared Conventions

* **Base URL:** `/api`
* **Auth Header (protected routes):** `Authorization: Bearer <jwt_token>`
* **Content Type:** `application/json` *(exceptions: `POST /api/lost-reports` and `PUT /api/lost-reports/{id}/photo` use `multipart/form-data` for photo upload)*
* **JSON Casing:** `camelCase` for all request and response keys
* **Date-Only Fields:** `"YYYY-MM-DD"` (e.g., `dateLost`, `dateFound`, `startDate`, `endDate`)
* **Timestamp Fields:** ISO 8601 UTC string (e.g., `"2026-12-22T14:30:00Z"`)
* **Exact Role Strings:** `"Campus User"` · `"Lost & Found Officer"` · `"System Administrator"`
* **Exact Status Values:**
  * `LostReports.status`: `"Open"` | `"Matched"` | `"Resolved"` | `"Cancelled"`
  * `FoundItems.status`: `"Pending Verification"` | `"Available"` | `"Claimed"` | `"Returned"` | `"Rejected"`
  * `Claims.status`: `"Pending"` | `"Approved"` | `"Rejected"`
* **Privacy Rule (`NFR-03`):** `privateDetails` is never returned in any endpoint accessible to `Campus User`.
* **Live Account Revalidation:** Every authenticated request re-checks the JWT's user against the database. Deactivation/deletion immediately returns `401` for existing tokens, and role changes immediately apply the user's current role (`403` on routes their new role cannot access) without waiting for token expiry.
* **Pagination Convention (`PagedResult<T>`):** `GET /api/found-items`, `GET /api/lost-reports`, `GET /api/officer/found-items`, `GET /api/officer/matches`, `GET /api/officer/handovers`, `GET /api/notifications`, and `GET /api/audit` return `data = { items, totalCount, page, pageSize, totalPages }`. Defaults are `page=1`; `pageSize=12` for standard lists and notifications, and `pageSize=20` for audit. The standard list endpoints clamp `page` below `1` to `1` and `pageSize` into `1`–`100`; for notifications and audit, frontend clients should send `page >= 1` and `pageSize` from `1` to `100` because supplied values are currently passed through.
* **Masked / Private Data:** `passwordHash` is never returned; `privateDetails` is only returned to `Lost & Found Officer` endpoints; handover responses expose `idDocumentNumberMasked` (never the raw ID number).

> **Implementation note:** Local development runs on **SQLite** (`haramaya_lost_found.db`) with 11 runtime tables. Deliverable 2 describes the original nine-relation logical schema; SQL Server deployment migrations are not implemented. The live **Swagger UI** at `/swagger` documents the generated `/api` operations with schemas, access notes, and controller-declared response codes. The `/health`, `/health/live`, and `/health/ready` routes are documented below but are not currently included in the generated OpenAPI document; global framework responses are described here separately.

### Route Prefixes by Access Level
* `/api/auth/*` — Public registration & login; authenticated `me` and password management
* `/api/reference/*` — Authenticated (any role): read-only active categories and campus locations
* `/api/lost-reports/*` — Campus User only; list/detail/edit/cancel are owner-only
* `/api/found-items/*` — `POST` and `PUT`/`DELETE` pending owner operations require `Campus User`; `GET` search/detail accepts any authenticated role and returns only `Available` items
* `/api/claims/*` — `Campus User` only (submit/withdraw ownership claim)
* `/api/my-activity` — Authenticated (any role; returns only the caller's records)
* `/api/notifications/*` — Authenticated (any role; caller's notifications only)
* `/api/audit` — `System Administrator` only
* `/api/officer/*` — `Lost & Found Officer` only
* `/api/admin/*` — `System Administrator` only
* `/api/reports/*` — `Lost & Found Officer` or `System Administrator`

---

## 2. Standard Response & Error Envelopes

### Success Envelope (`200 OK` / `201 Created`)
```json
{
  "success": true,
  "message": "Operation completed successfully.",
  "data": {},
  "errors": null
}
```

### Error Envelope (`400` / `401` / `403` / `404` / `409` / `500`)
```json
{
  "success": false,
  "message": "Validation failed.",
  "data": null,
  "errors": {
    "email": ["Email is already registered."]
  }
}
```
* Internal stack traces, SQL errors, and server paths are never returned (`NFR-09`).
* **Authentication/authorization failures also use this envelope:**
  * `401` — `"Authentication is required, or the token is invalid or expired."`
  * `403` — `"You do not have permission to access this resource."`
* **Model validation failures** (`400`) use the same envelope with field-keyed `errors` (e.g. `{ "email": ["The Email field is not a valid e-mail address."] }`).
* **Routing/framework status pages** are wrapped in the same envelope: unknown route `404` `"Resource not found."`, wrong method `405` `"Method not allowed."`, unsupported content type `415` `"Unsupported media type."`, other status pages `"Request failed with status code {code}."`.

---

## 3. Standard HTTP Status Codes

| Status Code | Meaning | When Used in This System |
| :---: | :--- | :--- |
| **`200 OK`** | Request succeeded | Successful login, GET lists/details, PUT/PATCH updates, report generation |
| **`201 Created`** | Resource created | Registration, admin user creation, lost/found report creation, match creation, claim submission, handover recording, new category/location |
| **`400 Bad Request`** | Validation or input rule error | Missing required fields/dates, non-positive ids (`categoryId`, `locationId`, `foundItemId`, `lostReportId`, `claimId`), invalid email/phone, password `< 8` or `> 72` chars, future date, invalid/spoofed photo (> 2 MB or not valid JPG/PNG bytes), proof `< 15` chars, missing bin code/rejection note/reason, empty admin-user PATCH, `startDate > endDate` |
| **`401 Unauthorized`** | Not authenticated | Missing/expired/invalid JWT, wrong email/password, deactivated account login, or an existing token whose user was deactivated/deleted |
| **`403 Forbidden`** | Authenticated but not allowed | Wrong role (e.g., Campus User calling `/api/officer/*` or `/api/admin/*`, including immediately after a role change) or trying to view/edit/cancel/withdraw another user's report |
| **`404 Not Found`** | Resource not found | Invalid `lostReportId`, `foundItemId`, `claimId`, `matchId`, `handoverId`, `userId`, `categoryId`, or `locationId`; non-`Available` item on public found-item detail |
| **`409 Conflict`** | Business rule / duplicate conflict | Duplicate email, duplicate active claim on same item, claiming own found report, claiming a matched item as anyone other than the matched lost-report owner, claiming non-`Available` item, editing/cancelling non-`Open` report, matching `Resolved`/`Cancelled`/already-matched records, suggested matches for non-`Available`/already-matched item, duplicate handover, duplicate category/location name, deleting in-use category/location, removing the last active administrator |
| **`500 Internal Server Error`** | Unexpected server error | Unhandled exception caught by `GlobalExceptionMiddleware` (returns safe generic message) |

---

## 4. Detailed Endpoints by User Story (`US-01` – `US-14`)

### US-01: User Registration
* **Method & Endpoint:** `POST /api/auth/register`
* **Access:** Public
* **Request JSON:**
```json
{
  "fullName": "Abebe Kebede",
  "email": "abebe.kebede@haramaya.edu.et",
  "phoneNumber": "+251911223344",
  "password": "Password123!"
}
```
* **Response (`201 Created`):**
```json
{
  "success": true,
  "message": "Account registered successfully.",
  "data": {
    "userId": 12,
    "fullName": "Abebe Kebede",
    "email": "abebe.kebede@haramaya.edu.et",
    "roleName": "Campus User"
  }
}
```
* **Validation & Errors:** `400` missing/invalid email/name/phone (phone must be 7–25 valid characters), password `< 8` or `> 72` chars · `409` `"Email is already registered."`

---

### US-02: User Login
* **Method & Endpoint:** `POST /api/auth/login`
* **Access:** Public
* **Request JSON:**
```json
{
  "email": "abebe.kebede@haramaya.edu.et",
  "password": "Password123!"
}
```
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Login successful.",
  "data": {
    "token": "<jwt_token>",
    "expiresAt": "2026-12-23T14:30:00Z",
    "user": {
      "userId": 12,
      "fullName": "Abebe Kebede",
      "email": "abebe.kebede@haramaya.edu.et",
      "roleName": "Campus User"
    }
  }
}
```
* **Validation & Errors:** `400` missing/invalid email or password · `401` `"Invalid email or password."` for wrong credentials or deactivated account (`IsActive = 0`) · `403` returned on protected routes when role does not match.

#### Authenticated Account Endpoints
* `GET /api/auth/me` — any authenticated role; returns `{ userId, fullName, email, phoneNumber, roleId, roleName, isActive, createdAt }`.
* `PATCH /api/auth/me` — body `{ "fullName?": "New Name", "phoneNumber?": "+2519..." }`; at least one field required, omitted field stays unchanged; returns updated profile (`400` blank name/overlong/invalid phone, `401` inactive account).
* `POST /api/auth/change-password` — body `{ "currentPassword": "...", "newPassword": "..." }`; `newPassword` 8–72 chars and must differ from current; returns `200` with `data: null`.

---

### US-03: Report Lost Item
* **Method & Endpoint:** `POST /api/lost-reports`
* **Access:** `Campus User` only
* **Content Type:** `multipart/form-data`
* **Request Fields:**
  * `title` (string, required, max 100)
  * `categoryId` (int, required)
  * `locationId` (int, required)
  * `dateLost` (`"YYYY-MM-DD"`, required, `<= today`)
  * `description` (string, required, max 1000)
  * `photo` (file, optional, `image/jpeg` or `image/png`, `<= 2097152` bytes / 2 MB)
* **Response (`201 Created`):**
```json
{
  "success": true,
  "message": "Lost item report submitted successfully.",
  "data": {
    "lostReportId": 45,
    "referenceCode": "LR-2026-000045",
    "categoryId": 1,
    "locationId": 3,
    "title": "Black HP Laptop Charger",
    "description": "Black HP 65W charger left near reading table 4.",
    "dateLost": "2026-12-20",
    "photoUrl": "/uploads/lost-photos/a1b2c3.png",
    "status": "Open",
    "createdAt": "2026-12-22T10:15:00Z"
  },
  "errors": null
}
```
* **Reference Code Format:** `LR-YYYY-XXXXXX` (for example `LR-2026-000045`).
* **Validation & Errors:** `400` model-validation envelope for missing/zero `categoryId`/`locationId`, missing `dateLost`, missing/too-long title/description · `400` `"Date lost cannot be in the future."` · `400` invalid file type, size > 2 MB, or file bytes failing JPEG/PNG signature check (`"File content does not match a valid JPEG or PNG image."`) · `400` inactive category/location · `404` nonexistent `categoryId` or `locationId`.

---

### US-04: Report Found Item
* **Method & Endpoint:** `POST /api/found-items`
* **Access:** `Campus User` only
* **Request JSON:**
```json
{
  "title": "Black HP Laptop Charger",
  "categoryId": 1,
  "locationId": 3,
  "dateFound": "2026-12-20",
  "publicDescription": "65W HP charger found near reading table 4.",
  "privateDetails": "Small white tape with initials AK near the plug."
}
```
* **Response (`201 Created`):**
```json
{
  "success": true,
  "message": "Found item report submitted and awaiting verification.",
  "data": {
    "foundItemId": 18,
    "referenceCode": "FI-2026-000018",
    "categoryId": 1,
    "categoryName": "Electronics",
    "locationId": 3,
    "locationName": "Main Library",
    "title": "Black HP Laptop Charger",
    "publicDescription": "65W HP charger found near reading table 4.",
    "dateFound": "2026-12-20",
    "status": "Pending Verification",
    "createdAt": "2026-12-22T10:20:00Z"
  },
  "errors": null
}
```
* **Reference Code Format:** `FI-YYYY-XXXXXX` (for example `FI-2026-000018`).
* **Privacy:** `privateDetails` is stored for officer review but is never included in this response DTO.
* **Validation & Errors:** `400` model-validation envelope for missing `dateFound`, missing/zero `categoryId`/`locationId`, missing/too-long text · `400` `"Date found cannot be in the future."` · `400` inactive category/location · `404` nonexistent `categoryId` or `locationId` · Item stays hidden from `US-06` public search until verified.

#### Reporter Edit / Withdraw While Pending
* `PUT /api/found-items/{id}` — `Campus User` owner only, item must be `Pending Verification`.
  * **Request JSON:** same fields as `POST /api/found-items` (`title`, `categoryId`, `locationId`, `dateFound`, `publicDescription`, optional `privateDetails`).
  * **Response (`200 OK`):** `FoundItemResponseDto` (same shape as create, including `categoryName`/`locationName`; `privateDetails` never returned).
  * **Errors:** `400` validation/future date/inactive reference · `401` · `403` not reporter · `404` not found · `409` `"Only found items pending verification can be modified."`
* `DELETE /api/found-items/{id}` — `Campus User` owner only, item must be `Pending Verification`; deletes the pending report.
  * **Response (`200 OK`):** `{ success: true, message: "Found item report withdrawn.", data: null, errors: null }`.
  * **Errors:** `401` · `403` not reporter · `404` not found · `409` `"Only found items pending verification can be withdrawn."`

---

### US-05: View, Edit or Cancel Lost Report
#### 0. List / View Own Lost Reports
* **Method & Endpoint:** `GET /api/lost-reports?status=&page=1&pageSize=12`
* **Access:** `Campus User` only (returns only the caller's reports)
* **Query Parameters:** optional `status` (`Open` | `Matched` | `Resolved` | `Cancelled`), `page` (1-based, default 1, values below 1 clamp to 1), `pageSize` (default 12, max 100).
* **Response (`200 OK`):** `data` is `PagedResult<LostReportDetailDto>`: `{ items, totalCount, page, pageSize, totalPages }`. Each item:
```json
{
  "lostReportId": 45,
  "referenceCode": "LR-2026-000045",
  "categoryId": 1,
  "categoryName": "Electronics",
  "locationId": 3,
  "locationName": "Main Library",
  "title": "Black HP 65W Laptop Charger",
  "description": "Updated description with more details.",
  "dateLost": "2026-12-19",
  "photoUrl": "/uploads/lost-photos/a1b2c3.png",
  "status": "Open",
  "matchId": null,
  "matchedFoundItemId": null,
  "matchedFoundItemReferenceCode": null,
  "createdAt": "2026-12-22T10:15:00Z",
  "updatedAt": "2026-12-22T11:00:00Z"
}
```
* **Errors:** `400` invalid status filter · `401` unauthenticated.
* **Detail endpoint:** `GET /api/lost-reports/{id}` — same owner-only access and `LostReportDetailDto` payload; `403` if another user's report, `404` if not found. `matchId` / `matchedFoundItemId` / `matchedFoundItemReferenceCode` are populated once an officer confirms a match.

#### 1. Edit Lost Report
* **Method & Endpoint:** `PUT /api/lost-reports/{id}`
* **Access:** `Campus User` only — owner only
* **Request JSON:**
```json
{
  "title": "Black HP 65W Laptop Charger",
  "categoryId": 1,
  "locationId": 3,
  "dateLost": "2026-12-19",
  "description": "Updated description with more details."
}
```
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Lost report updated successfully.",
  "data": {
    "lostReportId": 45,
    "referenceCode": "LR-2026-000045",
    "categoryId": 1,
    "locationId": 3,
    "title": "Black HP 65W Laptop Charger",
    "description": "Updated description with more details.",
    "dateLost": "2026-12-19",
    "photoUrl": "/uploads/lost-photos/a1b2c3.png",
    "status": "Open",
    "createdAt": "2026-12-22T10:15:00Z",
    "updatedAt": "2026-12-22T11:00:00Z"
  },
  "errors": null
}
```
* **Validation & Errors:** `400` model validation for missing `dateLost` / zero `categoryId`/`locationId`, missing title/description, title > 100 chars, description > 1000 chars · `400` future `dateLost`, inactive category/location · `401` unauthenticated · `403` not report owner · `404` report/category/location not found · `409` `"Matched or resolved reports cannot be modified."` when the report is not Open

#### 1a. Replace or Remove Lost Report Photo
* `PUT /api/lost-reports/{id}/photo` — `Campus User` only, report owner only; report must be `Open`. Request is `multipart/form-data` with required `photo` (`image/jpeg` or `image/png`, maximum 2 MB); validates file signature and replaces any existing photo. Returns `200` with the updated report response and its new `photoUrl`.
* `DELETE /api/lost-reports/{id}/photo` — `Campus User` only, report owner only; report must be `Open`. Clears photo metadata and removes the managed upload file; returns `200` with updated report response and `photoUrl: null`.
* Both endpoints return `400` for invalid/oversized images, `401` unauthenticated, `403` for another user's report, `404` if missing, or `409` unless the report is `Open`.

#### 2. Cancel Lost Report
* **Method & Endpoint:** `PATCH /api/lost-reports/{id}/cancel`
* **Access:** `Campus User` only — owner only
* **Request Body:** *(none)*
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Lost report cancelled.",
  "data": {
    "lostReportId": 45,
    "status": "Cancelled",
    "updatedAt": "2026-12-22T11:00:00Z"
  }
}
```
* **Validation & Errors:** `401` unauthenticated · `403` not report owner · `404` report not found · `409` `"Matched or resolved reports cannot be modified."` when the report is not Open

---

### US-06: Search and Filter Items
* **Method & Endpoint:** `GET /api/found-items`
* **Access:** Authenticated (any role)
* **Query Parameters:** `keyword` (optional, max 100 chars, case-insensitive; matches title, `publicDescription`, reference code), `categoryId` (int, optional), `locationId` (int, optional), `fromDate` (`YYYY-MM-DD`, optional, inclusive), `toDate` (`YYYY-MM-DD`, optional, inclusive), `sort` (optional: `newest` default = DateFound desc, `oldest` = DateFound asc, `title` = title A–Z, `reference` = reference code A–Z), `page` (int, optional, default `1`, minimum `1`), `pageSize` (int, optional, default `12`, clamped to `1`–`100`)
* **Ordering:** Matches `sort`; ties are broken by `foundItemId`.
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Found items retrieved.",
  "data": {
    "items": [
      {
        "foundItemId": 18,
        "referenceCode": "FI-2026-000018",
        "title": "Black HP Laptop Charger",
        "categoryId": 1,
        "categoryName": "Electronics",
        "locationId": 3,
        "locationName": "Main Library",
        "publicDescription": "65W HP charger found near reading table 4.",
        "dateFound": "2026-12-20",
        "status": "Available",
        "createdAt": "2026-12-22T10:20:00Z"
      }
    ],
    "totalCount": 1,
    "page": 1,
    "pageSize": 12,
    "totalPages": 1
  }
}
```
* **Rules:** Only `Status = "Available"` items are returned. `privateDetails` is **excluded**.
* **Errors:** `400` `"Start date must be on or before end date."` when `fromDate > toDate` · `400` invalid `sort` value or keyword > 100 chars · `401` unauthenticated.

#### Found Item Detail
* **Method & Endpoint:** `GET /api/found-items/{id}`
* **Access:** Authenticated (any role)
* **Response (`200 OK`):** `data` is one `PublicFoundItemDto` (same fields as items above; never includes `privateDetails`).
* **Errors:** `401` · `404` item not found or not `Available` (use officer endpoints for non-`Available` items).

---

### Reference Data (Authenticated Read-Only)
Form options and search filters for Campus Users, Officers, and Administrators. Admin CRUD under `/api/admin/*` includes inactive rows; these endpoints return **active** options only.

| Method & Endpoint | Access | Response (`200 OK`) | Errors |
| :--- | :--- | :--- | :--- |
| `GET /api/reference/categories` | Any authenticated role | `data`: array of `{ "categoryId": 1, "name": "Electronics" }` sorted by name | `401` |
| `GET /api/reference/locations` | Any authenticated role | `data`: array of `{ "locationId": 3, "name": "Main Library" }` sorted by name | `401` |

---

### US-07: Verify Found Item
#### 1. Get Pending Verification Queue
* **Method & Endpoint:** `GET /api/officer/found-items/pending`
* **Access:** `Lost & Found Officer`
* **Response (`200 OK`):** `data` is an array of `Pending Verification` items ordered oldest first, each with: `foundItemId`, `referenceCode`, `title`, `categoryId`, `categoryName`, `locationId`, `locationName`, `publicDescription`, `privateDetails`, `dateFound`, `status`, `foundByUserId`, `foundByName`, `createdAt`. (`privateDetails` is officer-only and never returned to campus users.)
* **Errors:** `401` unauthenticated · `403` not an officer.

#### 2. Verify & Publish Found Item
* **Method & Endpoint:** `PATCH /api/officer/found-items/{id}/verify`
* **Access:** `Lost & Found Officer`
* **Request JSON:** `{ "storageBinCode": "BIN-A3" }` (required, max 40 characters)
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Found item verified and published.",
  "data": {
    "foundItemId": 18,
    "status": "Available",
    "storageBinCode": "BIN-A3",
    "checkedByUserId": 2,
    "checkedAt": "2026-12-22T12:00:00Z"
  }
}
```
* **Errors:** `400` `"Storage location code is required."` or > 40 chars · `401` · `403` · `404` item not found · `409` item is not `Pending Verification`.

#### 3. Officer Found Item Inventory / Detail
* **List:** `GET /api/officer/found-items?status=&keyword=&page=1&pageSize=12` — `Lost & Found Officer`.
  * Optional `status` exact filter (`Pending Verification`, `Available`, `Claimed`, `Returned`, `Rejected`), optional `keyword` (title/public description/reference code), pagination (default pageSize 12, max 100).
  * **Response (`200 OK`):** `PagedResult<OfficerFoundItemDto>` with `items`, `totalCount`, `page`, `pageSize`, `totalPages`.
  * Each item: `foundItemId`, `referenceCode`, `title`, `categoryId`, `categoryName`, `locationId`, `locationName`, `publicDescription`, `privateDetails`, `dateFound`, `status`, `storageBinCode`, `rejectionNote`, `foundByUserId`, `foundByName`, `checkedByUserId`, `checkedByName`, `checkedAt`, `createdAt`, `matchId`, `matchedLostReportId`, `matchedLostReportReferenceCode`, `claimCount`, `approvedClaimId`, `handoverId`.
  * **Errors:** `400` invalid status filter · `401` · `403`.
* **Detail:** `GET /api/officer/found-items/{id}` — `Lost & Found Officer`; returns one `OfficerFoundItemDto` (includes `privateDetails`); `404` if not found.

#### 4. Reject Found Item
* **Method & Endpoint:** `PATCH /api/officer/found-items/{id}/reject`
* **Access:** `Lost & Found Officer`
* **Request JSON:** `{ "rejectionNote": "Duplicate submission." }` (required, max 500 characters)
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Found item rejected.",
  "data": {
    "foundItemId": 18,
    "status": "Rejected",
    "rejectionNote": "Duplicate submission.",
    "checkedByUserId": 2,
    "checkedAt": "2026-12-22T12:05:00Z"
  }
}
```
* **Errors:** `400` `"Rejection note is required."` or > 500 chars · `401` · `403` · `404` item not found · `409` item is not `Pending Verification`.

---

### US-08: Match Lost and Found Items
#### 1. Get Suggested Matches
* **Method & Endpoint:** `GET /api/officer/found-items/{id}/suggested-matches`
* **Access:** `Lost & Found Officer`
* **Response (`200 OK`):** Ranked list of unmatched `Open` lost reports in the same category, each with: `lostReportId`, `referenceCode`, `title`, `description`, `categoryId`, `categoryName`, `locationId`, `locationName`, `dateLost`, `status`, `categoryMatches` (always `true`), `locationMatches`, `dateDifferenceDays`, and `matchScore` = `50` (same category) + `30` (same location) + `max(0, 20 - days apart)`. Sorted by `matchScore` desc, then smallest `dateDifferenceDays`.
* **Errors:** `401` · `403` · `404` found item not found · `409` `"Suggested matches are only available for an unmatched Available found item."` (item is not `Available` or already matched).

#### 2. Confirm Match
* **Method & Endpoint:** `POST /api/officer/matches`
* **Access:** `Lost & Found Officer`
* **Request JSON:** `{ "lostReportId": 45, "foundItemId": 18 }`
* **Response (`201 Created`):**
```json
{
  "success": true,
  "message": "Match confirmed successfully.",
  "data": {
    "matchId": 7,
    "lostReportId": 45,
    "foundItemId": 18,
    "lostReportStatus": "Matched",
    "matchedAt": "2026-12-22T13:00:00Z"
  }
}
```
* **Errors:** `400` non-positive ids · `401` · `403` · `404` lost report or found item not found · `409` `"Resolved or cancelled lost reports cannot be matched."` · `409` `"Lost report is already matched."` · `409` `"Only available found items can be matched."` · `409` `"Found item is already matched."`

#### 3. List / View Matches
* **List:** `GET /api/officer/matches?page=1&pageSize=12` — `Lost & Found Officer`.
  * **Response (`200 OK`):** `PagedResult<MatchDetailDto>` newest match first. Each row: `matchId`, `lostReportId`, `lostReportReferenceCode`, `lostReportTitle`, `lostReportStatus`, `foundItemId`, `foundItemReferenceCode`, `foundItemTitle`, `foundItemStatus`, `categoryName`, `locationName`, `matchedByUserId`, `matchedByName`, `matchedAt`.
  * **Errors:** `401` · `403`.
* **Detail:** `GET /api/officer/matches/{id}` — same DTO for one match; `404` if not found.

> **Reservation rule:** A matched `Available` found item stays visible in public search, but `POST /api/claims` and officer approval only allow a claim by the reporter of the matched lost report. Any other claimant receives `409` `"This found item is reserved for the reporter of its matched lost report."` Handover of that matched item resolves the linked lost report.

---

### US-09: Submit Ownership Claim
* **Method & Endpoint:** `POST /api/claims`
* **Access:** `Campus User` only (`403` for other roles)
* **Request JSON:**
```json
{
  "foundItemId": 18,
  "proofDescription": "It has a small white tape with my initials AK near the plug.",
  "contactPhone": "+251911223344"
}
```
* **Response (`201 Created`):**
```json
{
  "success": true,
  "message": "Claim submitted successfully.",
  "data": {
    "claimId": 31,
    "foundItemId": 18,
    "status": "Pending",
    "submittedAt": "2026-12-22T13:30:00Z"
  }
}
```
* **Errors:** `400` non-positive `foundItemId`, `proofDescription` `< 15` or `> 1000` characters, missing phone, phone `> 25` chars, or invalid phone format (`"Contact phone must be 7 to 25 valid characters."`) · `401` · `403` not a Campus User · `404` found item not found · `409` `"Claims can only be submitted for available items."` · `409` `"You cannot claim a found item that you reported."` · `409` `"This found item is reserved for the reporter of its matched lost report."` · `409` `"You already have an active claim for this item."`

#### Withdraw Pending Claim
* **Method & Endpoint:** `DELETE /api/claims/{id}`
* **Access:** `Campus User` only (owner of the claim)
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Claim withdrawn successfully.",
  "data": { "claimId": 31, "foundItemId": 18 },
  "errors": null
}
```
* **Rules:** Deletes the caller's own `Pending` claim so the item becomes available to claim again. `Approved`/`Rejected` claims cannot be withdrawn and remain in history.
* **Errors:** `401` · `403` not a Campus User or not the claim owner (`"You can only withdraw your own claims."`) · `404` claim not found · `409` `"Only pending claims can be withdrawn."`

---

### US-10: Review Claims
#### 1. Get Pending Claims (Side-by-Side)
* **Method & Endpoint:** `GET /api/officer/claims/pending`
* **Access:** `Lost & Found Officer`
* **Response (`200 OK`):** `data` is an array of `Pending` claims ordered oldest first, each with: `claimId`, `foundItemId`, `foundItemReferenceCode`, `foundItemTitle`, `publicDescription`, `privateDetails`, `storageBinCode`, `claimantUserId`, `claimantName`, `claimantEmail`, `contactPhone`, `proofDescription`, `status`, `submittedAt`.
* **Errors:** `401` · `403` not an officer.

#### 1b. Get Approved Claims (Ready-for-Handover Queue / History)
* **Method & Endpoint:** `GET /api/officer/claims/approved?readyOnly=false`
* **Access:** `Lost & Found Officer`
* **Query Parameters:** `readyOnly` (bool, optional, default `false`). `true` returns only approved claims with no handover recorded yet; `false` returns all approved claims including those already handed over.
* **Response (`200 OK`):** `data` is an array of `ApprovedClaimDto` ordered oldest reviewed first (`reviewedAt ?? submittedAt` ascending, tie-broken by `claimId`), each with: `claimId`, `foundItemId`, `foundItemReferenceCode`, `foundItemTitle`, `categoryName`, `locationName`, `storageBinCode`, `claimantUserId`, `claimantName`, `claimantEmail`, `contactPhone`, `proofDescription`, `status` (`"Approved"`), `reviewedByUserId`, `reviewedAt`, `isHandedOver`, `handoverId`, `handedOverAt`.
* **Rules:** After handover, `status` remains `"Approved"` (no status migration), but `isHandedOver = true`, `handoverId`/`handedOverAt` are populated, and the claim is excluded when `readyOnly=true`.
* **Errors:** `401` · `403` not an officer.

#### 2. Approve Claim (Transactional)
* **Method & Endpoint:** `PATCH /api/officer/claims/{id}/approve`
* **Access:** `Lost & Found Officer`
* **Request Body:** *(none)*
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Claim approved and other pending claims rejected.",
  "data": {
    "claimId": 31,
    "status": "Approved",
    "itemStatus": "Claimed",
    "autoRejectedCount": 2,
    "reviewedAt": "2026-12-22T14:00:00Z"
  }
}
```
* **Note:** Other `Pending` claims on the same item are automatically set to `Rejected` with reason `"Approved for another verified claimant."` If the item is matched to a lost report, only a claim by that lost report's reporter can be approved; other claimants are already blocked at submission with `409`.
* **Errors:** `401` · `403` · `404` claim not found · `409` claim is not `Pending` or the found item is no longer `Available`.

#### 3. Reject Claim
* **Method & Endpoint:** `PATCH /api/officer/claims/{id}/reject`
* **Access:** `Lost & Found Officer`
* **Request JSON:** `{ "rejectionReason": "Proof details do not match item description." }` (required, max 500 characters)
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Claim rejected.",
  "data": {
    "claimId": 32,
    "status": "Rejected",
    "rejectionReason": "Proof details do not match item description.",
    "reviewedAt": "2026-12-22T14:02:00Z"
  }
}
```
* **Errors:** `400` `"Rejection reason is required."` or > 500 chars · `401` · `403` · `404` claim not found · `409` claim is not `Pending`.

---

### US-11: Record Item Handover
* **Method & Endpoint:** `POST /api/officer/handovers`
* **Access:** `Lost & Found Officer`
* **Request JSON:**
```json
{
  "claimId": 31,
  "idDocumentType": "Campus ID",
  "idDocumentNumber": "HU/1063/15",
  "notes": "Collected in person with valid ID."
}
```
* **Response (`201 Created`):** `HandoverResponseDto` (full printable receipt; ID document number is always masked):
```json
{
  "success": true,
  "message": "Item handover recorded successfully.",
  "data": {
    "handoverId": 14,
    "claimId": 31,
    "claimStatus": "Approved",
    "foundItemId": 18,
    "foundItemReferenceCode": "FI-2026-000018",
    "foundItemTitle": "Black HP Laptop Charger",
    "itemStatus": "Returned",
    "claimantUserId": 7,
    "claimantName": "Abebe Kebede",
    "claimantEmail": "abebe.demo@haramaya.edu.et",
    "idDocumentType": "Campus ID",
    "idDocumentNumberMasked": "****3/15",
    "notes": "Collected in person with valid ID.",
    "handedByUserId": 2,
    "handedByName": "Lost & Found Officer",
    "lostReportId": 45,
    "lostReportReferenceCode": "LR-2026-000045",
    "lostReportStatus": "Resolved",
    "handedOverAt": "2026-12-22T15:00:00Z"
  }
}
```
* **Notes:** Response `lostReportStatus` is `"Resolved"` only when the returned item was matched to a lost report (and that report was not `Cancelled`); otherwise `null`. Handover marks the found item `Returned` and resolves the linked lost report in one transaction. `idDocumentNumber` is accepted on input but **never returned raw**; only `idDocumentNumberMasked` (`"****"` + last 4 characters) is exposed.
* **Errors:** `400` non-positive `claimId`, missing/invalid `idDocumentType` (> 50 chars), `idDocumentNumber` (> 60 chars), or `notes` (> 500 chars) · `401` · `403` · `404` claim not found · `409` `"An approved claim is required before handover."` · `409` `"Handover has already been recorded for this item."`

#### Handover History & Receipt Detail
* `GET /api/officer/handovers?page=1&pageSize=12` — `Lost & Found Officer`.
  * **Response (`200 OK`):** `data` is `PagedResult<HandoverResponseDto>` ordered newest `handedOverAt` first, with `items`, `totalCount`, `page`, `pageSize`, `totalPages`.
  * **Errors:** `401` · `403`.
* `GET /api/officer/handovers/{id}` — `Lost & Found Officer`; returns one `HandoverResponseDto` for printing/verifying a receipt.
  * **Errors:** `401` · `403` · `404` handover not found.

---

### US-12: View Personal Dashboard
* **Method & Endpoint:** `GET /api/my-activity`
* **Access:** Authenticated (returns only the logged-in user's records)
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Personal activity loaded successfully.",
  "data": {
    "lostReports": [
      {
        "lostReportId": 45,
        "referenceCode": "LR-2026-000045",
        "title": "Black HP Laptop Charger",
        "description": "Updated description with more details.",
        "categoryName": "Electronics",
        "locationName": "Main Library",
        "dateLost": "2026-12-20",
        "photoUrl": "/uploads/lost-photos/a1b2c3.png",
        "status": "Matched",
        "isMatched": true,
        "matchNotice": "A potential match has been recorded by the Lost & Found Office. Please wait for officer verification or contact the office.",
        "matchId": 12,
        "matchedFoundItemId": 18,
        "matchedFoundItemReferenceCode": "FI-2026-000018",
        "createdAt": "2026-12-22T10:15:00Z",
        "updatedAt": "2026-12-22T11:00:00Z"
      }
    ],
    "foundReports": [
      {
        "foundItemId": 18,
        "referenceCode": "FI-2026-000018",
        "title": "Black HP Laptop Charger",
        "publicDescription": "65W HP charger found near reading table 4.",
        "categoryName": "Electronics",
        "locationName": "Main Library",
        "dateFound": "2026-12-20",
        "status": "Pending Verification",
        "rejectionNote": null,
        "createdAt": "2026-12-22T10:20:00Z"
      }
    ],
    "claims": [
      {
        "claimId": 31,
        "foundItemId": 18,
        "foundItemReferenceCode": "FI-2026-000018",
        "foundItemTitle": "Black HP Laptop Charger",
        "foundItemCategoryName": "Electronics",
        "foundItemLocationName": "Main Library",
        "foundItemDateFound": "2026-12-20",
        "status": "Approved",
        "submittedAt": "2026-12-22T13:30:00Z",
        "storageBinCode": "BIN-A3",
        "pickupInstructions": "Visit the Haramaya University Lost & Found Office with your Campus ID to collect this item.",
        "rejectionReason": null,
        "isHandedOver": false,
        "handoverId": null,
        "handedOverAt": null
      }
    ]
  },
  "errors": null
}
```
* **Rules:** Only the authenticated caller's records are returned. `storageBinCode` and `pickupInstructions` are populated only for `Approved` claims **that have not yet been handed over**; once a handover exists, both become `null`, `isHandedOver` is `true`, and `handoverId`/`handedOverAt` are populated (the claim `status` remains `"Approved"`). `rejectionReason` is populated only for `Rejected` claims. `rejectionNote` is populated only for `Rejected` found reports. `matchNotice` varies by lost-report status: `"A potential match has been recorded by the Lost & Found Office. Please wait for officer verification or contact the office."` when `Matched`, `"This item has been returned. Your lost report is resolved."` when `Resolved`, and `null` when unmatched or `Cancelled`; `privateDetails` is never returned.

#### Notifications
All routes require authentication and operate only on the caller's notifications.

| Method & Endpoint | Request | Success & Errors |
| :--- | :--- | :--- |
| `GET /api/notifications?isRead=&page=1&pageSize=12` | Optional `isRead` boolean; pagination defaults shown | `200` `PagedResult<NotificationDto>`; `401` unauthenticated |
| `GET /api/notifications/unread-count` | None | `200` integer count in `data`; `401` unauthenticated |
| `PATCH /api/notifications/{notificationId}/read` | None | `200` with `data: null`; `401` unauthenticated; `404` notification not found for caller |
| `PATCH /api/notifications/read-all` | None | `200` with `data: null`; `401` unauthenticated |

Notifications are in-app only; email/SMS delivery is not implemented.

---

### US-13: Manage Users and Reference Data
* **Access:** `System Administrator` only

| Method & Endpoint | Request Body | Success & Key Errors |
| :--- | :--- | :--- |
| `GET /api/admin/users` | Query: `search?`, `roleId?`, `isActive?` | `200` List of users with `userId`, `fullName`, `email`, `phoneNumber`, `roleId`, `roleName`, `isActive`, `createdAt` (never `passwordHash`); sorted newest first; filters are optional and case-insensitive for `search` |
| `GET /api/admin/roles` | *(none)* | `200` List of `{ roleId, roleName }` (use these ids for create/filter instead of hardcoding) |
| `POST /api/admin/users` | `{ "fullName", "email", "phoneNumber", "password", "roleId" }` (password 8–72, phone 7–25 valid chars) | `201` Created user (`AdminUserDto`) · `400` validation · `409` `"Email is already registered."` |
| `PATCH /api/admin/users/{id}` | `{ "roleId": 2, "isActive": true }` (at least one optional field required) | `200` Updated user with the same fields as `GET` · `400` empty body or invalid `roleId` · `404` user not found · `409` `"At least one active System Administrator account must remain."` (deactivating/demoting the last active admin). Existing user tokens immediately reflect the new role/active state. |
| `POST /api/admin/users/{id}/reset-password` | `{ "newPassword": "TempPass@123" }` (8–72 chars) | `200` `{ success: true, message: "Password reset successfully.", data: null }` · `400` invalid password · `404` user not found |
| `GET /api/admin/categories` | *(none)* | `200` All categories (active & inactive); rows have `categoryId`, `name`, `isActive`, `createdAt` |
| `POST /api/admin/categories` | `{ "name": "Electronics" }` (`name` required, max 100) | `201` Created category · `400` invalid name · `409` `"Name already exists."` |
| `PUT /api/admin/categories/{id}` | `{ "name": "Electronics", "isActive": false }` (both optional, at least one required) | `200` Updated category · `400` empty update or invalid name · `404` not found · `409` `"Name already exists."` |
| `DELETE /api/admin/categories/{id}` | *(none)* | `200` Deleted (if unused) · `404` not found · `409` `"Category is in use and cannot be deleted. Deactivate it instead."` |
| `GET /api/admin/locations` | *(none)* | `200` All campus locations (active & inactive); rows have `locationId`, `name`, `isActive`, `createdAt` |
| `POST /api/admin/locations` | `{ "name": "Main Library" }` (`name` required, max 120) | `201` Created location · `400` invalid name · `409` `"Name already exists."` |
| `PUT /api/admin/locations/{id}` | `{ "name": "Main Library", "isActive": false }` (both optional, at least one required) | `200` Updated location · `400` empty update or invalid name · `404` not found · `409` `"Name already exists."` |
| `DELETE /api/admin/locations/{id}` | *(none)* | `200` Deleted (if unused) · `404` not found · `409` `"Location is in use and cannot be deleted. Deactivate it instead."` |

* **Common errors:** `401` unauthenticated · `403` not a System Administrator on every route above.

#### Audit events
* **Method & Endpoint:** `GET /api/audit?action=&entityType=&userId=&from=&to=&page=1&pageSize=20`
* **Access:** `System Administrator` only
* **Response (`200 OK`):** paginated `AuditEventDto` rows with `auditEventId`, `userId`, `userEmail`, `action`, `entityType`, `entityId`, `oldValues`, `newValues`, `ipAddress`, and `createdAt`.
* **Filters:** `action` matches a substring; `entityType` matches exactly; `userId` matches the actor; `from` and `to` are inclusive ISO 8601 timestamps. `page` defaults to `1`; `pageSize` defaults to `20`.
* **Errors:** `401` unauthenticated · `403` not a System Administrator. Old/new value snapshots are not currently captured and may be null.

---

### US-14: Generate Reports
* **Method & Endpoint:** `GET /api/reports/summary?startDate=2026-11-01&endDate=2026-12-22`
* **Access:** `Lost & Found Officer` or `System Administrator`
* **Response (`200 OK`):**
```json
{
  "success": true,
  "message": "Summary report generated.",
  "data": {
    "totalLostReports": 40,
    "totalVerifiedFoundItems": 30,
    "totalReturnedItems": 18,
    "totalPendingItems": 4,
    "recoveryRatePercent": 60.0,
    "byCategory": [
      { "categoryName": "Electronics", "lostCount": 15, "foundCount": 12, "returnedCount": 8 }
    ],
    "byLocation": [
      { "locationName": "Main Library", "lostCount": 10, "foundCount": 9, "returnedCount": 5 }
    ],
    "agingUnclaimedItems": [
      {
        "foundItemId": 4,
        "referenceCode": "FI-2026-000004",
        "title": "Blue Water Bottle",
        "storageBinCode": "BIN-B2",
        "dateFound": "2026-11-10",
        "daysSinceFound": 42
      }
    ]
  }
}
```
* **Field definitions:**
  * `totalLostReports` — lost reports with `dateLost` inside the optional range.
  * `totalVerifiedFoundItems` — found items with status `Available`, `Claimed`, or `Returned` and `dateFound` inside the range (excludes `Pending Verification` and `Rejected`).
  * `totalReturnedItems` — found items with status `Returned` inside the range.
  * `totalPendingItems` — found items still `Pending Verification` inside the range.
  * `recoveryRatePercent` — `totalReturnedItems / totalVerifiedFoundItems * 100`, rounded to 2 decimals (`0` when no verified items).
  * `byCategory` / `byLocation` — grouped counts over the filtered lost reports and verified found items.
  * `agingUnclaimedItems` — all found items currently `Available` with `dateFound` older than 30 days (this list is **not** affected by `startDate`/`endDate`).
* **Errors:** `400` `"Start date must be on or before end date."` · `401` unauthenticated · `403` not an officer or administrator.

---

## 5. Parallel Mock-to-Live Workflow
1. **Frontend** sets `VITE_USE_MOCK_API=true` in `.env.development` and returns matching JSON from `frontend/src/api/mocks/`.
2. **Backend** implements the endpoint, verifies it in `/swagger`, and merges the PR into `backend`.
3. **Integration:** Frontend switches that module to the live ASP.NET Core API and both teams verify all 3 Mini-SRS acceptance criteria together.

### Swagger Quick Check (Backend + Frontend)
1. Run the API in Development: `ASPNETCORE_ENVIRONMENT=Development dotnet run` from `backend/src/LostAndFound.Api/` (make sure `Jwt:Key` is set in user-secrets).
2. Open `/swagger` — generated `/api` operations show summaries, request schemas, access notes, and controller-declared response codes. Health routes are documented above but do not currently appear in generated OpenAPI; framework-wide status responses are documented separately in this contract.
3. Call `POST /api/auth/login` with a demo account from [`docs/demo-data.md`](./demo-data.md), copy `data.token`, click **Authorize**, paste the token, then call protected endpoints.

---

## 6. Frontend Integration Notes (What Changed / How to Wire Live API)

> Current integration contract: response fields were generally extended, and report write access is now limited to the `Campus User` role. Follow the role notes below and in the current [backend integration update](./backend-update-2026-12-30.md) when wiring routes.

### New / Extended Endpoints to Wire
| Frontend need | Live endpoint | Notes |
| :--- | :--- | :--- |
| Report form + search filter dropdowns | `GET /api/reference/categories`, `GET /api/reference/locations` | Any authenticated role; active options only, `{ categoryId/locationId, name }`. Replaces hardcoded `CATEGORIES`/`LOCATIONS`. |
| Admin audit screen | `GET /api/audit?action=&entityType=&userId=&from=&to=&page=&pageSize=` | Administrator only; paginated audit events. Old/new value snapshots may be null. |
| Notification inbox / bell | `GET /api/notifications?isRead=&page=&pageSize=`, `GET /api/notifications/unread-count`, `PATCH /api/notifications/{notificationId}/read`, `PATCH /api/notifications/read-all` | Authenticated; returns and updates only the caller's in-app notifications. |
| Own profile / account screen | `GET /api/auth/me`, `PATCH /api/auth/me`, `POST /api/auth/change-password` | `PATCH` sends only fields being changed. |
| My Reports lists + detail/edit screen | `GET /api/lost-reports?status=&page=&pageSize=`, `GET /api/lost-reports/{id}`, `GET /api/found-items/{id}` | Lost list/detail are owner-only and include `categoryName`, `locationName`, `photoUrl`, `matchId`, matched found item info. Public found detail returns `Available` items only, never `privateDetails`. |
| Pending found report correction | `PUT /api/found-items/{id}`, `DELETE /api/found-items/{id}` | Reporter-only while status is `Pending Verification`. |
| Officer inventory by status | `GET /api/officer/found-items?status=&keyword=&page=&pageSize=`, `GET /api/officer/found-items/{id}` | Full officer view including `privateDetails`, storage bin, rejection note, match/claim/handover linkage. |
| Match Records screen | `GET /api/officer/matches`, `GET /api/officer/matches/{id}` | Paginated match rows with both reference codes, titles, statuses, category/location, officer name/time. Suggested matches now require an unmatched `Available` item (`409` otherwise). |
| Ready-for-pickup / Claims review | `GET /api/officer/claims/approved?readyOnly=true` | Use `readyOnly=true` for the handover queue; `false` for approved-claim history. Check `isHandedOver` instead of expecting a new status value. |
| Handover receipt / history | `POST /api/officer/handovers`, `GET /api/officer/handovers?page=&pageSize=`, `GET /api/officer/handovers/{id}` | Full `HandoverResponseDto` receipt; raw ID number never returned, only `idDocumentNumberMasked`. |
| Claimant dashboard after pickup | `GET /api/my-activity` | For handed-over claims `storageBinCode`/`pickupInstructions` become `null`, `isHandedOver=true`, and `handoverId`/`handedOverAt` are populated. Found rows include `rejectionNote`; lost rows include description/photo/match fields. |
| Claim withdrawal | `DELETE /api/claims/{id}` | Pending own claim only; removes it from history. |
| Admin Users screen | `GET /api/admin/users?search=&roleId=&isActive=`, `GET /api/admin/roles`, `POST /api/admin/users`, `POST /api/admin/users/{id}/reset-password`, `PATCH /api/admin/users/{id}` | Role ids come from `/api/admin/roles` (do not hardcode). Empty `PATCH` body returns `400`. |

### Status / UI Mapping Decisions
* **No new DB statuses were added.** `Claim.status` remains `Pending | Approved | Rejected`. A handed-over claim is still `"Approved"` with `isHandedOver=true` / `handoverId` / `handedOverAt`; render it as "Completed / Collected" in the UI rather than expecting a `Completed` status. `MyActivity` hides pickup instructions after handover.
* **Found item status** strings remain `"Pending Verification"`, `"Available"`, `"Claimed"`, `"Returned"`, `"Rejected"`. Pending found reports can now be edited/withdrawn by the reporter (delete = withdraw).
* **Matched item reservation:** a matched `Available` item still appears in public search, but claims are restricted to the reporter of the matched lost report; other claimants get `409` with `"This found item is reserved for the reporter of its matched lost report."`. A user cannot claim a found item they reported (`409`).
* **Auth behavior:** after an admin deactivates a user or changes a role, the user's existing token immediately returns `401` (deactivated) or sees the new role's permissions (`403` where no longer allowed). Frontend should handle these by clearing the stored token and redirecting to login (on `401`) or refreshing the profile (`GET /api/auth/me`).
* **Validation:** dates/ids must be sent explicitly on create/update (`dateLost`, `dateFound`, `categoryId`, `locationId`, etc.); password max 72 chars; phone format is validated; photo upload bytes must be real JPEG/PNG.

### Additional Implemented and Deferred Features
* **Audit log** is available at administrator-only `GET /api/audit`; successful write actions on admin users/reference data, reports, claims, officer verification/matching/handover are recorded. The current audit rows record action, entity type/id when available, user, IP, and time; old/new value snapshots are not captured.
* **Notifications** are available at authenticated `GET /api/notifications`, `GET /api/notifications/unread-count`, and `PATCH /api/notifications/{notificationId}/read` and `PATCH /api/notifications/read-all`. Notifications are created for claimant submit/approve/reject and handover events (note: the handover notification currently uses type `"HandoverReady"` with title `"Item ready for collection"` even though it fires after handover is recorded); there is no officer inbox notification or email/SMS delivery.
* **Unmatch/revert**, **found-item photos**, **officer editing private details/received metadata**, **pending-claim edit (withdraw is implemented)**, **CSV/PDF report export**, **monthly trend/report breakdowns**, and **claim/handover admin exports** remain open (see [`gap-analysis.md`](./gap-analysis.md)).
* **Upload privacy:** `/uploads/*` is still served as public static files (frontend URLs work unchanged), but it is not authenticated. Treat upload URLs as capability URLs; authenticated download or expiry is a future hardening item.
* Production rate limits apply to authentication (30/min), report/claim submissions (10/min), and admin writes (20/min) per client IP; account lockout, refresh-token rotation, and CI remain deferred. Configure `Cors:AllowedOrigins` and `Https:Enabled` for deployment. Responses include `X-Correlation-Id` and security headers. Health endpoints are `GET /health`, `/health/live`, and `/health/ready`; they return the standard `ApiResponse` envelope with an HTTP 503 when a selected check is unhealthy.

### Operations and platform endpoints

| Endpoint | Access | Response |
| --- | --- | --- |
| `GET /health` | Public | Aggregate health-check results in `ApiResponse<HealthCheckResponseDto>`; 200 when healthy, 503 otherwise. |
| `GET /health/live` | Public | Liveness checks (JWT configuration by default). |
| `GET /health/ready` | Public | Readiness checks (database connectivity by default). |

The API accepts `X-Correlation-Id` values containing up to 128 letters, digits, dots, underscores, or hyphens; invalid or absent values are replaced with a generated ID. The response always echoes the effective ID. In production, authentication endpoints are limited to 30 requests per minute per client IP, report and claim submissions to 10 per minute, and admin writes to 20 per minute. Rejected requests return HTTP 429 using the standard response envelope. Limits are permissive in Development. Behind a reverse proxy, configure trusted forwarded headers at deployment so the limiter receives the caller's IP rather than the proxy address.
* **Database baseline:** the supplied logical schema matches the original nine EF relations and 16 foreign keys. SQLite runtime adds `AuditEvents` and `Notifications` (11 tables, 18 foreign keys) plus workflow/check constraints and filtered unique claim indexes. SQL Server deployment remains unfinished; see the [database comparison](./backend-update-2026-12-30.md#comparison-with-the-supplied-relational-schema).

### Suggested Frontend Mock-to-Live Checklist
1. Replace hardcoded reference data with `/api/reference/*`.
2. Read `PagedResult.items` and `totalPages` (not a bare array) on paginated endpoints.
3. Render handed-over claims from `isHandedOver` (and hide pickup fields) rather than adding a new claim status.
4. Update Show/Receipt screens to use `idDocumentNumberMasked` and `HandoverResponseDto` fields.
5. Test admin deactivation/demotion flow: old token should be dropped on `401` and re-fetch `/api/auth/me` after a `403`.
6. Use `GET /api/audit` for the admin audit screen and `/api/notifications*` for in-app notifications. Keep mocks only for unimplemented features such as email/SMS, exports, unmatch, and found-item photos.
