---
description: "Implementation tasks for Taskify Team Productivity"
---

# Tasks: Taskify Team Productivity

**Input**: Design documents from `specs/001-taskify-team-productivity/`

**Prerequisites**: `plan.md` and `spec.md`; also `research.md`, `data-model.md`, `contracts/api.md`, and `quickstart.md`

**Tests**: Included because the plan, quickstart, and constitution require unit, integration/contract, and browser coverage.

**Organization**: Tasks are grouped by user story so each increment can be implemented and verified independently.

## Phase 1: Setup

**Purpose**: Create the solution and the planned service and test project skeletons.

- [X] T001 Create the `src/Taskify.sln` solution and project files for `src/Taskify.AppHost/Taskify.AppHost.csproj`, `src/Taskify.ServiceDefaults/Taskify.ServiceDefaults.csproj`, `src/Taskify.Web/Taskify.Web.csproj`, `src/Taskify.Identity/Taskify.Identity.csproj`, `src/Taskify.Work/Taskify.Work.csproj`, and `src/Taskify.Notifications/Taskify.Notifications.csproj` targeting .NET 10.
- [X] T002 [P] Create the xUnit unit and integration test projects in `tests/Taskify.UnitTests/Taskify.UnitTests.csproj` and `tests/Taskify.IntegrationTests/Taskify.IntegrationTests.csproj`, with references to the solution projects they exercise.
- [X] T003 [P] Create the browser test project in `tests/Taskify.BrowserTests/Taskify.BrowserTests.csproj` and configure its browser test runner.

## Phase 2: Foundational

**Purpose**: Establish orchestration, shared hosting defaults, and the common service-to-Identity validation mechanism required by protected services.

**Checkpoint**: All services start under Aspire, share health/telemetry defaults, and can validate a user session without sharing Identity's private store.

- [X] T004 Configure service defaults for health checks, telemetry, HTTPS, and shared hosting behavior in `src/Taskify.ServiceDefaults/Extensions.cs`.
- [X] T005 Configure Aspire service discovery and single-instance orchestration for AppHost, ServiceDefaults, Web, Identity, Work, and Notifications in `src/Taskify.AppHost/Program.cs`.
- [X] T006 Implement the shared Identity introspection HTTP client and secret-backed service-credential configuration in `src/Taskify.ServiceDefaults/Authentication/IdentityIntrospectionClient.cs` and `src/Taskify.ServiceDefaults/Authentication/IdentityServiceOptions.cs`; fail closed when Identity is unavailable and never log credentials or bearer tokens.

---

## Phase 3: User Story 1 - Sign in and view projects (Priority: P1)

**Goal**: A predefined team member can authenticate, access the three sample projects, and sign out; protected API access is denied without a valid session. The authenticated notifications collection is available and empty.

**Independent Test**: Start the app with valid secret configuration; sign in as all five predefined users and verify each sees exactly three sample projects, can open each project, and receives an empty notifications collection. Verify unauthenticated, invalid-credential, and signed-out requests are denied, with a generic login error.

### Tests for User Story 1

- [X] T007 [P] [US1] Add Identity endpoint integration tests for valid and invalid login, generic credential errors, sign-out revocation, expired/revoked sessions, protected-user access, and introspection service-credential authorization in `tests/Taskify.IntegrationTests/Identity/AuthenticationEndpointsTests.cs`.
- [X] T008 [P] [US1] Add Work and Notifications contract tests for protected project reads, exactly three seeded projects, project details, the empty notifications response, and denied unauthenticated access in `tests/Taskify.IntegrationTests/Work/ProjectAndTaskCreationTests.cs` and `tests/Taskify.IntegrationTests/Notifications/NotificationsEndpointsTests.cs`.
- [X] T009 [P] [US1] Add browser tests for sign-in, project-list access, generic failed-login feedback, and sign-out protection in `tests/Taskify.BrowserTests/AuthenticationAndProjectListTests.cs`.

### Implementation for User Story 1

- [X] T010 [US1] Define configured user and session records and startup configuration validation in `src/Taskify.Identity/Domain/UserAccount.cs`, `src/Taskify.Identity/Domain/UserSession.cs`, and `src/Taskify.Identity/Configuration/IdentityOptions.cs`; implement `User.id`, `User.userName`, `User.displayName`, `User.role`, and `User.credential` from `data-model.md` (Identity service / User), and `Session.token`, `Session.userId`, `Session.createdAt`, `Session.expiresAt`, and `Session.revocationState` from `data-model.md` (Identity service / Session).
- [X] T011 [US1] Implement the in-memory five-account store, salted password-hash verification, rate-limited sign-in support, and revocable opaque session store in `src/Taskify.Identity/Services/AccountStore.cs` and `src/Taskify.Identity/Services/SessionStore.cs`; reject missing, duplicate, or invalid account configuration at startup and keep all credentials out of source and responses.
- [X] T012 [US1] Implement session creation, current-session revocation, the authenticated five-user listing, and service-credential-protected session introspection according to `specs/001-taskify-team-productivity/contracts/api.md` in `src/Taskify.Identity/Endpoints/SessionEndpoints.cs`, `src/Taskify.Identity/Endpoints/UserEndpoints.cs`, and `src/Taskify.Identity/Endpoints/InternalSessionEndpoints.cs`.
- [X] T013 [US1] Implement the volatile project store and startup seeding of exactly three distinct sample projects in `src/Taskify.Work/Domain/Project.cs` and `src/Taskify.Work/Services/ProjectStore.cs`; implement `Project.id`, `Project.name`, and `Project.createdAt` from `data-model.md` (Work service / Project).
- [X] T014 [US1] Implement authenticated project-list and project-detail endpoints using the shared introspection client in `src/Taskify.Work/Endpoints/ProjectEndpoints.cs`, conforming to `GET /api/v1/projects` and `GET /api/v1/projects/{projectId}` in `specs/001-taskify-team-productivity/contracts/api.md`.
- [X] T015 [US1] Implement the authenticated empty notifications collection and fail-closed Identity validation in `src/Taskify.Notifications/Endpoints/NotificationEndpoints.cs` and `src/Taskify.Notifications/Program.cs`, conforming to `GET /api/v1/notifications` in `specs/001-taskify-team-productivity/contracts/api.md`.
- [X] T016 [US1] Implement the Blazor login/logout flow, secure server-side session and cookie handling, generic failed-login feedback, and authenticated project list/detail pages in `src/Taskify.Web/Components/Pages/Login.razor`, `src/Taskify.Web/Components/Pages/Projects.razor`, `src/Taskify.Web/Components/Pages/ProjectDetails.razor`, and `src/Taskify.Web/Services/AuthenticationService.cs`; keep bearer tokens server-side and require reauthentication after sign-out.

**Checkpoint**: All five configured users can sign in and view the seeded projects; revocation and unauthenticated access checks work, and notifications returns an authenticated empty collection.

---

## Phase 4: User Story 2 - Create a project and tasks (Priority: P1)

**Goal**: An authenticated team member can add a project and create tasks on its board; invalid required text is rejected without changing state.

**Independent Test**: Sign in, create a named project, create a titled task, and reopen the project to verify its four standard columns and that the task is in To Do. Submit blank, whitespace-only, and over-limit values and confirm no item is created.

### Tests for User Story 2

- [X] T017 [P] [US2] Add Work integration/contract tests for project creation, task creation and retrieval, project-task relationship checks, trimmed required text, length boundaries, and no mutation after invalid input in `tests/Taskify.IntegrationTests/Work/ProjectAndTaskCreationTests.cs`.
- [X] T018 [P] [US2] Add unit tests for project-name and task-title validation, task defaults, and four-column board initialization in `tests/Taskify.UnitTests/Work/ProjectAndTaskDomainTests.cs`.
- [X] T019 [P] [US2] Add browser tests for creating a project and task and displaying validation errors without success feedback in `tests/Taskify.BrowserTests/ProjectAndTaskCreationTests.cs`.

### Implementation for User Story 2

- [X] T020 [US2] Implement project creation with trimmed required-name validation and the 100-character maximum in `src/Taskify.Work/Services/ProjectService.cs` and `src/Taskify.Work/Endpoints/ProjectEndpoints.cs`; enforce `Project.name` as defined in `data-model.md` (Work service / Project).
- [X] T021 [US2] Implement the in-memory task entity and store in `src/Taskify.Work/Domain/TaskItem.cs` and `src/Taskify.Work/Services/TaskStore.cs`; implement `Task.id`, `Task.projectId`, `Task.title`, `Task.status`, `Task.assigneeId`, `Task.version`, and `Task.createdAt` from `data-model.md` (Work service / Task), including server-generated IDs/timestamps, initial ToDo status, version 1, and project ownership.
- [X] T022 [US2] Implement authenticated task list, detail, and creation endpoints in `src/Taskify.Work/Endpoints/TaskEndpoints.cs` for `GET /api/v1/projects/{projectId}/tasks`, `GET /api/v1/projects/{projectId}/tasks/{taskId}`, and `POST /api/v1/projects/{projectId}/tasks` from `specs/001-taskify-team-productivity/contracts/api.md`; enforce trimmed nonblank titles up to 200 characters, reject unknown fields, and leave state unchanged on failure.
- [X] T023 [US2] Implement project creation and task creation forms, task loading, and the ordered To Do / In Progress / In Review / Done board columns in `src/Taskify.Web/Components/Pages/Projects.razor`, `src/Taskify.Web/Components/Pages/ProjectDetails.razor`, and `src/Taskify.Web/Components/Shared/TaskBoard.razor`.

**Checkpoint**: A signed-in user can create a project and task; the task appears once in To Do, all four columns remain visible when empty, and invalid input has no side effects.

---

## Phase 5: User Story 3 - Assign work and track its progress (Priority: P1)

**Goal**: A team member can assign or unassign tasks and move them between any standard columns, with conflict-safe updates and board refresh across connected sessions.

**Independent Test**: Create a task, assign/change/clear its assignee, and move it in both directions using drag-and-drop and the keyboard-accessible control. Confirm other sessions refresh, a stale version is rejected without overwrite, and the task retains its other details.

### Tests for User Story 3

- [ ] T024 [P] [US3] Add unit and API integration tests for valid/invalid assignees, all allowed statuses, same-value no-ops, atomic version increments, stale-version 409 responses, and unchanged state after conflicts in `tests/Taskify.UnitTests/Work/TaskMutationTests.cs` and `tests/Taskify.IntegrationTests/Work/TaskMutationEndpointsTests.cs`.
- [ ] T025 [P] [US3] Add browser tests for assignment changes, clearing assignment, drag-and-drop, keyboard movement, conflict feedback, and cross-session board refresh after reconnect in `tests/Taskify.BrowserTests/TaskBoardCollaborationTests.cs`.

### Implementation for User Story 3

- [ ] T026 [US3] Implement Work-side lookup of configured users through `GET /api/v1/users` in `src/Taskify.Work/Services/IdentityUserClient.cs`; forward the already validated caller session because the contract requires a user bearer token, reject unknown assignee IDs, and never access Identity's private account store.
- [ ] T027 [US3] Implement atomic status and assignee compare-and-update operations in `src/Taskify.Work/Services/TaskService.cs` and `src/Taskify.Work/Endpoints/TaskEndpoints.cs`; enforce `Task.status`, `Task.assigneeId`, and `Task.version` from `data-model.md` (Work service / Task), return 409 for stale versions without mutation, and preserve the version on no-op updates.
- [ ] T028 [US3] Implement the authenticated `/hubs/v1/board-changes` invalidation channel in `src/Taskify.Work/Hubs/BoardChangesHub.cs` and emit `BoardChanged` only after successful task changes from `src/Taskify.Work/Services/TaskService.cs`.
- [ ] T029 [US3] Implement the BFF SignalR subscription, circuit-safe board refresh, reconnect refetch, and revoked-session checks in `src/Taskify.Web/Services/BoardChangeSubscriber.cs` and `src/Taskify.Web/Components/Pages/ProjectDetails.razor`.
- [ ] T030 [US3] Implement task assignee selection, drag-and-drop, keyboard-accessible status movement, and stale-update refresh/retry messaging in `src/Taskify.Web/Components/Shared/TaskCard.razor`, `src/Taskify.Web/Components/Shared/TaskBoard.razor`, and `src/Taskify.Web/Components/Shared/TaskMoveControl.razor`.

**Checkpoint**: Assignment and status changes are authorized, validated, atomic, and visible across active sessions; drag-and-drop and keyboard controls both work.

---

## Phase 6: User Story 4 - Discuss a task (Priority: P2)

**Goal**: Signed-in team members can add nonblank comments to tasks and read the complete discussion in creation order with verified author and server timestamp.

**Independent Test**: Add comments to a task as two different predefined users, reopen it, and verify comment order, author display names, and timestamps. Verify blank and over-limit comments are rejected without changing the thread.

### Tests for User Story 4

- [ ] T031 [P] [US4] Add comment API contract/integration tests for authenticated creation, server-derived author and timestamp, ascending sequence, trimmed text boundaries, blank/over-limit rejection, and no mutation after failure in `tests/Taskify.IntegrationTests/Work/TaskCommentEndpointsTests.cs`.
- [ ] T032 [P] [US4] Add browser tests for adding and reading comments as different users and displaying validation errors in `tests/Taskify.BrowserTests/TaskDiscussionTests.cs`.

### Implementation for User Story 4

- [ ] T033 [US4] Implement the comment entity and per-task atomic append/read service in `src/Taskify.Work/Domain/TaskComment.cs` and `src/Taskify.Work/Services/CommentStore.cs`; implement `Comment.id`, `Comment.taskId`, `Comment.authorId`, `Comment.body`, `Comment.createdAt`, and `Comment.sequence` from `data-model.md` (Work service / Comment), deriving author/time on the server and preserving deterministic per-task order.
- [ ] T034 [US4] Implement authenticated comment list/create endpoints in `src/Taskify.Work/Endpoints/CommentEndpoints.cs` for `GET` and `POST /api/v1/projects/{projectId}/tasks/{taskId}/comments` from `specs/001-taskify-team-productivity/contracts/api.md`; validate the project-task relationship and trimmed nonblank body up to 5,000 characters before mutation.
- [ ] T035 [US4] Implement task discussion display and comment submission with author, creation time, creation order, and validation feedback in `src/Taskify.Web/Components/Shared/TaskDiscussion.razor` and `src/Taskify.Web/Components/Shared/TaskCard.razor`.

**Checkpoint**: Authenticated users can add and read correctly ordered task comments; invalid submissions do not alter the thread.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: Complete cross-story documentation, end-to-end verification, and the required usability evaluation.

- [ ] T036 [P] Document configuration keys, secure secret provisioning, service boundaries, API behaviors, error handling, and restart/session-loss semantics in `specs/001-taskify-team-productivity/quickstart.md`; ensure implementation-facing code and endpoints satisfy the constitution's documentation requirements.
- [ ] T037 Add end-to-end browser coverage for sign-out persistence, Work restart reseeding, Identity restart session invalidation, and cross-service failure behavior in `tests/Taskify.BrowserTests/ServiceRestartAndVolatilityTests.cs`.
- [ ] T038 Run the complete unit and integration suites with `dotnet test` from the repository root and execute the documented browser scenarios in `specs/001-taskify-team-productivity/quickstart.md`; resolve failures without weakening the documented contracts.
- [ ] T039 Conduct and record the representative first-use evaluation for project/task creation, assignment/status movement, comment discovery, and board usability against the measurable thresholds in `specs/001-taskify-team-productivity/spec.md`.

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: No dependencies; create solution/project skeletons first.
- **Foundational (Phase 2)**: Depends on Setup; AppHost, shared hosting defaults, and introspection client block protected service work.
- **User Stories (Phase 3+)**: Depend on the Foundational phase. Stories are prioritized P1 before P2; story-specific tasks within a phase follow test → domain/service → endpoint → UI integration order.
- **Polish (Phase 7)**: Depends on the stories selected for delivery; restart tests and evaluation require the implemented services and UI.

### User Story Dependencies

- **User Story 1 (P1)**: Starts after Foundational. Establishes authentication, session validation, and project reads used by later stories.
- **User Story 2 (P1)**: Starts after User Story 1 because project/task creation extends the authenticated project APIs and UI. Its creation flow is independently testable once US1 is complete.
- **User Story 3 (P1)**: Starts after User Story 2 because task mutation, assignment, and board controls require persisted-in-process tasks and the board UI.
- **User Story 4 (P2)**: Starts after User Story 2 because comments require existing tasks; it is otherwise independent of task assignment and movement in US3.

### Within Each User Story

- Write and run the story's tests before implementation.
- Implement domain state and validation before endpoint behavior, then integrate the UI.
- Keep service ownership boundaries intact; use documented APIs for cross-service access.
- Verify each story against its independent test criteria at the checkpoint.

### Parallel Opportunities

- Setup tasks T002 and T003 can run in parallel after the solution skeleton task T001.
- Foundational service-default and AppHost configuration tasks T004 and T005 can proceed independently; T006 uses the service-default project and can begin after T004.
- In US1, test tasks T007–T009 can be authored in parallel; the Identity, Work project-store, and Notifications implementation can be divided after the shared foundation, with protected Work/Notifications endpoints integrating the Identity API.
- In US2, T017–T019 can be authored in parallel; project validation, task domain work, and UI work can proceed in separate files once their API/domain prerequisites are available.
- In US3, T024 and T025 can be authored in parallel; task mutation, SignalR invalidation, and UI controls touch separate service/UI components, with integration sequenced after their underlying APIs exist.
- In US4, T031 and T032 can be authored in parallel; comment storage, endpoints, and UI can be implemented as separate layers in dependency order.
- T036 documentation and T037 restart-test authoring can proceed in parallel; T038 validation and T039 evaluation follow implementation.

## Parallel Example: User Story 1

```text
After T006, author T007 Identity tests, T008 project/notifications contract tests, and T009 browser tests in parallel.
After the tests are defined, implement T010–T012 Identity, T013–T014 Work project reads, and T015 Notifications; integrate T016 once their APIs are available.
```

## Parallel Example: User Story 2

```text
Author T017 Work API tests, T018 domain tests, and T019 browser tests in parallel.
Implement T020 project validation and T021 task domain state; then implement T022 endpoints and T023 board/forms against those APIs.
```

## Parallel Example: User Story 3

```text
Author T024 mutation tests and T025 collaboration/browser tests in parallel.
Implement T026 identity lookup and T027 atomic mutations; then T028–T030 event delivery, BFF refresh, and board controls.
```

## Parallel Example: User Story 4

```text
Author T031 comment API tests and T032 discussion browser tests in parallel.
Implement T033 comment storage, T034 endpoints, and T035 discussion UI in dependency order.
```

## Implementation Strategy

### MVP First (User Story 1)

1. Complete Phase 1 and Phase 2.
2. Complete User Story 1, including authentication, project visibility, and protected empty notifications.
3. Stop and validate the US1 independent test criteria before extending the board.

### Incremental Delivery

1. Deliver Setup + Foundational, then authenticate and view projects (US1).
2. Add project/task creation (US2) and validate it independently.
3. Add assignment, movement, concurrency protection, and collaboration (US3).
4. Add task discussions (US4), then verify restart semantics and usability criteria.

### Suggested MVP Scope

The smallest useful MVP is **User Story 1**: secure sign-in/sign-out, five predefined accounts, three seeded projects, protected project reads, and the empty authenticated notifications contract. User Story 2 is the next increment that makes the board useful for creating new work.
