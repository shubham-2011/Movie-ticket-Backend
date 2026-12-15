# Movie Ticket System Improvement Plan

## Objective

Improve the existing movie-ticket application in a safe sequence: establish a reliable build, close identity and API security gaps, make booking concurrency robust, then improve user experience and operational readiness.

This plan is based on the [codebase analysis](./codebase-analysis.md) and [booking concurrency design](./booking-concurrency-design.md). It is a delivery plan, not a claim that the listed work is already complete.

## Current baseline

- Angular 18 standalone frontend and ASP.NET Core 8/MySQL backend.
- The frontend production build has CSS budget errors; the development server can still compile.
- The API project now excludes nested demo projects and builds cleanly apart from existing nullability warnings. Windows Application Control blocked loading the rebuilt assembly for live endpoint checks.
- MySQL migrations were applied locally before these changes. The unique-email migration is prepared but not applied yet; its data preconditions and runtime behavior need verification.
- Booking creation has a serializable transaction, but not request idempotency, explicit reservation holds, or payment-event deduplication.
- Local development DB/JWT values are now in .NET user-secrets, and the JWT signing key was rotated. Production secrets still need managed configuration.
- Admin creation and account lookup use separate user/admin tables. The current implementation does not guarantee a single email namespace across both tables at the database level.

## Implementation status

### Completed in this pass

- Excluded nested demo and generated sources from the API project; backend build succeeds.
- Removed local DB/JWT secrets from tracked development settings and stored them in .NET user-secrets.
- Restricted development CORS to the local frontend origins.
- Added JWT role claims and protected admin endpoints; user endpoints now require authentication except registration/login, with self/admin ownership checks.
- Added a frontend bearer-token interceptor that sends tokens only to the local API origins.
- Added cross-role email duplicate checks, normalized email handling, bounded email columns, and unique per-table email indexes in a prepared EF migration.
- Deleted the older duplicate-looking admin account; the requested account remains.
- Added focused interceptor tests for API token attachment and third-party token exclusion.
- Added JWT fallback authorization, public browse/login exceptions, admin-only management routes, and identity-bound booking/review/profile access.
- Moved the workspace `knowledge/` documents into `Movie-ticket-Backend/knowledge/`.

### Verification

- Backend `dotnet build`: passed with 8 existing nullability warnings.
- Frontend development build: passed.
- Focused interceptor tests: 2 passed.
- Server-side endpoint runtime tests were blocked: Windows Application Control prevented the rebuilt API assembly from executing.
- Frontend production build: still fails on existing CSS budgets and initial bundle size.
- Full frontend suite: 23 of 32 tests fail due to existing missing `HttpClient`/router providers in test setup.

### Blocked or not yet implemented

- The unique-email migration is not applied. The EF command-line tool could not load the app assembly, and Windows Application Control also blocked executing the rebuilt assembly. Do not bypass that policy; in an approved environment, check email data first, then run the API once with `RunDatabaseMigrations=true` to apply the EF migration and exit.
- Live API authorization checks could not be completed for the same execution-policy reason.
- Authorization changes compile, but they must be runtime-tested in an approved environment before deployment.
- Idempotent booking, database reservation holds, payment webhook deduplication/refunds, Redis seat locks, UI persona work, CI, and operations remain future phases.

## Delivery principles

1. Keep the database authoritative for booking and payment state.
2. Derive identities from validated authentication claims, not client-supplied IDs.
3. Use small migrations with rollback instructions and verify against a disposable database before local or production data.
4. Do not silently increase Angular budgets to hide oversized bundles or styles.
5. Add tests for each new behavior and preserve existing booking flows while migrating.
6. Never store or log plaintext passwords, tokens, payment secrets, or connection strings.

## Phase 0 — Stabilize the current branch

### Work

- Check the current backend/frontend diffs and finish or revert only task-related incomplete changes.
- Confirm which admin record should remain, and verify the requested older record is deleted.
- Decide and document the canonical account identifier (email is currently used as the login name).
- Complete email normalization and uniqueness handling. Detect existing collisions before adding database constraints.
- Add and apply EF migrations for per-table unique email indexes. Keep cross-table duplicate prevention in the service/controller layer unless the account model is consolidated.
- Run backend build and available tests with the API stopped to avoid locked outputs.
- Run Angular production build and unit tests; record baseline warnings and errors.

### Acceptance checks

- `dotnet build` succeeds for the API project without compiling nested demo apps.
- Existing frontend test command completes, and Angular production build failures are either fixed or tracked as explicit follow-up work.
- Duplicate email creation is rejected regardless of case or surrounding whitespace.
- The removed admin can no longer log in; the retained account can log in.
- User/admin GET and create responses never contain password hashes.

## Phase 1 — Protect credentials and identity

### Work

- Remove database credentials and JWT signing keys from tracked configuration.
- Load local development values through .NET user secrets or environment variables; use a managed secret store in deployment.
- Rotate credentials previously present in tracked files or shared in chat/logs.
- Add backend authorization policies for admin-only operations and authenticated user operations.
- Add role claims consistently to both user and admin JWTs.
- Derive user/admin identity from authenticated claims. Reject requests that attempt to act on a different account.
- Apply authorization to booking history, profile updates, admin CRUD, and destructive endpoints.
- Ensure password changes require the current password and return only safe profile fields.
- Add login throttling and consistent authentication failure responses.

### Acceptance checks

- No usable database or signing credentials remain in committed config.
- Anonymous callers cannot perform protected writes.
- A normal user cannot access admin operations or another user's bookings/profile.
- A user cannot change another account's email or password by changing a route ID.
- Admin and user tokens contain the correct subject, ID, and role claims.

## Phase 2 — Establish API and frontend contracts

### Work

- Centralize frontend API URLs in Angular environment configuration.
- Add typed request/response DTOs for login, registration, password change, movie, showtime, seat, and booking operations.
- Validate all incoming IDs, strings, dates, prices, seat lists, file sizes, and content types at the API boundary.
- Normalize route and domain naming; retain compatibility routes until frontend callers are migrated.
- Return consistent problem details for validation, conflict, not-found, and server errors.
- Replace raw exception text in HTTP responses with logged server-side details and safe client messages.
- Add a shared frontend HTTP error handler/interceptor and accessible error messaging.

### Acceptance checks

- The frontend can target a configured API host without editing component/service source.
- Invalid DTOs receive predictable 400 responses.
- Missing resources receive 404; duplicate identity or seat conflicts receive 409.
- Server exception details and credentials do not appear in client responses.
- API DTOs match frontend TypeScript types for all critical flows.

## Phase 3 — Make booking safe under retries and races

### Work

- Add a client-provided idempotency key and unique database constraint for `(UserId, IdempotencyKey)`.
- Introduce showtime-specific seat inventory and reservation states.
- Reserve multiple seats in one SQL transaction, always locking seat rows in ascending ID order.
- Add explicit hold expiry using database UTC time.
- Make payment callbacks idempotent by provider event ID and payment ID.
- Add a transactional outbox for refund and payment follow-up work.
- Reject or refund payment callbacks when the reservation expired or no longer owns every seat.
- Add Redis atomic locks only after SQL reservation ownership and expiry logic is correct. Use a short TTL, token-checked Lua release, and a per-user/per-showtime active seat limit.
- If no payment provider exists yet, complete and test the reservation lifecycle first; implement gateway callbacks and refunds when the provider is selected.

### Acceptance checks

- Replaying the same idempotency key returns the original reservation, not another booking.
- Concurrent overlapping multi-seat requests result in at most one successful reservation.
- A multi-seat request either reserves every requested seat or none.
- Old-owner cleanup cannot release a newer owner's lock.
- An expired reservation cannot be confirmed by a delayed payment event.
- Duplicate payment events do not duplicate bookings or refunds.
- Database concurrency tests cover overlapping seats, lock expiry, retries, and failures.

## Phase 4 — Frontend experience and persona

### Work

- Replace the generic indigo/glass theme with the oxblood, gold, and bronze persona tokens.
- Establish reusable colors, typography, spacing, focus states, borders, and button treatments.
- Keep high-impact navigation and hero sections dark; evaluate paper reading surfaces for long-form movie content.
- Simplify ornament below 400 px and test the booking flow on narrow screens.
- Fix CSS budget failures by extracting repeated styles, removing unused rules, and splitting oversized components where appropriate.
- Reduce initial bundle size through route-level lazy loading and dependency review.
- Improve keyboard navigation, form labels, focus visibility, error announcements, and contrast.

### Acceptance checks

- Production Angular build passes configured budgets without blanket budget increases.
- Main movie browse-to-book flow works at mobile, tablet, and desktop viewport sizes.
- Keyboard-only users can complete login, search, seat selection, and booking.
- Persona colors meet documented contrast guidance for body text and controls.

## Phase 5 — Quality, deployment, and operations

### Work

- Add automated backend tests for authentication, authorization, duplicate emails, booking invariants, and error responses.
- Add frontend tests for login/registration, seat selection, idempotent submission UX, and booking failures.
- Add CI steps for restore, build, tests, migration validation, and production frontend build.
- Define environment-specific configuration, health checks, structured logs, and database backup/restore procedures.
- Add rate limits for login, registration, seat-hold attempts, and expensive search endpoints.
- Review dependency advisories and upgrade in tested, bounded batches.
- Document local setup, schema migration, test commands, and deployment rollback.

### Acceptance checks

- CI builds and tests both applications on a clean agent.
- Health endpoints report API and database readiness without exposing connection details.
- Logs include correlation IDs and useful error context without sensitive fields.
- A tested backup can be restored to a non-production environment.
- Dependency upgrades pass focused and full regression suites.

## Suggested milestones

| Milestone | Scope | Exit condition |
| --- | --- | --- |
| M0: Reliable baseline | Complete current uniqueness changes; clean builds and migration check | Buildable, tested baseline |
| M1: Secure accounts | Secrets, claims, authorization, password endpoints | Identity and access checks pass |
| M2: Stable contracts | DTO validation, configuration, safe errors | Frontend/API flows contract-tested |
| M3: Correct booking | Idempotency, SQL reservations, expiry, payment dedupe | Concurrency tests pass |
| M4: Product polish | Persona, responsive UI, accessibility, bundle budgets | Production UI build and UX checks pass |
| M5: Operable release | CI, health, logs, backup, dependency review | Release checklist complete |

## First implementation batch

Start with M0 and the smallest security slice:

1. Inspect the active worktree and finish the email uniqueness migration safely.
2. Build the backend with the API process stopped; run targeted API tests.
3. Build the frontend and capture remaining budget failures.
4. Move local secrets out of tracked settings and rotate them.
5. Add authorization to admin endpoints before extending booking features.

Do not begin Redis or payment-gateway integration before the SQL reservation invariants and test harness are in place.
