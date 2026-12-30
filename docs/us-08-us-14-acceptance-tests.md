# US-08 to US-14 Acceptance Test Cases

These cases map match, claim, handover, dashboard, administration, and reporting behavior to backend tests. Run from `backend/`:

```sh
dotnet test LostAndFound.sln --filter "FullyQualifiedName~OfficerWorkflowTests|FullyQualifiedName~AdminAndReportsTests|FullyQualifiedName~P0FixesTests|FullyQualifiedName~AcceptanceGapTests"
```

## US-08: Match Lost and Found Items

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US08-AC1 | An item is Available and several same-category lost reports are Open. | An Officer opens suggested matches. | Candidate rows are Open, same-category reports; same location and nearby dates rank ahead of weaker matches. | `US08_AC1_SuggestedMatchesPrioritizeSameLocationAndNearbyDates` |
| US08-AC2 | An Open lost report and Available found item are linked by an Officer. | The owner opens My Activity. | Match is saved, report status is `Matched`, and match notice and linked item appear. | `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport` |
| US08-AC3 | A lost report is Cancelled or Resolved. | An Officer tries to link it to an Available found item. | API returns `409` and `Resolved or cancelled lost reports cannot be matched.` | `US08_AC3_CancelledLostReportCannotBeMatched`; `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport` |

## US-09: Submit Ownership Claim

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US09-AC1 | An item is Available and a Campus User provides proof of at least 15 characters and a valid phone. | They submit a claim. | API returns `201`; claim status is `Pending` and proof/contact details are available to the Officer review queue. Short proof (`< 15` chars) or blank/invalid phone returns `400`. | `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport`; `US09_SubmitClaimRejectsShortProofAndMissingPhone`; `MatchedItemClaim_IsReservedForLostReportOwner_AndPhoneIsValidated` |
| US09-AC2 | The user already has a Pending claim for the same item. | They submit another claim. | API returns `409` and `You already have an active claim for this item.` | `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport` |
| US09-AC3 | A found item is Pending Verification and is not Available. | A Campus User submits a claim. | API returns `409` and explains claims are only accepted for Available items. | `US09_AC3_CannotClaimFoundItemBeforeItIsAvailable` |

## US-10: Review Claims

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US10-AC1 | A claim is Pending and the found item has private identifying details. | An Officer opens pending claims. | The review row includes private details beside the claimant's proof description and phone. | `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport` |
| US10-AC2 | An item has several Pending claims. | An Officer approves one claim. | The selected claim is Approved, item becomes `Claimed`, and other Pending claims become Rejected with `Approved for another verified claimant.` | `US10_AC2_ApprovingOnePendingClaimClaimsItemAndRejectsOtherPendingClaims` |
| US10-AC3 | An Officer rejects a Pending claim without a reason. | They submit rejection. | API returns `400` and `Rejection reason is required.` | `US10_AC3_RejectingPendingClaimRequiresRejectionReason` |

## US-11: Record Item Handover

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US11-AC1 | A found item is Claimed and its claim is Approved. | An Officer records claimant ID type and number and confirms handover. | Response records Officer and timestamp, item becomes `Returned`, and linked lost report becomes `Resolved`. | `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport` |
| US11-AC2 | A claim is Pending and its item is not Claimed. | An Officer tries to record handover. | API returns `409` and `An approved claim is required before handover.` | `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport` |
| US11-AC3 | Handover was already recorded for the item. | An Officer submits a second handover. | API returns `409` and rejects the duplicate. | `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport` |

## US-12: View Personal Dashboard

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US12-AC1 | A Campus User has a lost report, found report, and claim. | They open My Activity. | Separate lost, found, and claim collections include each record and its current status (including `rejectionNote` on rejected found reports). | `US12_AC1_MyActivityReturnsThreeCollectionsWithCurrentStatuses`; `US12_MyActivityIncludesRejectionNoteForRejectedFoundReport` |
| US12-AC2 | The user's claim is Approved and not handed over. | They view My Activity. | Pickup instructions identify the Lost & Found Office, storage bin, and Campus ID requirement. | `FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport` |
| US12-AC3 | The user's claim was rejected because another claimant was approved. | They view My Activity. | The claim shows the rejection reason `Approved for another verified claimant.` | `US10_AC2_ApprovingOnePendingClaimClaimsItemAndRejectsOtherPendingClaims` |

## US-13: Manage Users and Reference Data

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US13-AC1 | An Administrator manages an account role or active state. | They change role or activate/deactivate the account. | Change is saved; authorization or login behavior reflects the new account state on the next request. | `US13_AC1_RoleAndAccountStatusChangesTakeEffectImmediately`; `AdminUsers_ListHidesHashes_AndDeactivationBlocksLogin` |
| US13-AC2 | A category or location name already exists, including different letter casing. | Administrator creates another with that name. | API returns `409` and `Name already exists.` | `US13_AC2_AC3_DuplicateNamesAndInUseDeletionAreRejected` |
| US13-AC3 | A category or location is referenced by lost or found records. | Administrator tries to delete it. | API blocks deletion and advises deactivation instead. | `US13_AC2_AC3_DuplicateNamesAndInUseDeletionAreRejected` |

## US-14: Generate Reports

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US14-AC1 | A known date range contains one returned item and its linked lost report (or only pending items). | An Officer or Administrator requests the summary. | Totals, 100% recovery rate (or `0` when no verified items exist), pending count, and category/location counts match the records. | `US14_AC1_DateFilteredReportComputesTotalsRecoveryAndGroupedCounts`; `US14_ZeroVerifiedItemsReturnsZeroRecoveryRateAndCountsPendingSeparately` |
| US14-AC2 | An Available item was found 45 days ago and remains unclaimed. | User views the aging list. | Row includes its storage bin, found date, and exact days since found. | `US14_AC2_AgingListShowsExactDaysAndStorageBinForAvailableItem` |
| US14-AC3 | Start date is after end date. | User requests a report. | API returns `400` and `Start date must be on or before end date.` | `US14_AC3_ReportRejectsStartDateAfterEndDate` |

## Frontend and backend handoff

- Suggested matches come from same-category Open lost reports. Use the returned ranking and location/date match indicators; display the candidate lost report and found item before confirming `POST /api/officer/matches`.
- Show match notices from the owner's My Activity lost report row after match confirmation.
- Claim review rows include `privateDetails`, `proofDescription`, and contact details for Officer use. Never expose private item details in Campus User screens.
- Show `pickupInstructions` and `storageBinCode` only for Approved claims that have not been handed over; show `rejectionReason` for Rejected claims.
- Handover confirmation requires an Approved claim and claimant ID type/number. The API masks the document number in its response; do not expect or display the full number after submit.
- Reports accept inclusive `startDate` and `endDate`. Render totals, category/location groups, and aging rows from the response. Invalid date ranges should show the API message.
