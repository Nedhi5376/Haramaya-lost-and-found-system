# US-03 to US-05 Acceptance Test Cases

These cases map lost and found reporting and lost report changes to backend tests. Run from `backend/`:

```sh
dotnet test LostAndFound.sln --filter "FullyQualifiedName~ReportingTests|FullyQualifiedName~OfficerWorkflowTests|FullyQualifiedName~AcceptanceGapTests"
```

## US-03: Report Lost Item

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US03-AC1 | A Campus User enters a title, active category and location, past date, description, and valid optional PNG photo. | They submit `POST /api/lost-reports`. | API returns `201`, a reference code, and status `Open`; photo URL is returned when a photo is provided. | `US03_AC1_ValidLostReportIsOpenAndReturnsReferenceCode` |
| US03-AC2 | A Campus User enters a future lost date. | They submit the form. | API returns `400` and `Date lost cannot be in the future.` | `US03_AC2_FutureLostDateIsRejectedWithSpecifiedMessage` |
| US03-AC3 | A Campus User attaches a non-JPG/PNG file or a file larger than 2 MB. | They submit the form. | API returns `400` and identifies the unsupported type or 2 MB size limit. | `US03_AC3_InvalidOrOversizedPhotoIsRejectedWithFileMessage` |

## US-04: Report Found Item

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US04-AC1 | A Campus User supplies valid found item details and private identifying details. | They submit `POST /api/found-items`. | API returns `201` with status `Pending Verification`; the reporter response omits private details while the officer pending queue includes them. | `US04_AC1_ValidFoundReportIsPendingAndPrivateDetailsAreOfficerOnly` |
| US04-AC2 | A found item is Pending Verification. | A Campus User searches, then an Officer verifies it and the user searches again. | The item is absent before verification and visible as `Available` afterwards. | `US04_AC2_PendingFoundItemIsHiddenUntilOfficerVerifiesIt` |
| US04-AC3 | A Campus User enters a future found date. | They submit the form. | API returns `400` and `Date found cannot be in the future.` | `US04_AC3_FutureFoundDateIsRejectedWithSpecifiedMessage` |

## US-05: Edit or Cancel Report

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US05-AC1 | A Campus User owns an Open lost report. | They edit it and then cancel it. | Edit succeeds and cancellation changes status to `Cancelled`. | `US05_AC1_OwnerCanEditAndCancelOpenReport` |
| US05-AC2 | The user's lost report is Matched or Resolved. | They try to edit or cancel it. | Each request returns `409` and `Matched or resolved reports cannot be modified.` | `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport` |
| US05-AC3 | A lost report belongs to another Campus User. | A different user tries to edit or cancel it. | Both requests return `403`; the report remains unchanged. | `US05_AC1_OwnerCanEditAndCancelOpenReport` |

## Frontend and backend handoff

- The lost report form should accept only JPG or PNG photos up to 2 MB and display the API's `message` beside the photo control when upload validation fails.
- Both date forms should show the exact API date error returned for a future date.
- After successful lost report creation, show the returned reference code and Open status.
- Found item reports remain out of public search until an Officer verifies them. Keep `privateDetails` out of every Campus User response and public list.
- Disable edit and cancel for non-Open lost reports in the UI, while handling the API's `409` message for stale pages or direct requests.
- Lost report edit and cancel endpoints require the authenticated report owner. Handle `403` without changing local report state.
