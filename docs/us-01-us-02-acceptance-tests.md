# US-01 and US-02 Acceptance Test Cases

These cases map the first two user stories to backend tests. Run them from `backend/` with:

```sh
dotnet test LostAndFound.sln --filter FullyQualifiedName~AuthTests
```

The backend tests can verify API responses, stored password hashing, and authorization. Page navigation and visual field highlighting require the frontend and are listed separately below.

## US-01: User Registration

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US01-AC1 | A visitor supplies a valid name, unique email, valid phone, and password of at least 8 characters. | They submit `POST /api/auth/register`. | API returns `201`; the account has the `Campus User` role; password is stored as a BCrypt hash; response does not include the password/hash. | `US01_AC1_ValidRegistrationCreatesCampusAccountAndKeepsPasswordOutOfResponse`; `AuthService_RegistersAndLogsIn` |
| US01-AC2 | An account already exists for the email. | A visitor submits registration again with that email. | API returns `409` and message `Email is already registered.` | `US01_AC2_RegisteredEmailIsRejectedWithSpecifiedMessage` |
| US01-AC3 | Required fields are missing/invalid and email is malformed. | Visitor submits registration. | API returns `400`; `errors` identifies full name, email, phone number, and password fields. | `US01_AC3_MissingAndInvalidFieldsReturnFieldSpecificValidationErrors` |

## US-02: User Login

| Case | Given | When | Then | Automated test |
| --- | --- | --- | --- | --- |
| US02-AC1 | An active Campus User, Officer, or Administrator enters correct credentials. | They submit `POST /api/auth/login`. | API returns `200`, a non-empty JWT, and the account’s current role in `data.user.roleName`. | `US02_AC1_ActiveUsersLoginAndReceiveTheirCurrentRole` |
| US02-AC2 | The user enters a wrong password or the account is inactive. | They submit login. | API returns `401` with the same generic message, `Invalid email or password.`, and does not disclose account state or password data. | `US02_AC2_WrongPasswordAndInactiveAccountReturnGenericUnauthorizedResponse` |
| US02-AC3 | A user is authenticated with a role that does not own a route. | They call an Officer or Administrator route directly. | API returns `403` with the standard authorization envelope. | `US02_AC3_EachRoleIsDeniedOfficerAndAdministratorRoutesOutsideItsRole` |

## Frontend acceptance checks

The backend test suite covers API behavior, persistence, and authorization only; the following UI outcomes should be verified in `frontend/` (tracked under Issue #26):

- After registration succeeds, navigate to the Login page.
- On registration validation errors, show each API `errors` entry beside the matching input.
- After login, route to the page for the role returned in `data.user.roleName`.
- Ensure protected routes also deny access in the UI; backend `403` remains the security enforcement.
