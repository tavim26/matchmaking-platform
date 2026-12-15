# Matchmaking Platform

A full-stack competitive matchmaking system. Players queue for 1v1 or 5v5 matches, get matched by rating, play, report the score and gain or lose Elo rating. It includes seasonal leaderboards, player reports and a moderation workflow with progressive sanctions.

The backend is an ASP.NET Core API with real-time events over SignalR. The frontend is an Angular app that uses every feature of the API.


## Features

**Players**

- Registration, login and JWT authentication
- Matchmaking queue with a rating window that widens the longer a player waits
- Match acceptance with a timeout, penalties for declining and automatic requeue
- Score reporting, with automatic completion when both teams agree
- Elo rating updates with a rating history chart on each profile
- Seasonal and all-time leaderboards with search
- Player reports with a daily limit
- Real-time notifications: match found, match started, match cancelled, sanctions

**Moderators**

- Resolve score disputes when the two teams report different results
- Review cases opened by several reports and apply a warning, suspension, ban or no sanction

**Admins**

- Create seasons and promote players to moderator

## Tech stack

| Part | Technologies |
| --- | --- |
| Backend | ASP.NET Core (.NET 11), Clean Architecture, EF Core, PostgreSQL, Redis, SignalR, Identity with JWT, Serilog, xUnit |
| Frontend | Angular 22 (standalone components, signals), Angular Material, RxJS, SignalR client, Chart.js |
| Infrastructure | Docker Compose, nginx, GitHub Actions |

## How the matchmaking works

1. A player joins the queue. A Lua script checks queue, match and penalty state atomically in Redis.
2. A background worker looks for players whose ratings fit inside a window of `100 + 10 x seconds waited` (capped at 1000). For 5v5 it splits ten players into two balanced teams.
3. Players are locked into the match all-or-nothing and receive `MatchFound` over SignalR.
4. When everyone accepts, the match starts. Declining or ignoring it cancels the match and penalizes the offenders.
5. Each team's reporter submits the score. Equal reports complete the match and apply Elo in one database transaction. Different reports open a dispute for a moderator.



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
frontend/
  src/app/
    pages/                       one component per screen
    components/                  dialogs and reusable parts
    services/                    API calls, session, SignalR
    guards/ interceptors/        route protection, auth token, error messages
```

## Getting started

### Run everything with Docker

Create a `.env` file in the repository root (it is git-ignored):

```
JWT_KEY=a-random-string-of-at-least-32-characters
ADMIN_PASSWORD=choose-a-password
```


```
docker compose --profile full up --build -d
```

| Service | URL |
| --- | --- |
| Frontend | http://localhost:4200 |
| API and Swagger | http://localhost:8080/swagger |


### Run for development

1. Start PostgreSQL and Redis:

   ```
   docker compose up -d
   ```

2. Configure and start the API:

   ```
   dotnet user-secrets set "Jwt:Key" "a-random-string-of-at-least-32-characters" --project backend/src/Matchmaking.Api
   dotnet user-secrets set "Seed:AdminEmail" "admin@matchmaking.local" --project backend/src/Matchmaking.Api
   dotnet user-secrets set "Seed:AdminPassword" "<your password>" --project backend/src/Matchmaking.Api
   dotnet ef database update --project backend/src/Matchmaking.Infrastructure --startup-project backend/src/Matchmaking.Api
   dotnet run --project backend/src/Matchmaking.Api
   ```


3. Start the frontend:

   ```
   cd frontend
   npm install
   ng serve
   ```

   Open `http://localhost:4200`.

## Trying it out

Log in with the admin account from the configuration to create a season and promote a moderator. To play a match you need two player accounts. Register them in two different browsers (or one normal and one private window), join the queue with both and accept the match.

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

Options: `--players`, `--mode` (`OneVsOne` or `FiveVsFive`), `--seconds`, `--url`, `--pause` 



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

SignalR hub: `/hubs/matchmaking` (JWT passed as the `access_token` query parameter). Events: `MatchFound`, `MatchStarted`, `MatchCancelled`, `MatchCompleted`, `MatchDisputed`, `SanctionReceived`.
