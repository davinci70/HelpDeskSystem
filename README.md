# HelpDesk API

A REST backend for an internal help desk, built with ASP.NET Core 10, EF Core and CQRS. Customers open tickets, agents pick them up, every change is written to the ticket history, and the people involved get a push notification when something moves.

[![build](https://github.com/davinci70/HelpDeskSystem/actions/workflows/ci.yml/badge.svg)](https://github.com/davinci70/HelpDeskSystem/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![license](https://img.shields.io/badge/license-MIT-blue)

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
HTTP → Controller → MediatR handler → ApplicationDbContext (EF Core) → SQL Server
                          ↘ Result / Error → RFC 7807 problem response
                          ↘ Domain events → notification handlers → Firebase
```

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
| Data | EF Core 10, SQL Server, code-first migrations |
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

### Roles

Registration creates a `Customer`. To try the agent and admin flows, promote a user after registering:

```sql
-- 2 = Agent, 3 = Admin
UPDATE Users SET Role = 3 WHERE Email = 'you@example.com';
```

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

86 tests: 65 on the domain model (invariants, transitions, comment rules, history) and 21 on the command handlers (not found, wrong status, wrong assignee, happy paths). The handler tests run against the real EF model on the in-memory provider.

## Roadmap

- Integration tests through `WebApplicationFactory` against a real SQL Server container.
- Refresh tokens and a revoke endpoint.
- Rate limiting on the auth endpoints.
- Seed data so a fresh database has a category and an admin account.

## License

MIT - see [LICENSE](LICENSE).
