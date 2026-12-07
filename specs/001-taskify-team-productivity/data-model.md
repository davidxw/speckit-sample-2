# Data Model: Taskify

All domain state is process-local and volatile. IDs are server-generated UUIDs. Timestamps are UTC. No credentials or token values are returned by domain APIs. See [API contract](contracts/api.md).

## Identity service

### User

| Field | Rule |
|---|---|
| id | UUID, unique, stable in configured account set |
| userName | Nonblank, unique, configured login name |
| displayName | Nonblank, distinct, configured |
| role | `ProductManager` or `Engineer`; exactly one and four respectively |
| credential | Secret-configured salted password hash, never exposed in responses |

Exactly five configured users exist; registration and account editing are out of scope. An assignee must resolve to one of these users. Work validates user IDs via Identity, never by accessing its private store.

### Session

Opaque cryptographically random bearer token, user ID, creation and expiration timestamps, and revocation state. Identity stores only a secure token verifier, never logs the token, and validates expiration and revocation during introspection. Signing out revokes it; Identity restart invalidates all sessions. The BFF stores the bearer token server-side and binds its browser cookie to the BFF session.

## Work service

### Project

| Field | Rule |
|---|---|
| id | UUID, unique |
| name | Trimmed, nonblank, at most 100 characters |
| createdAt | UTC server time |

A project owns zero or more tasks. Each Work start seeds exactly three distinct sample projects and an empty collection of user-created work. Seeding never overwrites data during a running instance.

### Task

| Field | Rule |
|---|---|
| id | UUID, unique |
| projectId | Existing project UUID; immutable |
| title | Trimmed, nonblank, at most 200 characters |
| status | `ToDo`, `InProgress`, `InReview`, `Done`; initial `ToDo` |
| assigneeId | Null or one of the five predefined user IDs |
| version | Positive integer; increases atomically on a changed task |
| createdAt | UTC server time |

A task belongs to exactly one project and has exactly one status. Any status can move directly to any other; a move to the current status is a no-op. Assignment can be set, changed or cleared. Status and assignment mutations require the current version and are atomic; a stale version cannot overwrite a concurrent change. A successful no-op leaves the version unchanged.

### Comment

| Field | Rule |
|---|---|
| id | UUID, unique |
| taskId | Existing task UUID |
| authorId | Authenticated predefined user, derived from validated session |
| body | Trimmed, nonblank, at most 5,000 characters |
| createdAt | UTC server time |
| sequence | Monotonic per-task sequence for deterministic creation order |

Each comment belongs to one task. Return author display name and comments in ascending sequence. Appending a comment is atomic; comment creation does not change task version. A failed operation does not modify the store.

## Notifications service

The read-only notification collection is empty in this phase and has no notification-generation, delivery, write, or lifecycle behavior. Its response is scoped to the authenticated user. A future extension may define notification entities and events separately; none are implied by this contract.
