# Implementation Plan: Taskify Team Productivity

**Branch**: `davidxw-aspire-board-plan` | **Date**: 2026-12-07 | **Spec**: [spec.md](spec.md)

## Summary

Build an authenticated five-person Kanban application using .NET Aspire to orchestrate an interactive server-side Blazor frontend and independently deployable Identity, Work, and Notifications services. Work owns projects, tasks, and comments in a single in-memory store; it exposes versioned REST endpoints and publishes board invalidations. The frontend offers drag-and-drop and an accessible move control, refreshing boards in real time. Notifications has a read-only empty contract; generation is deferred. Volatile data and sessions are lost on service restart.

## Technical Context

**Language/Version**: C# and .NET 10 LTS; pin an Aspire version compatible with .NET 10 during implementation.

**Primary Dependencies**: .NET Aspire AppHost and service defaults, ASP.NET Core, interactive server-side Blazor, SignalR, ASP.NET Core authentication and authorization, xUnit and ASP.NET Core integration testing.

**Storage**: Process-local in-memory stores only; no database, files, distributed cache, or persistence. Work, Identity, and Notifications restart independently and lose their own state. Work starts with three sample projects; restarting Identity invalidates all sessions.

**Testing**: Unit tests for domain rules and atomic concurrency; integration and contract tests per service including authentication, authorization, boundaries, and real-time reconnect; browser tests for keyboard and drag interactions, cross-session updates, and restart semantics.

**Target Platform**: Local development on Windows, Linux, or macOS with .NET 10 SDK; HTTPS-capable web browsers and server hosting.

**Project Type**: Aspire-orchestrated web application with independent ASP.NET Core services.

**Performance Goals**: Meet the specification's first-use evaluation thresholds; real-time delivery is best-effort, with refresh on reconnect rather than a claimed latency SLA.

**Constraints**: Exactly five preconfigured identities; no registration, credentials in source, durable data, silent overwrites, or horizontal replicas of a state-owning service. Restart resets data; suitable for a prototype, not durable production workloads.

**Scale/Scope**: Five users, three seed projects, four fixed columns; projects, tasks, comments, assignment, authentication, and a read-only notifications contract.

## Constitution Check

| Principle | Pre-design gate | Post-design gate |
|---|---|---|
| I. Security-first | PASS: authenticated, authorized access; credential provisioning and TLS required. | PASS: trust boundaries, session revocation, validation and risk mitigations described below and in contracts; no persistent sensitive data. |
| II. Validate all input | PASS: validate at each receiving boundary. | PASS: types, limits, allowed values and negative tests identified in model and contracts. |
| III. Microservices | PASS: independently deployable services own their domains. | PASS: Identity, Work, and Notifications use documented versioned interfaces; no cross-service store access. |
| IV. Complete documentation | PASS: implementation must document every module, type, member, and endpoint. | PASS: contract and testing requirements include documentation review; code documentation remains an implementation gate. |

No constitution exceptions are required. The in-memory decision supersedes spec persistence and is recorded in [spec.md](spec.md).

## Architecture and Security

- **Boundaries**: Identity owns the five configured accounts and volatile sessions. Work owns projects, tasks, comments and board change events. Notifications owns its empty notification read model. The Blazor frontend is a backend-for-frontend (BFF), not an owner of domain data. Aspire provides orchestration, discovery, and health/telemetry; it is not a security boundary.
- **Flow**: Browser over HTTPS → Blazor BFF → HTTPS service APIs with a user's opaque bearer session. Identity authenticates and issues the session; Work and Notifications validate it through Identity's authenticated introspection endpoint for every request. The browser receives a secure, HttpOnly, SameSite authentication cookie; keep the bearer token in a server-side session store, never in URLs or browser storage. Sign-out revokes the Identity session and clears the BFF session and cookie. Protected REST clients may authenticate directly and use their bearer token over HTTPS.
- **Identity**: Provision exactly five distinct configured accounts, roles and salted password hashes through a secret provider that encrypts persisted secrets, or inject them ephemerally at runtime; fail startup for missing, duplicate, or invalid configuration. Plaintext local user-secrets files alone do not satisfy the encryption-at-rest gate. Verify passwords using a standard password-hashing implementation; never seed passwords or hashes in source. Deny by default, use generic credential failures, rate-limit sign-in, and use short-lived, revocable sessions. Introspection requires a separate secret-backed service credential. All roles have identical access.
- **Real time**: Work emits non-sensitive project invalidation events after successful commits via an authenticated SignalR channel. The BFF subscribes with a secret-backed service credential and refreshes affected authorized circuits. On reconnect or suspected event loss, refetch the board; REST data is authoritative. Recheck session validity for subsequent operations and before sending to a circuit. Events never claim a failed mutation succeeded.
- **Input and concurrency**: Validate UI input for usability, and validate paths, headers, bodies, identity and allowed values again at each receiving service. Work atomically verifies task version and applies updates under one lock; stale versions receive `409 Conflict` without mutation. Reload before retrying. Comments append atomically with verified author and server time.
- **Risk mitigations**: TLS protects credentials, cookies, tokens, and service traffic; do not log secrets or tokens. CSRF protection applies to cookie-authenticated mutations and sign-out, with origin checks where applicable. Razor encoding prevents stored XSS. Validate service credentials and audience for event/introspection channels. Bound request sizes and reject invalid IDs and values. Domain data and sessions have no persistent store; persisted configuration secrets require encryption at rest. OS swap or crash dumps remain deployment risks and must be restricted. Single instances and restarts are explicit limitations, not durability guarantees.
- **Tests and review**: Exercise valid, invalid, maximum and over-limit input at every service; unauthenticated/unauthorized, revoked and expired sessions; CSRF; concurrent updates; reconnect and state loss. Review complete code and endpoint documentation before merge.

## Project Structure

### Documentation

```text
specs/001-taskify-team-productivity/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── contracts/
│   └── api.md
└── quickstart.md
```

### Proposed source layout

```text
src/
├── Taskify.AppHost/             # Aspire orchestration
├── Taskify.ServiceDefaults/     # Shared hosting and telemetry
├── Taskify.Web/                 # Blazor BFF and board UI
├── Taskify.Identity/            # Accounts and sessions
├── Taskify.Work/                # Projects, tasks, comments and board events
└── Taskify.Notifications/       # Empty read-only notification contract
tests/
├── Taskify.UnitTests/
├── Taskify.IntegrationTests/
└── Taskify.BrowserTests/
```

**Structure Decision**: Keep task and project operations together so task ownership and optimistic updates are atomic within one service. Services communicate only through versioned interfaces; shared hosting utilities do not own domain data.

## Complexity Tracking

No constitution violations or exceptions.
