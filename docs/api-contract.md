# Backend–Frontend API Contract Agreement

**Project:** Haramaya University — Lost and Found Item Management System (Group 20)  
**Contract Owners:** Yihune Belay (Backend Core) & Nedhi Jemal (Frontend Core)  
**Implementers:** Burka Mahammed (Backend Developer) & Nejash Anwar (Frontend Developer)  
**Baseline Documents:** `miniSRS_group20.pdf` (14 User Stories) · `Group20_Deliverable2.pdf` (Microsoft SQL Server, 9 Tables, 3NF)  
**Live Docs:** `/swagger` (enabled in Development once `backend/` is running; mirrors this contract)  
**Module Guide:** [`backend-modules.md`](./backend-modules.md) (how each backend module/feature works)

> **Rule:** Neither team silently changes an agreed endpoint, field name, status string, or error format. Any change requires approval from both Yihune and Nedhi and an update to this file first.

---

## 1. Base URL, Route Prefixes & Shared Conventions

* **Base URL:** `/api`
* **Auth Header (protected routes):** `Authorization: Bearer <jwt_token>`
* **Content Type:** `application/json` *(exception: `POST /api/lost-reports` uses `multipart/form-data` for optional photo upload)*
* **JSON Casing:** `camelCase` for all request and response keys
* **Date-Only Fields:** `"YYYY-MM-DD"` (e.g., `dateLost`, `dateFound`, `startDate`, `endDate`)
* **Timestamp Fields:** ISO 8601 UTC string (e.g., `"2026-12-22T14:30:00Z"`)
* **Exact Role Strings:** `"Campus User"` · `"Lost & Found Officer"` · `"System Administrator"`
* **Exact Status Values:**
  * `LostReports.status`: `"Open"` | `"Matched"` | `"Resolved"` | `"Cancelled"`
  * `FoundItems.status`: `"Pending Verification"` | `"Available"` | `"Claimed"` | `"Returned"` | `"Rejected"`
  * `Claims.status`: `"Pending"` | `"Approved"` | `"Rejected"`
* **Privacy Rule (`NFR-03`):** `privateDetails` is never returned in any endpoint accessible to `Campus User`.

> **Implementation note:** Local development runs on **SQLite** (`haramaya_lost_found.db`); the SQL Server schema from Deliverable 2 is the conceptual baseline. The live **Swagger UI** at `/swagger` mirrors this contract for every endpoint, including request bodies, roles, and all success/error status codes.

### Route Prefixes by Access Level
* `/api/auth/*` — Public registration & login
* `/api/lost-reports/*` — Authenticated (any role); edit/cancel is owner-only
* `/api/found-items/*` — Authenticated (any role): `POST` submits a found item report, `GET` searches `Available` items
* `/api/claims/*` — `Campus User` only (submit ownership claim)
* `/api/my-activity` — Authenticated (any role; returns only the caller's records)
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
| **`201 Created`** | Resource created | Registration, lost/found report creation, match creation, claim submission, handover recording, new category/location |
| **`400 Bad Request`** | Validation or input rule error | Missing required fields, invalid email, password < 8 chars, future date, invalid photo (> 2 MB or not JPG/PNG), proof < 15 chars, missing bin code/rejection note/reason, `startDate > endDate` |
| **`401 Unauthorized`** | Not authenticated | Missing/expired/invalid JWT, wrong email/password, or deactivated account login |
| **`403 Forbidden`** | Authenticated but not allowed | Wrong role (e.g., Campus User calling `/api/officer/*` or `/api/admin/*`) or trying to edit/cancel another user's lost report |
| **`404 Not Found`** | Resource not found | Invalid `lostReportId`, `foundItemId`, `claimId`, `userId`, `categoryId`, or `locationId` |
| **`409 Conflict`** | Business rule / duplicate conflict | Duplicate email, duplicate active claim on same item, claiming non-`Available` item, editing `Matched`/`Resolved` report, matching `Resolved`/`Cancelled` report, duplicate handover, duplicate category/location name, deleting in-use category/location |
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
* **Validation & Errors:** `400` missing/invalid email or password `< 8` chars · `409` `"Email is already registered."`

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

---

### US-03: Report Lost Item
* **Method & Endpoint:** `POST /api/lost-reports`
* **Access:** Authenticated (`Campus User`, `Lost & Found Officer`, `System Administrator`)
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
* **Validation & Errors:** `400` `"Date lost cannot be in the future."` · `400` invalid file format or size > 2 MB · `400` inactive category/location · `404` nonexistent `categoryId` or `locationId` · `400` model-validation errors use the standard `ApiResponse` error envelope.

---

### US-04: Report Found Item
* **Method & Endpoint:** `POST /api/found-items`
* **Access:** Authenticated (any role)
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
    "locationId": 3,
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
* **Validation & Errors:** `400` `"Date found cannot be in the future."` · `400` inactive category/location · `404` nonexistent `categoryId` or `locationId` · Item stays hidden from `US-06` public search until verified.

---

### US-05: Edit or Cancel Report
#### 1. Edit Lost Report
* **Method & Endpoint:** `PUT /api/lost-reports/{id}`
* **Access:** Authenticated — owner only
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
* **Validation & Errors:** `400` missing title/description, title > 100 chars, description > 1000 chars, future `dateLost`, inactive category/location · `401` unauthenticated · `403` not report owner · `404` report/category/location not found · `409` status is not `Open`.

#### 2. Cancel Lost Report
* **Method & Endpoint:** `PATCH /api/lost-reports/{id}/cancel`
* **Access:** Authenticated — owner only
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
* **Validation & Errors:** `401` unauthenticated · `403` not report owner · `404` report not found · `409` `"Matched or resolved reports cannot be modified."`

---

### US-06: Search and Filter Items
* **Method & Endpoint:** `GET /api/found-items`
* **Access:** Authenticated (any role)
* **Query Parameters:** `keyword` (optional, case-insensitive; matches title, `publicDescription`, reference code), `categoryId` (int, optional), `locationId` (int, optional), `fromDate` (`YYYY-MM-DD`, optional, inclusive), `toDate` (`YYYY-MM-DD`, optional, inclusive), `page` (int, optional, default `1`, minimum `1`), `pageSize` (int, optional, default `12`, clamped to `1`–`100`)
* **Ordering:** Newest `dateFound` first, then highest `foundItemId`.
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
        "categoryName": "Electronics",
        "locationName": "Main Library",
        "publicDescription": "65W HP charger found near reading table 4.",
        "dateFound": "2026-12-20",
        "status": "Available"
      }
    ],
    "totalCount": 1,
    "page": 1,
    "pageSize": 12
  }
}
```
* **Rules:** Only `Status = "Available"` items are returned. `privateDetails` is **excluded**.
* **Errors:** `400` `"Start date must be on or before end date."` when `fromDate > toDate` · `401` unauthenticated.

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

#### 3. Reject Found Item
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
* **Errors:** `401` · `403` · `404` found item not found.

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
* **Errors:** `401` · `403` · `404` lost report or found item not found · `409` `"Resolved or cancelled lost reports cannot be matched."` · `409` `"Lost report is already matched."` · `409` `"Only available found items can be matched."` · `409` `"Found item is already matched."`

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
* **Errors:** `400` `proofDescription` `< 15` or `> 1000` characters, or missing phone / phone `> 25` chars · `401` · `403` not a Campus User · `404` found item not found · `409` `"You already have an active claim for this item."` · `409` `"Claims can only be submitted for available items."`.

---

### US-10: Review Claims
#### 1. Get Pending Claims (Side-by-Side)
* **Method & Endpoint:** `GET /api/officer/claims/pending`
* **Access:** `Lost & Found Officer`
* **Response (`200 OK`):** `data` is an array of `Pending` claims ordered oldest first, each with: `claimId`, `foundItemId`, `foundItemReferenceCode`, `foundItemTitle`, `publicDescription`, `privateDetails`, `storageBinCode`, `claimantUserId`, `claimantName`, `claimantEmail`, `contactPhone`, `proofDescription`, `status`, `submittedAt`.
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
* **Note:** Other `Pending` claims on the same item are automatically set to `Rejected` with reason `"Approved for another verified claimant."`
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
* **Response (`201 Created`):**
```json
{
  "success": true,
  "message": "Item handover recorded successfully.",
  "data": {
    "handoverId": 14,
    "claimId": 31,
    "itemStatus": "Returned",
    "lostReportStatus": "Resolved",
    "handedOverAt": "2026-12-22T15:00:00Z"
  }
}
```
* **Notes:** Response `lostReportStatus` is `"Resolved"` only when the returned item was matched to a lost report (and that report was not `Cancelled`); otherwise `null`. Handover marks the found item `Returned` and resolves the linked lost report in one transaction.
* **Errors:** `400` missing/invalid `idDocumentType` (> 50 chars), `idDocumentNumber` (> 60 chars), or `notes` (> 500 chars) · `401` · `403` · `404` claim not found · `409` `"An approved claim is required before handover."` · `409` `"Handover has already been recorded for this item."`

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
        "categoryName": "Electronics",
        "locationName": "Main Library",
        "dateLost": "2026-12-20",
        "status": "Matched",
        "isMatched": true,
        "matchNotice": "A potential match has been recorded by the Lost & Found Office.",
        "createdAt": "2026-12-22T10:15:00Z"
      }
    ],
    "foundReports": [
      {
        "foundItemId": 18,
        "referenceCode": "FI-2026-000018",
        "title": "Black HP Laptop Charger",
        "categoryName": "Electronics",
        "locationName": "Main Library",
        "dateFound": "2026-12-20",
        "status": "Pending Verification",
        "createdAt": "2026-12-22T10:20:00Z"
      }
    ],
    "claims": [
      {
        "claimId": 31,
        "foundItemId": 18,
        "foundItemTitle": "Black HP Laptop Charger",
        "status": "Approved",
        "submittedAt": "2026-12-22T13:30:00Z",
        "storageBinCode": "BIN-A3",
        "pickupInstructions": "Visit the Haramaya University Lost & Found Office with your Campus ID to collect this item.",
        "rejectionReason": null
      }
    ]
  },
  "errors": null
}
```
* **Rules:** Only the authenticated caller's records are returned. `storageBinCode` and `pickupInstructions` are populated only for `Approved` claims; `rejectionReason` is populated only for `Rejected` claims. `privateDetails` is never returned.

---

### US-13: Manage Users and Reference Data
* **Access:** `System Administrator` only

| Method & Endpoint | Request Body | Success & Key Errors |
| :--- | :--- | :--- |
| `GET /api/admin/users` | *(none)* | `200` List of users with `userId`, `fullName`, `email`, `phoneNumber`, `roleId`, `roleName`, `isActive`, `createdAt` (never `passwordHash`) |
| `PATCH /api/admin/users/{id}` | `{ "roleId": 2, "isActive": true }` (both optional) | `200` Updated user with the same fields as `GET` · `400` invalid `roleId` · `404` user not found · `409` `"At least one active System Administrator account must remain."` (deactivating/demoting the last active admin) |
| `GET /api/admin/categories` | *(none)* | `200` All categories (active & inactive); rows have `categoryId`, `name`, `isActive`, `createdAt` |
| `POST /api/admin/categories` | `{ "name": "Electronics" }` (`name` required, max 100) | `201` Created category · `400` invalid name · `409` `"Name already exists."` |
| `PUT /api/admin/categories/{id}` | `{ "name": "Electronics", "isActive": false }` (`isActive` optional) | `200` Updated category · `400` invalid name · `404` not found · `409` `"Name already exists."` |
| `DELETE /api/admin/categories/{id}` | *(none)* | `200` Deleted (if unused) · `404` not found · `409` `"Category is in use and cannot be deleted. Deactivate it instead."` |
| `GET /api/admin/locations` | *(none)* | `200` All campus locations (active & inactive); rows have `locationId`, `name`, `isActive`, `createdAt` |
| `POST /api/admin/locations` | `{ "name": "Main Library" }` (`name` required, max 120) | `201` Created location · `400` invalid name · `409` `"Name already exists."` |
| `PUT /api/admin/locations/{id}` | `{ "name": "Main Library", "isActive": false }` (`isActive` optional) | `200` Updated location · `400` invalid name · `404` not found · `409` `"Name already exists."` |
| `DELETE /api/admin/locations/{id}` | *(none)* | `200` Deleted (if unused) · `404` not found · `409` `"Location is in use and cannot be deleted. Deactivate it instead."` |

* **Common errors:** `401` unauthenticated · `403` not a System Administrator on every route above.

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
2. Open `/swagger` — every endpoint shows its summary, allowed roles, request schema, and all response codes with the `ApiResponse` envelope.
3. Call `POST /api/auth/login` with a demo account from [`docs/demo-data.md`](./demo-data.md), copy `data.token`, click **Authorize**, paste the token, then call protected endpoints.