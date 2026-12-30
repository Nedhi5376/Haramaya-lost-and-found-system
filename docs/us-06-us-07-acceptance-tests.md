# US-06 and US-07 Acceptance Test Cases

These cases map public found item search and Officer verification to backend tests. Run from `backend/`:

```sh
dotnet test LostAndFound.sln --filter "FullyQualifiedName~ReportingTests|FullyQualifiedName~OfficerWorkflowTests|FullyQualifiedName~AcceptanceGapTests"
```

## US-06: Search and Filter Items

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US06-AC1 | Available items and a Pending Verification item have different keywords, categories, locations, and dates. | A Campus User searches with keyword, category, location, and inclusive date range together, plus sort options. | Only the Available item matching every selected filter is returned; valid `sort` values reorder results and invalid `sort` / overlong `keyword` return `400`. | `US06_AC1_SearchRequiresKeywordCategoryLocationAndDateFiltersToMatch`; `US06_SearchSupportsSortOptionsAndRejectsInvalidSortOrOversizedKeyword` |
| US06-AC2 | An Available item has private identifying details stored. | A Campus User views search results and the item detail. | Public responses contain the item but omit `privateDetails` and its stored private marker. | `US06_AC2_PublicSearchAndDetailNeverExposePrivateIdentifyingDetails` |
| US06-AC3 | No Available item matches the search keyword. | The search completes. | API returns `200`, `totalCount: 0`, and an empty `items` array. | `US06_AC3_NoMatchesReturnAnEmptyPageForTheFrontendEmptyState` |

## US-07: Verify Found Item

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US07-AC1 | A report is Pending Verification and the Officer supplies a storage bin code. | Officer verifies and publishes it. | The item becomes `Available`, records `checkedByUserId` and `checkedAt`, and appears in public search. | `US07_AC1_VerificationRecordsOfficerAndTimeThenPublishesItem` |
| US07-AC2 | A Pending Verification report is invalid or duplicate. | Officer rejects it with a reason. | Status becomes `Rejected`, the rejection and Officer/time are recorded, and public search/detail do not expose it. | `US07_AC2_RejectedFoundItemIsNotInPublicSearchOrDetail` |
| US07-AC3 | A Pending Verification item is being verified without a storage bin code. | Officer submits a blank value. | API returns `400` with `Storage location code is required.` and leaves the item pending. | `US07_AC3_VerifyingWithoutStorageLocationCodeIsRejected` |

## Frontend and backend handoff

- Search query parameters are `keyword`, `categoryId`, `locationId`, `fromDate`, and `toDate`; date boundaries are inclusive. The API combines every supplied filter and returns only `Available` items.
- Render the API `data.items` list and `data.totalCount`. For zero results, show a clear empty state and a **Reset Filters** button. The response behavior is automated; the empty state and reset interaction need a frontend check.
- Public search and detail DTOs exclude `privateDetails`. Keep claimant proof as the source for ownership review and do not display the stored identifying details to Campus Users.
- The Officer verification action requires `storageBinCode` and uses `PATCH /api/officer/found-items/{id}/verify`. On success, refresh the public searchable item state; on a blank field, show the API message.
- Reject through `PATCH /api/officer/found-items/{id}/reject` with a required `rejectionNote`. Remove rejected records from any cached public results; public detail returns `404` after rejection.
