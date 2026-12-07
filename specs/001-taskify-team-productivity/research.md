# Research: Taskify

## Orchestration and service boundaries

**Decision**: Use a .NET Aspire AppHost with independently deployable Identity, Work, Notifications, and Blazor Web projects; share only infrastructure defaults. Each service runs one instance and owns its in-memory state.

**Rationale**: Aspire composes and observes separate services without replacing service authorization or ownership. Grouping project, task, and comment state in Work permits atomic task changes without cross-service transactions. Single instances avoid divergent process-local state.

**Alternatives considered**: A monolith conflicts with the constitution's service boundary; separately storing tasks and projects adds cross-service consistency without a requested benefit. A durable or distributed store conflicts with the explicit in-memory-only decision.

**Reference**: [Microsoft's Aspire integration example](https://learn.microsoft.com/en-us/dotnet/orleans/host/aspire-integration).

## Blazor board and real-time events

**Decision**: Use interactive server-side Blazor with drag-and-drop plus a keyboard-accessible move control. Work sends authenticated SignalR invalidations to a BFF subscription; circuits refetch authoritative data, and reconnects trigger a fresh read.

**Rationale**: Server-side circuits support shared live interaction without exposing backend credentials to browser JavaScript. External notifications must be marshalled onto the circuit synchronization context, and connections can drop; updates cannot rely on events as a durable log.

**Alternatives considered**: Polling alone does not deliver the requested real-time UX; browser-to-Work hub connections add a separate browser authentication exposure; event payloads as authoritative state risk missed events.

**References**: [Blazor synchronization context](https://learn.microsoft.com/en-us/aspnet/core/blazor/components/synchronization-context?view=aspnetcore-10.0); [SignalR authentication](https://learn.microsoft.com/en-us/aspnet/core/signalr/authn-and-authz?view=aspnetcore-10.0).

## Authentication and authorization

**Decision**: An Identity service authenticates five secret-provisioned accounts and issues revocable opaque, time-limited bearer sessions. API services call protected introspection on every operation; the BFF keeps tokens server-side and authenticates the browser with a secure cookie. Sign-out revokes the token.

**Rationale**: The specification requires real credentials, equal permissions, denial by default, and effective sign-out. Live introspection supports revocation without shared storage or committing signing secrets. TLS, CSRF defenses, separate service credentials, and server-side validation secure trust boundaries.

**Alternatives considered**: Identity selection alone is not authentication. Self-contained long-lived JWTs require extra revocation machinery. A full external identity provider adds infrastructure outside the requested in-memory prototype. This is a prototype design, not a claim of production-grade identity infrastructure.

## Task concurrency

**Decision**: Require a positive task version in each assignment or status mutation and compare-and-update atomically; return `409 Conflict` for a stale version and refetch before retrying.

**Rationale**: Explicit optimistic concurrency prevents unnoticed overwrites, while a single Work store permits a short lock around the full validation and mutation. Versions are meaningful only within one running Work instance.

**Alternatives considered**: Last-write-wins violates the specification. HTTP ETags and `If-Match` are a viable alternative but unnecessary for this small explicit JSON contract.

**Reference**: [Optimistic concurrency overview](https://learn.microsoft.com/en-us/azure/storage/blobs/concurrency-manage).

## Volatility and notifications

**Decision**: Work data survives sign-out only while Work remains running; restart clears it and reseeds three projects. Identity restart invalidates sessions. Notifications exposes an authenticated empty read-only collection; no generation or delivery is implemented.

**Rationale**: These are the user's explicit resolutions of the persistence conflict and notification scope. The specification is updated accordingly.

**Alternatives considered**: Persistent snapshots would violate in-memory-only; inventing notification triggers or fake messages would expand scope.
