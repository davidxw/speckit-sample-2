# Quickstart and Validation

These are implementation-phase instructions for the proposed layout; the repository does not yet contain the application or its tests.

## Prerequisites and setup

1. Install the .NET 10 SDK and compatible Aspire tooling. Trust the ASP.NET Core development HTTPS certificate with `dotnet dev-certs https --trust`.
2. Provision runtime-only configuration through an approved secret provider. Do not store credentials, password hashes, or service credentials in source, ordinary appsettings files, command history, or plaintext .NET user-secrets files.
   - Set `TASKIFY_IDENTITY_SERVICE_CREDENTIAL` to a separate random service-to-service secret.
   - For each index `1` through `5`, set `TASKIFY_USER_{index}_ID` to a distinct UUID, `TASKIFY_USER_{index}_USERNAME`, `TASKIFY_USER_{index}_DISPLAY_NAME`, `TASKIFY_USER_{index}_ROLE`, and `TASKIFY_USER_{index}_PASSWORD_HASH`. Configure one `ProductManager` and four `Engineer` roles.
   - Generate a salted hash by running `dotnet run --project src\Taskify.Identity -- --hash-password` and entering the password at the hidden prompt. Store the resulting hash directly in the secret provider. The password-hash utility never emits the plaintext password.
   - Identity fails startup if any account is missing, duplicated, invalid, or has an invalid role. Work and Notifications fail startup when the service credential is missing.
3. From the repository root, run `dotnet restore src\Taskify.sln` and `dotnet run --project src\Taskify.AppHost`. Open the HTTPS frontend URL shown by Aspire. AppHost starts one instance of each service. No database or persistence setup is required.

The implementation must document exact secret keys and provisioning commands without publishing actual secret values. Service URLs and ports are supplied by Aspire rather than hard-coded.

## End-to-end scenarios

1. Verify unauthenticated project and task access is denied. Sign in as each of the five configured accounts and verify exactly three initial projects; use a wrong password and verify the generic error. Sign out and confirm protected pages and API calls are denied.
2. Sign in, create a project and a task, and verify an empty four-column board followed by a task in To Do. Submit blank and over-limit names, titles, and comments; verify useful errors and no new records. Verify the limits in [data-model.md](data-model.md).
3. Assign a task, change and clear its assignee, and move it directly between columns using drag-and-drop and the keyboard-accessible control. Confirm the task appears once and retains its details. Add comments as different users; verify author and creation order.
4. Open the same project in two authenticated browser sessions. Move a task in one and verify the other refreshes without manual navigation. Submit two changes based on the same task version and verify one is rejected as a conflict; refresh and retry. Disconnect and reconnect a session and confirm it refetches.
5. Sign out and back in while services remain running and confirm accepted changes remain. Restart Work and verify user-created data is gone and the three sample projects are reinitialized. Restart Identity and verify existing sessions are invalid. This loss is expected.
6. With a valid bearer session, call the documented project and task endpoints and `GET /api/v1/notifications`; confirm the latter returns an empty collection. Repeat protected calls without a token and after revocation; expect denial. Validate invalid IDs, statuses, assignees and versions against [the contract](contracts/api.md).

## Automated verification

Run `dotnet test src\Taskify.sln` from the repository root for unit and API integration/contract suites. Browser tests use Playwright and require `TASKIFY_BROWSER_BASE_URL`, `TASKIFY_BROWSER_USERNAME`, and `TASKIFY_BROWSER_PASSWORD` to target a running, provisioned HTTPS app; without these values, the browser scenarios are skipped. The implemented browser flows cover sign-in, generic failed-login feedback, sign-out, project creation, and task creation. Include server-side boundary validation, CSRF, expired/revoked sessions and concurrent task mutation in the remaining planned suites. Run a representative usability evaluation against the timing and rating thresholds in [spec.md](spec.md); automated tests alone cannot establish those outcomes.
