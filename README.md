# HeistLog

A real-time companion web app for tabletop RPG sessions. The GM runs a game, and players (and anyone with a share link) follow along live as clocks tick, people and places get revealed, and character and crew sheets update.

## Features

- **Games, invites and roles**: the GM creates a game and invites players with join links. Observers can watch through a read-only share link without logging in.
- **Clocks**: segmented SVG progress wheels the GM controls and players see update in real time. Clocks can be hidden from players, temporary, or linked to entities.
- **People & Places**: entities with notes, images and linked clocks
- **Character & crew sheets**: a generic sheet system driven by **YAML templates**, with a schema parser and validator, so new game systems can be added without code changes
- **Real-time sync**: every change is broadcast over a **SignalR** hub to players and observers
- **Sign-in with Google or Discord** (OAuth) via ASP.NET Core Identity

## Tech stack

**Backend**: ASP.NET Core (.NET 9), Entity Framework Core + PostgreSQL, SignalR, ASP.NET Core Identity with Google/Discord OAuth, YamlDotNet, Swagger

**Frontend**: React + TypeScript, Vite, React Router, TanStack Query, `@microsoft/signalr`, Tailwind CSS

**Testing**: xUnit integration tests with `WebApplicationFactory`, **Testcontainers** (real PostgreSQL) and FluentAssertions, covering auth, games, invites, clocks, observers, people, places and the sheet schema system

**Infrastructure**: Docker Compose (Postgres + API + nginx-served frontend)

## Architecture

```
backend/
  HeistLog.Api/             controllers, SignalR GameHub, startup
  HeistLog.Application/     DTOs (records), service interfaces, sheet schema
  HeistLog.Infrastructure/  EF Core entities + migrations, identity/OAuth, services
  HeistLog.Tests/           xUnit integration tests
frontend/
  src/pages/                dashboard, game, crew, sheet, join, observe
  src/components/           clocks, entity cards, sheet field renderers
docs/superpowers/           design specs and implementation plans for each feature
```

Every feature started from a written design spec (goal, scope, out-of-scope, API and UI decisions) before implementation. Those specs are in [`docs/superpowers/specs`](docs/superpowers/specs).

## Running locally

```bash
# OAuth credentials (optional for local dev)
export GOOGLE_CLIENT_ID=... GOOGLE_CLIENT_SECRET=...
export DISCORD_CLIENT_ID=... DISCORD_CLIENT_SECRET=...

docker compose up --build
```

- API: http://localhost:8080 (Swagger at `/swagger`)
- Run tests: `cd backend && dotnet test` (Docker must be running for Testcontainers)

### Pictures (object storage)

Pictures are stored in S3-compatible object storage: Cloudflare R2 in production, and
[MinIO](https://min.io) locally (`docker compose` starts it with a public-read bucket `heistlog-images`).
MinIO's console is at http://localhost:9001 (user `heistlog`, password `heistlog_dev_secret`).

When running the API outside Docker (`dotnet run`), start the dependencies with
`docker compose up -d postgres minio` and add this to `backend/HeistLog.Api/appsettings.Development.json`:

```json
"Storage": {
  "S3": {
    "ServiceUrl": "http://localhost:9000",
    "Bucket": "heistlog-images",
    "AccessKey": "heistlog",
    "SecretKey": "heistlog_dev_secret",
    "PublicBaseUrl": "http://localhost:9000/heistlog-images",
    "Region": "us-east-1"
  }
}
```

In production set the same values as environment variables (`Storage__S3__ServiceUrl`, …) pointing at R2.
