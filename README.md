# Employee Task Management System

ASP.NET Core 8 Web API + Next.js (App Router, TypeScript) app for managing personal work items, with JWT auth, server-side filtering and paging, and optimistic concurrency. Some parts of the brief are deliberately out of scope; see [Not implemented](#not-implemented).

```
backend/                     ASP.NET Core solution (TaskManagement.sln)
  src/TaskManagement.Domain          Entities, enums, domain rules
  src/TaskManagement.Application     Services, DTOs, validators, repository interfaces
  src/TaskManagement.Infrastructure  EF Core, repositories, migrations, JWT and password hashing, seeder
  src/TaskManagement.Api             Controllers, exception handling, DI, Swagger
  tests/TaskManagement.UnitTests
  tests/TaskManagement.IntegrationTests
frontend/                    Next.js app
docker-compose.yml           SQL Server + API + web
```

## Quick start (Docker)

Requires Docker Desktop.

```bash
cp .env.example .env        # set MSSQL_SA_PASSWORD and JWT_SIGNING_KEY
docker compose up --build
```

| Service | URL                                   |
|---------|---------------------------------------|
| Web     | http://localhost:3000                 |
| API     | http://localhost:5080/swagger         |

Migrations are applied and demo data is seeded on startup. The UI is deliberately minimal: a task list (search, filters, sorting, paging, edit and delete) and a single form for creating and editing tasks. Log in with `demo@taskmanager.local` / `Password123`, or register a new account.

> On Apple Silicon, SQL Server runs under amd64 emulation (Rosetta must be enabled in Docker Desktop).

## Running locally without Docker

Prerequisites: .NET 8 SDK, Node 20+, and a SQL Server instance (for example `docker compose up sqlserver`).

### API

```bash
cd backend/src/TaskManagement.Api
cp appsettings.example.json appsettings.Development.json   # fill in connection string + signing key
dotnet run                                                 # http://localhost:5080/swagger
```

`appsettings.Development.json` is git-ignored. You can use `dotnet user-secrets` instead.

Migrations are in `TaskManagement.Infrastructure/Persistence/Migrations`. They are applied on startup when `Database:ApplyMigrationsOnStartup` is `true`, or you can apply them manually:

```bash
cd backend
dotnet ef database update -p src/TaskManagement.Infrastructure -s src/TaskManagement.Api
```

The seeder (`Database:Seed`) is idempotent: it only creates the demo user and tasks if that user does not exist yet.

### Web

```bash
cd frontend
cp .env.example .env.local     # NEXT_PUBLIC_API_URL=http://localhost:5080
npm install
npm run dev                    # http://localhost:3000
```

## Tests

```bash
# Backend: unit and integration tests
cd backend
dotnet test
```

The integration tests use `WebApplicationFactory<Program>` against a real SQL Server started with **Testcontainers**, so Docker must be running. To use an existing server instead, set `TEST_SQL_CONNECTION` to a connection string. The tests create a database called `TaskManagementTests`.

```bash
# Frontend (no automated tests, see below)
cd frontend
npm run typecheck
```

What the tests cover:

- **Unit (7):** due date not in the past, completed tasks cannot go back to Pending, editing keeps an existing past due date, overdue calculation, JWT subject and expiry, duplicate email rejection, and wrong password rejection.
- **Integration (5):** user isolation (user B gets 404 on read, update and delete of user A's task), search + filter + sort + pagination in one query, 409 on a stale RowVersion, 400 for a past due date, and 401 without a token. Every error response is checked for ProblemDetails with a `traceId`.

## API

| Method | Route                   | Notes |
|--------|-------------------------|-------|
| POST   | `/api/auth/register`    | 201 with tokens |
| POST   | `/api/auth/login`       | |
| GET    | `/api/tasks`            | `search, status, priority, sortBy (dueDate/priority/createdAt), sortOrder, page, pageSize (max 100)` |
| GET    | `/api/tasks/{id}`       | |
| POST   | `/api/tasks`            | |
| PUT    | `/api/tasks/{id}`       | Body must include the `rowVersion` from the last read |
| DELETE | `/api/tasks/{id}`       | |

Every error is returned as `application/problem+json` with a `traceId`. Validation errors also include an `errors` map.

## Architectural decisions and trade-offs

**Layering.** Domain, Application, Infrastructure and Api, with dependencies pointing inward. Controllers only call one service method each. Business rules live in `TaskItem`: creation and update validation, the due date rule, allowed status transitions (a completed task can be reopened to InProgress but cannot go straight back to Pending), and overdue logic. Services coordinate validation, ownership and persistence.

Data access goes through repositories (`ITaskRepository`, `IUserRepository`) and an `IUnitOfWork`. The interfaces are defined in Application, which has no EF Core dependency, and the EF Core implementations live in Infrastructure. The repositories are query-oriented rather than generic CRUD: `ITaskRepository.ListAsync` builds the filtering, sorting and paging in SQL and project straight into DTOs. `IUnitOfWork` turns `DbUpdateConcurrencyException` into an application-level `ConcurrencyConflictException`. The trade-off is a few more types, and the repositories return Application DTOs for read queries. That keeps reads efficient, at the cost of a stricter separation between domain and read models.

**Auth and token storage.**
- Access tokens are HMAC-SHA256 JWTs that expire after 15 minutes, with 30 seconds of clock skew. The user id always comes from the validated `sub` claim (`ICurrentUser`), never from the route, query or body.
- There are no refresh tokens. When the access token expires the user logs in again (see [Not implemented](#not-implemented)).
- Passwords are hashed with ASP.NET Core Identity's `PasswordHasher<T>` (PBKDF2).
- Frontend: the access token and its expiry are kept in `sessionStorage`, so a reload keeps the session until the token expires and closing the tab ends it. It can be read by XSS; **for production** I would use an `HttpOnly` cookie or a BFF.
- The Axios response interceptor clears the session on any 401, and the route guard then redirects to `/login?returnTo=…`. Logging out only clears the client session. The token stays valid on the server until it expires.

**Ownership isolation.** Every task query starts from `Tasks.Where(t => t.UserId == currentUser)`. A task owned by someone else returns the same 404 as an id that does not exist, so the API never reveals whether a resource exists.

**Concurrency.** `TaskItem.RowVersion` is a SQL Server `rowversion`. On update the service loads the task, sets the RowVersion's *original value* to the one the client sent, applies the changes and saves. A `DbUpdateConcurrencyException` becomes a 409 ProblemDetails response. On a conflict the edit screen shows the error message. There is no merge or reload flow. Delete uses `ExecuteDeleteAsync` (one statement, no RowVersion check). A delete always wins, which seemed acceptable here.

**Querying and indexing.** Listing runs `AsNoTracking()`, applies filters, `COUNT`, `ORDER BY` (with `Id` as a tie-breaker for stable paging) and `OFFSET/FETCH`, then projects straight into `TaskDto`, all in SQL. `isOverdue` is computed in the projection. Enums are stored as `int` so sorting by priority follows Low < Medium < High.

Indexes:
- `Users(Email)` unique. Emails are normalized (trimmed and lower-cased) before they are stored.
- `Tasks(UserId, Status, DueDateUtc)` for status-filtered lists sorted by due date.
- `Tasks(UserId, DueDateUtc)` for the default list.
- `Tasks(UserId, CreatedAtUtc)` for sorting by creation date.

Search uses `LIKE '%term%'`, which is case-insensitive under SQL Server's default collation but cannot use an index seek. That is fine at this size; see below.

**Dates.** The API stores and returns `DateTimeOffset` in UTC. The UI uses `<input type="datetime-local">` and parses the value explicitly as local time (`new Date(y, m, d, h, min)`), then sends `toISOString()`. This avoids the off-by-one-day bug you get from `new Date("YYYY-MM-DD")`, which is parsed as UTC midnight.

**Errors.** `AddProblemDetails()` plus a `GlobalExceptionHandler` (`IExceptionHandler`) maps exceptions as follows: validation and domain errors to 400, authentication failures to 401, not found to 404, concurrency and duplicate email to 409, and anything else to a generic 500 with no details. `UseStatusCodePages()` turns the empty 401 and 403 responses from the JWT middleware into ProblemDetails too. `traceId` is added to every problem response.

**Bonus items included.** Docker Compose and an idempotent seeder.

### What I'd improve next for production scale

- Add rate limiting on `/api/auth/*` and account lockout.
- Use full-text search or a persisted computed column for title search, and keyset pagination for deep pages.
- Add structured logging (Serilog) with correlation ids, OpenTelemetry traces, and health checks.
- Support an `Idempotency-Key` header on `POST /api/tasks`, and soft delete with an audit trail.
- Add CI (build, test with Testcontainers, frontend tests), and run migrations as a deployment step instead of at app startup.

## Not implemented

These parts of the brief were left out on purpose to keep the scope down. Roughly 70% of the brief is covered.

| Area | Missing | What it would take |
|------|---------|--------------------|
| Auth | `POST /api/auth/refresh` and `POST /api/auth/logout`. No refresh tokens: no storage, rotation, revocation or reuse detection. Sessions last for one access token (15 minutes). | `RefreshToken` entity with a hashed token, expiry, `RevokedAtUtc` and `ReplacedByTokenHash`; rotate on refresh; revoke the whole family on reuse. |
| Frontend auth | Silent token refresh in the Axios interceptor, with concurrent 401s queued behind a single refresh call. A 401 currently logs the user out. | A shared in-flight refresh promise; replay queued requests once with the new token. |
| Dashboard | `GET /api/tasks/summary` and the summary cards (Total, Pending, In Progress, Completed, Overdue). | One `GROUP BY` query with conditional `COUNT`s over the user's tasks; the `(UserId, Status, DueDateUtc)` index already covers the overdue count. |
| Concurrency UX | The edit screen shows the 409 message but offers no "load latest" or "overwrite" options. The backend 409 handling is complete. | Keep the user's edits on 409, refetch the task, and let the user reload or resubmit with the new `rowVersion`. |
| Frontend tests | None. The brief lists them as recommended. | Vitest + React Testing Library for form validation, the route guard and the interceptor. |
| Integration tests | No tests for refresh or summary, since those features are not implemented. | |
| Bonus | `/health` check, structured logging (Serilog), `Idempotency-Key`, soft delete. | |
# recruitement-accessment
