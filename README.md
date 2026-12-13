# Matchmaking Platform

Backend for a competitive matchmaking system: players queue for 1v1 or 5v5 matches, get matched by rating, play, report the score and gain or lose Elo rating. Includes seasonal leaderboards, player reports and a moderation workflow with progressive sanctions.

## Tech stack

- ASP.NET Core (.NET 11), Clean Architecture: Domain, Application, Infrastructure, Api
- PostgreSQL with EF Core
- Redis for the matchmaking queue, atomic Lua scripts and match locks
- SignalR for real-time events
- ASP.NET Core Identity with JWT and roles (Player, Moderator, Admin)
- FluentValidation, Serilog, xUnit
- Docker Compose, GitHub Actions

## Features

- Registration, login, JWT authentication and roles
- Matchmaking queue with a rating window that widens the longer a player waits
- Match acceptance with timeout, penalties for declining and automatic requeue
- Score reporting by team reporters, automatic completion when reports agree, moderator resolution when they differ
- Elo rating updates with a full rating history
- Seasonal leaderboards
- Player reports with a daily limit, moderation cases, warning, suspension and ban ladder
- Background workers: matchmaking cycle, acceptance expiry, report deadline, startup reconciliation of Redis locks
- Real-time events: `MatchFound`, `MatchStarted`, `MatchCancelled`, `MatchCompleted`, `MatchDisputed`, `SanctionReceived`

## How it works

1. A player joins the queue. A Lua script checks queue, match and penalty state atomically.
2. A background worker looks for players whose ratings fit inside a window of `100 + 10 x seconds waited` (capped at 1000). For 5v5 it splits ten players into two balanced teams.
3. Players are locked into the match all-or-nothing in Redis and receive `MatchFound` over SignalR.
4. When everyone accepts, the match starts. Declining or ignoring it cancels the match and penalizes the offenders.
5. Each team's reporter submits the score. Equal reports complete the match and apply Elo in one database transaction. Different reports open a dispute for a moderator.

State transitions use conditional updates on the match status, so concurrent requests cannot apply the same transition twice.

## Project structure

```
backend/
  src/
    Matchmaking.Domain/          entities and enums
    Matchmaking.Application/     services, DTOs, validators, interfaces
    Matchmaking.Infrastructure/  EF Core, Identity, Redis queue, migrations
    Matchmaking.Api/             controllers, SignalR hub, background workers
  tests/Matchmaking.UnitTests/   xUnit tests
  tools/Matchmaking.Simulator/   load simulator
```

## Run with Docker

Create a `.env` file in the repository root (it is git-ignored):

```
JWT_KEY=a-random-string-of-at-least-32-characters
```

Optional variables: `ADMIN_USERNAME`, `ADMIN_EMAIL`, `ADMIN_PASSWORD`. The defaults are `admin`, `admin@matchmaking.local` and `Admin123456*`.

Then start everything:

```
docker compose --profile full up --build -d
```

Swagger is available at `http://localhost:8080/swagger`. Migrations are applied automatically at startup.

## Run locally

Start PostgreSQL and Redis:

```
docker compose up -d
```

Set the secrets once:

```
dotnet user-secrets set "Jwt:Key" "a-random-string-of-at-least-32-characters" --project backend/src/Matchmaking.Api
dotnet user-secrets set "Seed:AdminEmail" "admin@matchmaking.local" --project backend/src/Matchmaking.Api
dotnet user-secrets set "Seed:AdminPassword" "<your password>" --project backend/src/Matchmaking.Api
```

Apply migrations and run:

```
dotnet ef database update --project backend/src/Matchmaking.Infrastructure --startup-project backend/src/Matchmaking.Api
dotnet run --project backend/src/Matchmaking.Api
```

Swagger is available at `http://localhost:5205/swagger`.

## Tests

```
dotnet test backend/Matchmaking.slnx
```

The unit tests cover the match finder, Elo calculation, season ranking and the sanction ladder. GitHub Actions builds the solution and runs the tests on every pull request and push to `main`.

## Load simulator

The simulator registers players, connects them to the SignalR hub and plays full matches: queue, accept, report.

```
dotnet run --project backend/tools/Matchmaking.Simulator -- --players 20 --mode OneVsOne --seconds 60
```

Options: `--players`, `--mode` (`OneVsOne` or `FiveVsFive`), `--seconds`, `--url`, `--pause` (stops after registration so ratings can be spread with SQL).

Result of one run with 20 players in 1v1: 117 matches completed in about 75 seconds, no cancellations or disputes, average wait 1.8 s, p95 2.9 s.

## API overview

| Area | Endpoints |
| --- | --- |
| Auth | `POST /api/auth/register`, `POST /api/auth/login`, `GET /api/auth/me` |
| Queue | `POST /api/queue/join`, `POST /api/queue/leave`, `GET /api/queue/status` |
| Matches | `GET /api/matches/current`, `POST /api/matches/{id}/accept`, `/decline`, `/report` |
| Players | `GET /api/players/{username}`, `/rating-history`, `/matches`, `GET /api/players/leaderboard` |
| Seasons | `GET /api/seasons`, `GET /api/seasons/{id}/leaderboard`, `POST /api/seasons` |
| Reports | `POST /api/reports`, `GET /api/reports/mine` |
| Moderation | `GET /api/moderation/disputes`, `POST /api/moderation/disputes/{matchId}/resolve`, `GET /api/moderation/cases`, `GET /api/moderation/cases/{id}`, `POST /api/moderation/cases/{id}/resolve` |
| Admin | `POST /api/admin/players/{username}/moderator` |

SignalR hub: `/hubs/matchmaking` (JWT passed as the `access_token` query parameter).
