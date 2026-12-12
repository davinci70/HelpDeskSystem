# HelpDesk API

A REST backend for an internal help desk, built with ASP.NET Core 10, EF Core and CQRS. Customers open tickets, agents pick them up from the queue or an admin assigns them, every change is written to the ticket history, and the people involved get a push notification when something moves.

[![build](https://github.com/davinci70/HelpDeskSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/davinci70/HelpDeskSystem/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![license](https://img.shields.io/badge/license-MIT-blue)

## Live demo

Running on MonsterASP.NET: **https://helpdesksystem.runasp.net**. That URL opens the Scalar UI (it is also served at [/scalar/v1](https://helpdesksystem.runasp.net/scalar/v1)), so the whole API can be called from the browser: sign in through `POST /api/Auth/login`, which answers with `{ "token": "...", "tokenType": "Bearer" }`, paste that `token` into Scalar's Authentication panel, and the ticket endpoints open up. Health lives at [/health](https://helpdesksystem.runasp.net/health).

Sign in with any seeded account, password `Passw0rd!`:

| Account | Email | What it sees |
|---|---|---|
| Admin | admin@helpdesk.demo | all six tickets |
| Agent | agent@helpdesk.demo | the two unassigned tickets in the queue plus the two assigned to them |
| Agent 2 | agent2@helpdesk.demo | the same queue plus the two assigned to her, which the first agent cannot see |
| Customer | customer@helpdesk.demo | the three tickets they created |
| Customer 2 | customer2@helpdesk.demo | the three tickets they created, a different set |

The demo sits on a free tier that stops after 3 hours without traffic and wakes on the next request, so the first load after a quiet spell can take 20-30 seconds.

## What it does

- **Accounts** - registration and login with JWT bearer tokens. `POST /api/Auth/register` answers 201 with the created user, and `POST /api/Auth/login` answers 200 with `{ "token": "...", "tokenType": "Bearer" }` rather than a bare token string. Passwords are hashed with ASP.NET Core Identity's hasher, and the token carries the user id, name, email and role.
- **Tickets** - create, update, assign, start, resolve, close and reopen. The status lifecycle is explicit (`Open → InProgress → Resolved → Closed`, plus reopen), and an illegal transition is refused with a typed error instead of a silent write. A closed ticket is read-only: it can be edited or commented on again only after it is reopened.
- **Claiming** - an agent takes an unassigned ticket with `POST /api/Tickets/{id}/assign`, which is the only way work reaches them; a ticket that already has an assignee, or that is closed, cannot be claimed. An admin assigns any open ticket to any agent, which is also how work is redistributed. A closed ticket cannot be assigned by anyone, admin included: the way back is `POST /api/Tickets/{id}/reopen` and then assign.
- **Visibility** - a customer sees only the tickets they created, an agent the unassigned ones plus the ones assigned to them, an admin everything. That rule lives in one place, `TicketAccessRules`, and each of its four methods guards one kind of work: `VisibleTo` narrows the list query, `CanAccess` guards the by-id read, the comment list, the history and the four transitions that follow a claim (start, resolve, close, reopen), `CanModify` guards the edit and the comment writes, and `CanClaim` decides who may take a ticket over. The transitions keep their own state checks after the access check, so a ticket an agent can see in the queue but has not claimed answers 409 rather than a misleading 404. A ticket you may not see is reported as not found rather than edited, and an agent may read the queue but may only change a ticket once it is theirs.
- **Comments** - per ticket, with an internal flag, edit and soft delete. A comment cannot be added, edited or deleted on a closed ticket: all three comment writes answer 409 with `TicketComments.CannotCommentOnClosedTicket`, `CannotEditCommentOnClosedTicket` or `CannotDeleteCommentOnClosedTicket`.
- **History** - every transition, every edit and every comment event is recorded as a `TicketHistory` row and served from `GET /api/Tickets/{id}/history`, so a ticket can be read as a timeline.
- **Notifications** - Firebase push to the devices a user registered. If no Google credentials are present the API still starts and simply skips notifications. Push is best effort: a device that fails is logged and the ticket change is still committed.
- **Listing** - filtering by status, priority and category, free-text search, whitelisted sorting, and pagination clamped to 100 per page.
- **Priority** - `Low`, `Medium`, `High` and `Critical` are stored, filtered on, sorted on and shown, and no rule reads them: a `Critical` ticket follows exactly the same path as a `Low` one. Escalation rules are roadmap, not behaviour.

## Architecture

```
HTTP → Controller → MediatR handler → ApplicationDbContext (EF Core) → SQL Server
                          ↘ Result / Error → RFC 7807 problem response
                          ↘ Domain events → notification handlers → Firebase
```

The Scalar UI, generated from the OpenAPI document at runtime. Every operation carries its request and response schemas, the error responses share one `ProblemDetails` type, and the enums list their names next to the numeric values. The summaries and descriptions are written as XML comments on the controllers, the contracts and the responses, so the document explains each operation, its parameters, the status codes it can answer and the fields of every schema from the code itself instead of drifting beside it:

![Scalar UI showing the HelpDesk API endpoints](docs/scalar-ui.png)

| Layer | Location | Responsibility |
|---|---|---|
| API | `src/HelpDesk.API/` | Controllers, request contracts, auth wiring, exception handling |
| Application | `src/HelpDesk.Application/` | Commands, queries, validators, `Result`/`Error`, domain event handlers |
| Domain | `src/HelpDesk.Domain/` | Entities, aggregates, enums, domain events, invariants |
| Infrastructure | `src/HelpDesk.Infrastructure/` | EF Core context, configurations, migrations, JWT, password hashing, Firebase |
| Tests | `tests/` | Domain unit tests, handler tests and SQL Server integration tests |

**Conventions worth knowing**

- Handlers never throw for expected failures. They return `Result.Failure(TicketErrors.TicketNotFound)`, and `ToProblem()` turns that into a problem response with the right status code. That includes the closed-ticket rules: adding, editing or deleting a comment on a closed ticket is a typed `TicketCommentErrors` failure, not an exception. Unexpected exceptions are caught once by `GlobalExceptionHandler` and returned as a 500.
- `Ticket` is an aggregate root: private setters, invariants checked in the constructor, comments only reachable through the aggregate, and domain events raised on every transition.
- Domain events are dispatched inside the same transaction as the write, in `ApplicationDbContext.SaveChangesAsync`, so a notification never fires for a change that rolled back. The reverse is deliberately not true: a notification that fails is logged and the ticket change still commits, because a push is not worth losing the write over.
- Every command is validated by a FluentValidation pipeline behavior before the handler runs.

## Tech stack

| | |
|---|---|
| Runtime | .NET 10, ASP.NET Core |
| Data | EF Core 10 on SQL Server, code-first migrations |
| Application | MediatR (CQRS), FluentValidation, Mapster |
| Identity | JWT bearer, ASP.NET Core Identity password hasher |
| Notifications | Firebase Admin SDK (optional) |
| Logging | Serilog (console and rolling file) |
| Docs | Microsoft OpenAPI plus a Scalar UI, switched on with `Api:ExposeApiDocs` |
| Tests | xUnit, Moq, FluentAssertions, EF Core InMemory, plus integration tests against a real SQL Server |

## Getting started

**Prerequisites:** the .NET 10 SDK and a SQL Server instance (LocalDB is enough on Windows), or Docker.

```bash
git clone https://github.com/davinci70/HelpDeskSystem.git
cd HelpDeskSystem
```

Then create the database and run:

```bash
dotnet tool restore
dotnet ef database update --project src/HelpDesk.Infrastructure --startup-project src/HelpDesk.API
dotnet run --project src/HelpDesk.API
```

- Scalar UI (development): <http://localhost:5000/scalar/v1>
- OpenAPI document: <http://localhost:5000/openapi/v1.json>
- Health: <http://localhost:5000/health>

`appsettings.Development.json` carries a development-only signing key and the LocalDB connection string, so a fresh clone runs without any setup beyond the database.

### Production settings

The production signing key is not in the repository. Supply it from the environment, or keep it on your machine with user-secrets:

```bash
dotnet user-secrets init --project src/HelpDesk.API
dotnet user-secrets set "Jwt:SecretKey" "<random string, at least 32 characters>" --project src/HelpDesk.API
```

Every other setting the deployed site uses is listed under [Deployment](#deployment).

### Run everything with Docker

```bash
cp .env.example .env      # then edit the two values
docker compose up --build
```

The API listens on <http://localhost:8080> and SQL Server on 1433. The compose file has no Firebase credentials, so push notifications are off inside the container. It does set `Database__MigrateOnStartup=true`, so the schema is created on the first boot instead of the API coming up against an empty database.

### Demo data

A fresh database has no categories and no admin account, and promoting a user by hand is no way to look at the API. Turn on `Database:SeedDemoData` and an empty database is filled on startup with an admin, two agents, two customers, three categories and six tickets. Each customer owns three. The first agent owns two, one of them in progress with a public comment, the other resolved. The second agent owns two, one still open, the other in progress with an internal comment. The last two are unassigned and waiting in the queue. The visibility rule shows up straight away: the admin sees all six, each agent sees four (their two plus the queue), and neither agent sees the other's tickets.

```bash
dotnet user-secrets set "Database:SeedDemoData" "true" --project src/HelpDesk.API
dotnet run --project src/HelpDesk.API
```

| Role | Email | Password |
|---|---|---|
| Admin | `admin@helpdesk.demo` | `Passw0rd!` |
| Agent | `agent@helpdesk.demo` | `Passw0rd!` |
| Agent 2 | `agent2@helpdesk.demo` | `Passw0rd!` |
| Customer | `customer@helpdesk.demo` | `Passw0rd!` |
| Customer 2 | `customer2@helpdesk.demo` | `Passw0rd!` |

The seed is off by default, and it skips itself when the `Users` table already has rows, so it cannot write into a database that holds real accounts. These are demo credentials for a throwaway database, not something to reuse.

### Roles

Registration creates a `Customer`. To try the agent and admin flows, either sign in with the seeded accounts above or promote a user after registering:

```sql
-- 2 = Agent, 3 = Admin
UPDATE Users SET Role = 3 WHERE Email = 'you@example.com';
```

## Deployment

The live demo above runs on [MonsterASP.NET](https://www.monsterasp.net/) on their free plan, with SQL Server.

- **Site**: a free `*.runasp.net` subdomain, .NET 10 app pool, 256 MB memory, 5 GB disk.
- **Database**: one free SQL Server database of 1 GB. Its local connection string is set on the site, so the app and the database talk inside their network.
- **Deploy**: Git deploy against this repository. On the free plan it is manual: **Pull latest**, then **Build & publish**. The build runs `dotnet publish` on their server, so compiled output never goes into the repository.
- **HTTPS**: one click in the panel. The Let's Encrypt certificate renews itself, and http is redirected to https.

The settings the site carries, as environment variables in the panel:

| Key | Value | Why |
|---|---|---|
| `ASPNETCORE_ENVIRONMENT` | `Production` | No development-only behaviour |
| `ConnectionStrings__DefaultConnection` | the database's local connection string | Where the data lives |
| `Database__MigrateOnStartup` | `true` | EF Core migrations are applied on boot |
| `Database__SeedDemoData` | `true` | Demo accounts and tickets on a fresh database |
| `Api__ExposeApiDocs` | `true` | Scalar UI and the OpenAPI document outside development |
| `Jwt__SecretKey` | random 64 hex characters | Signing key, kept out of the repository |
| `Jwt__Issuer`, `Jwt__Audience` | `HelpDesk.API`, `HelpDesk.Client` | Token validation |
| `Jwt__ExpirationInMinutes` | `60` | Token lifetime |

Free-plan limits worth knowing: 256 MB of memory, the site stops after 3 hours without traffic and wakes on the next request, and every deploy is the two manual steps above.

## API overview

| Area | Routes | Access |
|---|---|---|
| Root | `GET /` | Anonymous, redirects to the Scalar UI |
| Auth | `POST /api/Auth/register`, `POST /api/Auth/login`, `GET /api/Auth/me` | Anonymous, `me` requires a token |
| Users | `GET /api/Users?role=Agent` | Admin, so an admin can find the id that assigning needs |
| Tickets | `GET /api/Tickets`, `GET /api/Tickets/{id}`, `POST /api/Tickets`, `PUT /api/Tickets/{id}` | Any signed-in user, scoped by role |
| Ticket workflow | `POST /api/Tickets/{id}/assign`, `/startProgress`, `/resolve`, `/close`, `/reopen` | Agent or Admin; an agent may claim only an unassigned ticket and act only on the one assigned to them |
| Comments | `GET` and `POST /api/Tickets/{id}/comments`, `PATCH` and `DELETE /api/Tickets/{ticketId}/comments/{commentId}` | Any signed-in user, scoped by role |
| History | `GET /api/Tickets/{id}/history` | Any signed-in user, scoped by role |
| Categories | `GET /api/Categories` | Any signed-in user, because creating a ticket needs a category id |
| Categories | `POST /api/Categories`, `PUT /api/Categories/{id}`, `DELETE /api/Categories/{id}` | Admin |
| Devices | `POST /api/NotificationDevices` | Any signed-in user |
| Health | `GET /health` | Anonymous; answers 503 when the database cannot be reached |

The routes are written here the way the controllers generate them, which is also what the Scalar UI and the OpenAPI document show. Routing is case-insensitive, so `GET /api/tickets` works too.

## Tests

```bash
dotnet test
```

218 tests: 125 on the domain model (invariants, the status transitions, the edit rules, the comment rules, history and users) and 93 on the application layer (the command handlers, the access rules, the query handlers for tickets, categories and users, login, the notification service, and five that need a real SQL Server). The handler tests run against the real EF model on the in-memory provider.

Those five SQL Server tests cover what the in-memory provider cannot prove: a `LIKE` search and its collation, a paged count, a correlated subquery in the history projection and an `ORDER BY`. They skip themselves when no server is configured, so a plain `dotnet test` still works on a machine without one. To run them:

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=HelpDesk_Test_Passw0rd" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest
export HELPDESK_TEST_SQL="Server=localhost,1433;Database=master;User Id=sa;Password=HelpDesk_Test_Passw0rd;TrustServerCertificate=True"
dotnet test
```

Each one creates its own database and drops it afterwards. The CI job starts the same container as a service, so the pipeline runs all of them.

## Roadmap

- Optimistic concurrency on tickets: two agents editing the same ticket today both win, and the second write overwrites the first.
- Registration abuse on a public demo: anyone can create a customer account, and nothing limits it.
- Integration tests through `WebApplicationFactory` that drive the HTTP surface end to end.
- Refresh tokens and a revoke endpoint.
- Rate limiting on the auth endpoints.

## License

MIT - see [LICENSE](LICENSE).
