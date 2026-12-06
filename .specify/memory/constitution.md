# Taskify Constitution

## Core Principles

### I. Security-First

Feature designs MUST identify security risks and their mitigations before implementation. Access
to protected resources MUST require authentication and authorization, with access denied by
default and privileges limited to those needed. Secrets MUST NOT be committed or logged.
Sensitive data MUST be encrypted in transit and when persisted.

Rationale: Security controls prevent avoidable exposure and limit the impact of failures.

### II. Validate All User Input

All user-supplied data MUST be validated on the server before use or persistence, including at
each service boundary receiving user-originated data. Validation MUST enforce the expected type,
format, length or range, and allowed values, as applicable. Invalid input MUST be rejected without
changing application data or exposing internal details. Client-side checks MUST NOT replace
server-side validation.

Rationale: Validating at every receiving boundary prevents malformed or hostile input from
reaching application logic.

### III. Microservices Architecture

Application capabilities MUST be organized as independently deployable services with explicit
boundaries. Each service MUST own its domain logic and any persistent data it manages; other
services MUST use its documented, versioned interfaces rather than access its private storage.
Service interfaces MUST enforce the security and input-validation principles above.

Rationale: Clear ownership and contracts preserve service independence and protect trust
boundaries.

### IV. Complete Code Documentation

All code MUST be documented. Every module, type, function, method, and API endpoint MUST describe
its purpose and, where applicable, inputs, outputs, errors, and side effects. Non-obvious
implementation decisions MUST be explained where they occur. Documentation MUST be updated in
the same change as the code it describes.

Rationale: Complete, current documentation makes behavior maintainable and reviewable.

## Security and Architecture Constraints

- Design artifacts MUST identify protected resources, trust boundaries, data flows, and
  security-relevant configuration.
- Service contracts MUST document operations, input and output schemas, error responses,
  versioning, and authentication and authorization requirements.
- User input includes UI entries, API paths and parameters, headers, request bodies, and uploads.
- Credentials MUST be supplied through runtime configuration or a secret-management mechanism,
  never as committed values.

## Development Workflow and Quality Gates

- Feature plans MUST document service boundaries, input-validation rules, and identified security
  risks and mitigations before implementation.
- When a change introduces or modifies input handling, automated tests MUST cover valid, invalid,
  and boundary inputs. Changes to protected operations or service contracts MUST include
  automated tests of the affected authorization or contract behavior.
- Before merge, reviewers MUST verify compliance with this constitution and check that changed
  code and interfaces are documented.
- Vulnerabilities introduced by a change MUST be fixed before release.

## Governance

This constitution governs Taskify specifications, plans, implementation, and reviews and
supersedes conflicting project practices. Amendments MUST document their rationale, impact, and
any migration actions and MUST be approved by a project maintainer before adoption.

Constitution versions follow semantic versioning: MAJOR for incompatible principle removal or
redefinition, MINOR for a new principle or materially expanded guidance, and PATCH for
clarifications that do not change obligations. Specifications, plans, and code reviews MUST
record their compliance; deviations MUST be resolved before merge or approved as an amendment.

**Version**: 1.0.0 | **Ratified**: 2026-12-07 | **Last Amended**: 2026-12-07
