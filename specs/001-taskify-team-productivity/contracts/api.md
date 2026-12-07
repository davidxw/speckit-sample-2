# Taskify API Contract v1

All interfaces use HTTPS, JSON and `/api/v1` paths. UUIDs are canonical strings, times are ISO 8601 UTC, and field names use camelCase. Bodies reject unknown properties, invalid types, over-limit text and malformed IDs. Client-supplied text is trimmed before validation. APIs never return password hashes, bearer verifiers, internal exceptions or service secrets. User bearer tokens must be in the `Authorization: Bearer <token>` header, not a URL.

All endpoints except login require a valid session and accept either predefined role. The internal introspection endpoint instead requires its own service credential. Users share access to all projects. The BFF exchanges its server-side token with these APIs; its browser cookie is not a service credential. Authentication and authorization failures fail closed if Identity is unavailable.

## Common responses

| Status | Meaning |
|---|---|
| 400 | Malformed JSON, invalid path, body or parameter; `{"error":{"code":"validation_error","message":"...","fields":{"name":"..."}}}` |
| 401 | Missing, invalid, expired or revoked session, or generic failed login; `{"error":{"code":"unauthorized","message":"Authentication required or credentials invalid."}}` |
| 403 | Authenticated principal lacks the required service or user permission |
| 404 | Resource or task/project relationship not found |
| 409 | Stale task version; `{"error":{"code":"conflict","message":"Task changed; refresh before retrying."}}`; no mutation |
| 429 | Rate-limited sign-in; retry using `Retry-After` |
| 503 | Required service unavailable; no success or silent fallback |

Other errors use the same `error.code` and `error.message` envelope without internal details. Request bodies and response sizes are bounded. Input validation happens before mutation. Unknown routes return 404 and unsupported methods return 405.

## Identity service

| Method and path | Request | Success |
|---|---|---|
| `POST /api/v1/sessions` | `{"userName":"...","password":"..."}`; both nonblank and bounded | 201 `{"token":"...","expiresAt":"...","user":{"id":"uuid","displayName":"...","role":"Engineer"}}` |
| `DELETE /api/v1/sessions/current` | User bearer token | 204; revoke current session; subsequent use is 401 |
| `GET /api/v1/users` | User bearer token | 200 `{"items":[{"id":"uuid","displayName":"...","role":"Engineer"}]}`; exactly five |
| `POST /api/v1/internal/session-introspection` | Service credential in Authorization header; `{"token":"..."}` | 200 `{"active":true,"user":{"id":"uuid","displayName":"...","role":"Engineer"},"expiresAt":"..."}` or `{"active":false}` |

Login verifies both username and password without identifying which was wrong. Session creation and introspection responses are non-cacheable; the service credential is distinct from user sessions. Introspection never accepts a user session as its service credential. The account configuration has exactly one `ProductManager` and four `Engineer` users.

## Work service

All operations require a user bearer token, validated against Identity. Project and task objects use fields in [data-model.md](../data-model.md). Responses include the indicated objects:

- Project: `{"id":"uuid","name":"...","createdAt":"..."}`
- Task: `{"id":"uuid","projectId":"uuid","title":"...","status":"ToDo","assigneeId":null,"version":1,"createdAt":"..."}`
- Comment: `{"id":"uuid","taskId":"uuid","authorId":"uuid","authorDisplayName":"...","body":"...","createdAt":"...","sequence":1}`

| Method and path | Request | Success |
|---|---|---|
| `GET /api/v1/projects` | None | 200 `{"items":[project,...]}` |
| `POST /api/v1/projects` | `{"name":"..."}` | 201 project and `Location` of new project |
| `GET /api/v1/projects/{projectId}` | None | 200 project |
| `GET /api/v1/projects/{projectId}/tasks` | None | 200 `{"items":[task,...]}`; includes all statuses |
| `POST /api/v1/projects/{projectId}/tasks` | `{"title":"..."}` | 201 task with `ToDo`, null assignee and version 1; `Location` of task |
| `GET /api/v1/projects/{projectId}/tasks/{taskId}` | None | 200 task |
| `PUT /api/v1/projects/{projectId}/tasks/{taskId}/status` | `{"status":"InProgress","version":1}` | 200 updated task; same-status no-op keeps version |
| `PUT /api/v1/projects/{projectId}/tasks/{taskId}/assignee` | `{"assigneeId":"uuid" or null,"version":1}` | 200 updated task; same-assignee no-op keeps version |
| `GET /api/v1/projects/{projectId}/tasks/{taskId}/comments` | None | 200 `{"items":[comment,...]}` in ascending sequence |
| `POST /api/v1/projects/{projectId}/tasks/{taskId}/comments` | `{"body":"..."}` | 201 comment; author and timestamp derived by server |

Names, titles, and comment bodies have maximum lengths 100, 200, and 5,000 after trimming. Status must be exactly `ToDo`, `InProgress`, `InReview`, or `Done`; assignee must be null or a configured user. A positive integer version is mandatory and must match atomically. The task must belong to the route project. For a missing Identity dependency return 503 without mutating. Invalid or stale input leaves state unchanged.

### Board change channel

Work exposes `/hubs/v1/board-changes` over HTTPS as a SignalR endpoint authorized only for the BFF's dedicated service credential. Server-to-client `BoardChanged` payload: `{"projectId":"uuid"}`. This is a non-durable invalidation, not a data feed; only emit after an actual successful change. The BFF refetches via the user's authenticated REST session. Event ordering and delivery across disconnects are not guaranteed: refetch on reconnect and do not infer success from an event. A revoked or expired user session must not receive refreshed project content.

## Notifications service

| Method and path | Request | Success |
|---|---|---|
| `GET /api/v1/notifications` | User bearer token | 200 `{"items":[]}` |

The collection is scoped to the current user and always empty in this phase. No write, notification generation, mark-read, delivery or individual-item contract is provided.
