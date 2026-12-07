# Quickstart and Validation

These are implementation-phase instructions for the proposed layout; the repository does not yet contain the application or its tests.

## Prerequisites and setup

1. Install the .NET 10 SDK and the compatible Aspire tooling selected by implementation. Trust the ASP.NET Core development HTTPS certificate with `dotnet dev-certs https --trust`.
2. Provision exactly five distinct configured users (one `ProductManager`, four `Engineer`), salted password hashes, a separate introspection service credential, and a separate board-channel credential through an approved encrypted secret provider or ephemeral runtime injection. Plaintext .NET user-secrets files alone are insufficient. Never put secrets in source or command history. Identity must fail startup if this configuration is missing or invalid.
3. From the repository root, after implementation, run `dotnet restore` and `dotnet run --project src\Taskify.AppHost`. Open the HTTPS frontend URL shown by Aspire. No database or persistence setup is required.

The implementation must document exact secret keys and provisioning commands without publishing actual secret values. Service URLs and ports are supplied by Aspire rather than hard-coded.

## End-to-end scenarios

1. Verify unauthenticated project and task access is denied. Sign in as each of the five configured accounts and verify exactly three initial projects; use a wrong password and verify the generic error. Sign out and confirm protected pages and API calls are denied.
2. Sign in, create a project and a task, and verify an empty four-column board followed by a task in To Do. Submit blank and over-limit names, titles, and comments; verify useful errors and no new records. Verify the limits in [data-model.md](data-model.md).
3. Assign a task, change and clear its assignee, and move it directly between columns using drag-and-drop and the keyboard-accessible control. Confirm the task appears once and retains its details. Add comments as different users; verify author and creation order.
4. Open the same project in two authenticated browser sessions. Move a task in one and verify the other refreshes without manual navigation. Submit two changes based on the same task version and verify one is rejected as a conflict; refresh and retry. Disconnect and reconnect a session and confirm it refetches.
5. Sign out and back in while services remain running and confirm accepted changes remain. Restart Work and verify user-created data is gone and the three sample projects are reinitialized. Restart Identity and verify existing sessions are invalid. This loss is expected.
6. With a valid bearer session, call the documented project and task endpoints and `GET /api/v1/notifications`; confirm the latter returns an empty collection. Repeat protected calls without a token and after revocation; expect denial. Validate invalid IDs, statuses, assignees and versions against [the contract](contracts/api.md).

## Automated verification

After implementation, run `dotnet test` from the repository root for unit, integration, and contract suites. Run the browser test command documented by the implementation for drag-and-drop, keyboard movement, multiple sessions, reconnect and restart. Include server-side boundary validation, CSRF, expired/revoked sessions and concurrent task mutation in the suites. Run a representative usability evaluation against the timing and rating thresholds in [spec.md](spec.md); automated tests alone cannot establish those outcomes.
