# HelpDesk API

A REST backend for an internal help desk, built with ASP.NET Core 10, EF Core and CQRS. Customers open tickets, agents pick them up, every change is written to the ticket history, and the people involved get a push notification when something moves.

[![build](https://github.com/davinci70/HelpDeskSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/davinci70/HelpDeskSystem/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![license](https://img.shields.io/badge/license-MIT-blue)

## Live demo

Running on MonsterASP.NET: **https://helpdesksystem.runasp.net**, with the Scalar UI at [/scalar/v1](https://helpdesksystem.runasp.net/scalar/v1).

Sign in with any seeded account, password `Passw0rd!`:

| Account | Email | What it sees |
|---|---|---|
| Admin | admin@helpdesk.demo | every ticket |
| Agent | agent@helpdesk.demo | tickets assigned to them |
| Customer | customer@helpdesk.demo | tickets they created |

The demo sits on a free tier that stops after 3 hours without traffic and wakes on the next request, so the first load after a quiet spell can take 20-30 seconds.

## What it does

- **Accounts** - registration and login with JWT bearer tokens. Passwords are hashed with ASP.NET Core Identity's hasher, and the token carries the user id, name, email and role.
- **Tickets** - create, update, assign, start, resolve, close and reopen. The status lifecycle is explicit (`Open → InProgress → Resolved → Closed`, plus reopen), and an illegal transition is refused with a typed error instead of a silent write.
- **Visibility** - a customer sees only the tickets they created, an agent only the ones assigned to them, an admin everything. That rule lives in one place in the query handler.
- **Comments** - per ticket, with an internal flag, edit and soft delete. A comment cannot be added to, or edited on, a closed ticket.
- **History** - every transition and comment event is recorded as a `TicketHistory` row, so a ticket can be read as a timeline.
- **Notifications** - Firebase push to the devices a user registered. If no Google credentials are present the API still starts and simply skips notifications.
- **Listing** - filtering by status, priority and category, free-text search, whitelisted sorting, and pagination clamped to 100 per page.

## Architecture

```
HTTP → Controller → MediatR handler → ApplicationDbContext (EF Core) → SQL Server or PostgreSQL
                          ↘ Result / Error → RFC 7807 problem response
                          ↘ Domain events → notification handlers → Firebase
```

The Scalar UI, generated from the OpenAPI document at runtime:

![Scalar UI showing the HelpDesk API endpoints](docs/scalar-ui.png)

| Layer | Location | Responsibility |
|---|---|---|
| API | `src/HelpDesk.API/` | Controllers, request contracts, auth wiring, exception handling |
| Application | `src/HelpDesk.Application/` | Commands, queries, validators, `Result`/`Error`, domain event handlers |
| Domain | `src/HelpDesk.Domain/` | Entities, aggregates, enums, domain events, invariants |
| Infrastructure | `src/HelpDesk.Infrastructure/` | EF Core context, configurations, migrations, JWT, password hashing, Firebase |
| Tests | `tests/` | Domain unit tests and handler tests |

**Conventions worth knowing**

- Handlers never throw for expected failures. They return `Result.Failure(TicketErrors.TicketNotFound)`, and `ToProblem()` turns that into a problem response with the right status code. Unexpected exceptions are caught once by `GlobalExceptionHandler` and returned as a 500.
- `Ticket` is an aggregate root: private setters, invariants checked in the constructor, comments only reachable through the aggregate, and domain events raised on every transition.
- Domain events are dispatched inside the same transaction as the write, in `ApplicationDbContext.SaveChangesAsync`, so a notification cannot fire for a change that rolled back.
- Every command is validated by a FluentValidation pipeline behavior before the handler runs.

## Tech stack

| | |
|---|---|
| Runtime | .NET 10, ASP.NET Core |
| Data | EF Core 10 on SQL Server (default) or PostgreSQL, code-first migrations |
| Application | MediatR (CQRS), FluentValidation, Mapster |
| Identity | JWT bearer, ASP.NET Core Identity password hasher |
| Notifications | Firebase Admin SDK (optional) |
| Logging | Serilog (console and rolling file) |
| Docs | Microsoft OpenAPI plus a Scalar UI in development |
| Tests | xUnit, Moq, FluentAssertions, EF Core InMemory |

## Getting started

**Prerequisites:** the .NET 10 SDK and a SQL Server instance (LocalDB is enough on Windows), or Docker.

```bash
git clone https://github.com/davinci70/HelpDeskSystem.git
cd HelpDeskSystem
```

The signing key is not in the repository. Supply it with user-secrets:

```bash
dotnet user-secrets init --project src/HelpDesk.API
dotnet user-secrets set "Jwt:SecretKey" "<random string, at least 32 characters>" --project src/HelpDesk.API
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

### Run everything with Docker

```bash
cp .env.example .env      # then edit the two values
docker compose up --build
```

The API listens on <http://localhost:8080> and SQL Server on 1433. The compose file has no Firebase credentials, so push notifications are off inside the container.

### Demo data

A fresh database has no categories and no admin account, and promoting a user by hand is no way to look at the API. Turn on `Database:SeedDemoData` and an empty database is filled on startup with three users, three categories and three tickets (one open, one in progress with a comment, one resolved):

```bash
dotnet user-secrets set "Database:SeedDemoData" "true" --project src/HelpDesk.API
dotnet run --project src/HelpDesk.API
```

| Role | Email | Password |
|---|---|---|
| Admin | `admin@helpdesk.demo` | `Passw0rd!` |
| Agent | `agent@helpdesk.demo` | `Passw0rd!` |
| Customer | `customer@helpdesk.demo` | `Passw0rd!` |

The seed is off by default, and it skips itself when the `Users` table already has rows, so it cannot write into a database that holds real accounts. These are demo credentials for a throwaway database, not something to reuse.

### Running on PostgreSQL

`Database:Provider` picks the provider at startup and defaults to `SqlServer`, so the setup above is unchanged. Set it to `Postgres` and the API uses the second migration set in `src/HelpDesk.Infrastructure/Persistence/PostgresMigrations` instead:

```bash
dotnet user-secrets set "Database:Provider" "Postgres" --project src/HelpDesk.API
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=helpdesk;Username=postgres;Password=..." --project src/HelpDesk.API
dotnet ef database update --context PostgresApplicationDbContext --project src/HelpDesk.Infrastructure --startup-project src/HelpDesk.API
```

A `postgres://user:password@host/database` URL works as well, which is the form managed hosts hand out. `Database:MigrateOnStartup=true` applies the migrations on boot instead of running `dotnet ef database update` by hand.

### Roles

Registration creates a `Customer`. To try the agent and admin flows, either sign in with the seeded accounts above or promote a user after registering:

```sql
-- 2 = Agent, 3 = Admin
UPDATE Users SET Role = 3 WHERE Email = 'you@example.com';
```

## Deploy to Render

`render.yaml` is a Render blueprint. It creates a free PostgreSQL database and a Docker web service, points the API at Postgres, generates the JWT signing key, and applies the migrations and the demo seed on the first boot. The only thing it needs from you is a Render account.

1. Create an account at [render.com](https://render.com) and connect GitHub when it asks.
2. **New +** → **Blueprint**, choose the `HelpDeskSystem` repository, and accept the branch and the detected `render.yaml`.
3. Press **Apply**. Render creates `helpdesk-db` and `helpdesk-api` and starts the first build.
4. When the deploy is live, open `https://<service-name>.onrender.com/scalar/v1` for the Scalar UI and `/health` for the health check. Sign in with the demo accounts above.

What the blueprint sets:

| Key | Value | Why |
|---|---|---|
| `Database__Provider` | `Postgres` | The API switches from SQL Server to PostgreSQL |
| `ConnectionStrings__DefaultConnection` | from `helpdesk-db` | Render injects the database URL |
| `Database__MigrateOnStartup` | `true` | The PostgreSQL migrations are applied on boot |
| `Database__SeedDemoData` | `true` | Demo accounts and tickets on a fresh database |
| `Api__ExposeApiDocs` | `true` | Scalar UI outside development |
| `Jwt__SecretKey` | generated by Render | No signing key in the repository |

Free-plan caveats: the web service sleeps after 15 minutes of idle time, so the next request takes about a minute, and a free database is deleted after 30 days unless the plan is upgraded.

## API overview

| Area | Routes | Access |
|---|---|---|
| Auth | `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/auth/me` | Anonymous, `me` requires a token |
| Tickets | `GET /api/tickets`, `GET /api/tickets/{id}`, `POST /api/tickets`, `PUT /api/tickets/{id}` | Any signed-in user, scoped by role |
| Ticket workflow | `POST /api/tickets/{id}/assign`, `/startProgress`, `/resolve`, `/close`, `/reopen` | Agent or Admin |
| Comments | `GET` and `POST /api/tickets/{id}/comments`, `PATCH` and `DELETE /api/tickets/{ticketId}/comments/{commentId}` | Any signed-in user |
| Categories | `POST /api/categories`, `DELETE /api/categories/{id}` | Admin |
| Devices | `POST /api/notificationdevices` | Any signed-in user |
| Health | `GET /health` | Anonymous |

## Tests

```bash
dotnet test
```

93 tests: 65 on the domain model (invariants, transitions, comment rules, history), 21 on the command handlers (not found, wrong status, wrong assignee, happy paths), and 7 on the provider switch and the PostgreSQL connection-string handling. The handler tests run against the real EF model on the in-memory provider.

## Roadmap

- Integration tests through `WebApplicationFactory` against a real SQL Server container.
- Refresh tokens and a revoke endpoint.
- Rate limiting on the auth endpoints.

## License

MIT - see [LICENSE](LICENSE).
