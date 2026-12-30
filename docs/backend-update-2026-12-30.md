# Backend Integration Update — 2026-12-30

**Scope:** Current US-08 through US-14 acceptance tests and integration notes. This update is limited to matching, claims, handovers, personal activity, administration, and reports.

**Verification:** `dotnet test LostAndFound.sln` → **39 passed, 0 failed** on the current backend review branch.

**Story test cases:** [`US-08 to US-14`](./us-08-us-14-acceptance-tests.md).
**Source of truth:** [`api-contract.md`](./api-contract.md); Development Swagger is available at `/swagger`.

## Integration notes

- Suggested matches are requested for an Available found item. The API returns same-category Open lost reports ranked by location and date proximity. Confirm with `POST /api/officer/matches`.
- Owners see the match status and notice in `GET /api/my-activity`.
- Claims require an Available item, proof details, and contact phone. Officers review pending claims with private item details.
- An approved claim exposes pickup instructions and storage bin in the claimant activity response until a handover is recorded. Handover responses mask the identity document number.
- User, category, and location administration is role protected. Duplicate names and deletion of in-use reference data return clear conflicts.
- Summary reports accept inclusive `startDate` and `endDate`; reversed ranges return `Start date must be on or before end date.`

See the acceptance test guide for criterion-by-criterion API tests and frontend integration notes.
