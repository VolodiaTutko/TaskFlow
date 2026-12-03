# TaskFlow

TaskFlow is a team task management platform
built with ASP.NET Core.

## Planned Features

- Authentication and role-based access control
- Workspaces and projects
- Kanban task management
- Real-time collaboration using SignalR
- Smart task dependencies
- Automation Rules Engine
- Task history and version restoration

## Tech Stack

**Backend:** ASP.NET Core, C#, EF Core, PostgreSQL

**Architecture:** Modular Monolith, Clean Architecture

**Frontend:** React, TypeScript

**Infrastructure:** Docker, Hangfire, SignalR

**Testing:** xUnit, Testcontainers

## Project Status

Under active development.

## Getting Started

### Prerequisites

- .NET 10 SDK
- Docker Desktop

### 1. Start PostgreSQL

```bash
copy .env.example .env
```

Open `.env` and set `POSTGRES_PASSWORD`, then:

```bash
docker compose up -d
```

PostgreSQL is available on `localhost:5433`.

### 2. Configure the connection string (User Secrets)

The password is never stored in Git. Set the full connection string locally:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5433;Database=taskflow_db;Username=taskflow_user;Password=<POSTGRES_PASSWORD>" --project src/TaskFlow.Api
```
In Production, pass it via the `ConnectionStrings__DefaultConnection` environment variable.

-------------------------------------------------------------------------------------------------------------------------------------
Set a signing key for JWT access tokens (at least 32 bytes, keep it secret):

```bash
dotnet user-secrets set "Jwt:SigningKey" "<random string, 32+ bytes>" --project src/TaskFlow.Api
```
In Production, pass it via the `Jwt__SigningKey` environment variable.

### 3. Run the API

```bash
dotnet run --project src/TaskFlow.Api --launch-profile https
```

### 4. Run the tests

```bash
dotnet test
```

## Endpoints

| URL | Description | Environment |
|---|---|---|
| `/health` | Liveness: the API process is running | All |
| `/health/ready` | Readiness: the API can reach PostgreSQL | All |
| `/openapi/v1.json` | OpenAPI document | Development |
| `/swagger` | Swagger UI | Development |
| `POST /api/auth/register` | Register a new user | All |
| `POST /api/auth/login` | Log in, returns a JWT access token and a refresh token | All |
| `POST /api/auth/refresh` | Exchange a refresh token for a new access and refresh token (rotation) | All |
| `POST /api/auth/logout` | Revoke the given refresh token | All |
| `GET /api/auth/me` | Current user (requires `Authorization: Bearer <token>`) | All |

### Refresh tokens

- Access tokens live for `Jwt:AccessTokenMinutes` (15 by default), refresh tokens for `Jwt:RefreshTokenDays` (7 by default).
- Only a SHA-256 hash of a refresh token is stored in the database.
- Every refresh rotates the token: the old one is revoked and a new one is issued.
- Reusing an already used refresh token revokes all refresh tokens of that user.
## Architecture

See [Architecture](docs/architecture/README.md).

## License

No license has been selected yet.