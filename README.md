# MPFT Clinic Space

MPFT Clinic Space is an app to support staff in requesting clinical areas, and admin staff in processing those requests.

This is still in development, to use a React frontend.

This repository holds the back-end API (ASP.NET Core, .NET 10) and its tests. The database is SQL Server, run locally in Docker.

## Contents

- [Architecture](#architecture)
- [Prerequisites](#prerequisites)
- [Getting started](#getting-started)
- [Running the database with Docker](#running-the-database-with-docker)
- [API documentation with Scalar](#api-documentation-with-scalar)
- [Authentication](#authentication)
- [Testing](#testing)
- [Project structure](#project-structure)
- [AI Usage](#ai-usage)

## Architecture

```
 Browser / front end            ASP.NET Core API (src/ClinicSpace.Api)             SQL Server 2022
 (http://localhost:5173)                                                           (Docker container)
┌───────────────────┐   HTTP   ┌───────────────────────────────────────────┐  EF Core ┌──────────────┐
│ sends the session │ ───────► │ Controllers ─► Services ─► DbContext      │ ───────► │ Regions      │
│ cookie with every │ ◄─────── │  (Auth, Regions)  (Auth, Token)           │ ◄─────── │ Sites        │
│ request           │   JSON   │  JWT read from HttpOnly cookie            │          │ Buildings    │
└───────────────────┘          └───────────────────────────────────────────┘          │ Users, Roles │
                                                                                      │ Requests ... │
                                                                                      └──────────────┘
```

| Layer | Folder | Responsibility |
|-------|--------|----------------|
| Controllers | `Controllers/` | HTTP endpoints. They map requests to services and return DTOs. |
| Contracts | `Contracts/` | Request and response DTOs. Entities are never returned directly. |
| Auth | `Auth/` | Password check, JWT creation (`TokenService`, `AuthService`), session cookie handling. |
| Domain | `Domain/` | Entities and enums (`Region`, `Site`, `Building`, `User`, `Role`, `ClinicalSpaceRequest`, `RequestStatus`). |
| Data | `Data/` | EF Core `ClinicSpaceDbContext`, one `IEntityTypeConfiguration` per entity, and migrations. |

Key design decisions:

- **Cookie-only JWT.** The login endpoint puts the token in an `HttpOnly` cookie and never in the response body, so front-end JavaScript cannot read it. The JWT middleware accepts the token only from that cookie; an `Authorization` header is ignored.
- **Location hierarchy.** Region → Site → Building, stored as three normalised tables.
- **Roles.** `Admin` and `Requester`. Request statuses are `Submitted`, `Accepted` and `Rejected`.
- **Dependency injection for the database.** Tests replace the SQL Server `DbContext` with an in-memory one without changing application code.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or any Docker engine with Compose)

The `dotnet-ef` tool is pinned in `.config/dotnet-tools.json`. Install it with:

```bash
dotnet tool restore
```

## Getting started

1. **Create your `.env` file** and change the values if you wish:

   ```bash
   cp .env.example .env
   ```

   | Variable | Used for |
   |----------|----------|
   | `MSSQL_SA_PASSWORD` | Password for the SQL Server `sa` account in Docker. |
   | `APP_DB_PASSWORD` | Reserved for an application database login. |
   | `JWT_KEY` | Key used to sign session tokens (32 or more characters). |

   The values in `.env.example` are demo values for your own machine only. Change them before running anywhere other people can reach.

2. **Start the database** (see [below](#running-the-database-with-docker)).

3. **Give the API its secrets.** The API reads `ConnectionStrings:Default` and `Jwt:Key` from configuration. For local development, use .NET user secrets:

   ```bash
   cd src/ClinicSpace.Api
   dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=ClinicSpace;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True"
   dotnet user-secrets set "Jwt:Key" "<same value as JWT_KEY>"
   ```

   The API refuses to start if the connection string is missing.

4. **Create the tables** by applying the EF Core migrations:

   ```bash
   dotnet ef database update --project src/ClinicSpace.Api
   ```

5. **Load the seed data** (regions, sites, buildings and users from the exercise spreadsheet). The script is idempotent, so running it twice is safe. Run it after the migrations:

   ```bash
   docker compose exec -T db /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa \
     -P "$MSSQL_SA_PASSWORD" -d ClinicSpace < db/seed.sql
   ```

   Passwords in the seed are stored as bcrypt hashes. The plaintext values are not kept in this repository. They come from `db/Practical Exercise Data - Applications Developer B6.xlsx`.

6. **Run the API:**

   ```bash
   dotnet run --project src/ClinicSpace.Api --launch-profile http
   ```

   The API listens on `http://localhost:5027`. The `https` profile also serves `https://localhost:7070`.

## Running the database with Docker

[docker-compose.yml](docker-compose.yml) defines one service, `db`, running SQL Server 2022 (Developer edition).

| Setting | Value |
|---------|-------|
| Image | `mcr.microsoft.com/mssql/server:2022-latest` (`linux/amd64`, so it runs under emulation on Apple Silicon) |
| Port | `127.0.0.1:1433` (change with `DB_PORT` in `.env`). Bound to localhost only. |
| Data | Named volume `clinicspace-data`, so data survives restarts. |
| Health check | Runs `SELECT 1` through `sqlcmd` every 10 seconds. |

Docker Compose refuses to start unless `MSSQL_SA_PASSWORD` is set, so create `.env` first.

Common commands:

```bash
docker compose up -d          # start the database in the background
docker compose ps             # check status; wait for "healthy" (first start can take about 30 seconds)
docker compose logs -f db     # follow the logs
docker compose stop           # stop, keep the data
docker compose down           # remove the container, keep the data
docker compose down -v        # remove the container AND delete all data (a full reset)
```

SQL Server password policy: at least 8 characters, with 3 of 4 character types (upper, lower, digit, symbol). Avoid single quotes and semicolons.

## API documentation with Scalar

In the Development environment the API serves interactive documentation using [Scalar](https://github.com/scalar/scalar), built on the .NET OpenAPI document.

| What | URL |
|------|-----|
| Scalar UI | http://localhost:5027/scalar/v1 |
| OpenAPI JSON | http://localhost:5027/openapi/v1.json |

Both are mapped in `Program.cs` only when `app.Environment.IsDevelopment()` is true, so they are not exposed in production.

```csharp
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
```

### Trying the endpoints in Scalar

1. Start the database and the API.
2. Open the Scalar UI and run `POST /api/auth/login` with the email and password of a seeded user.
3. The response sets the `HttpOnly` session cookie in your browser. Scalar is served from the same origin as the API, so the browser sends the cookie on later requests.
4. Run `GET /api/auth/me` or `GET /api/regions`. Both need a signed-in user.

If you get a `401`, log in again (the token lasts 60 minutes by default) and check that the login response had a `Set-Cookie` header.

### Using curl instead

```bash
# log in and save the cookie
curl -i -c cookies.txt -X POST http://localhost:5027/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"<seeded email>","password":"<password>"}'

curl -b cookies.txt http://localhost:5027/api/auth/me
curl -b cookies.txt http://localhost:5027/api/regions
curl -b cookies.txt -c cookies.txt -X POST http://localhost:5027/api/auth/logout
```

## Authentication

| Method | Route | Access | Purpose |
|--------|-------|--------|---------|
| POST | `/api/auth/login` | Anonymous | Checks credentials, sets the session cookie, returns who you are. |
| POST | `/api/auth/logout` | Anonymous | Clears the session cookie. A browser cannot clear an `HttpOnly` cookie itself. |
| GET | `/api/auth/me` | Signed in | Returns the current session. The front end calls this to restore a session after a page refresh. |
| GET | `/api/regions` | Signed in | Lists regions. |

- A failed login returns the same `401` message for an unknown email, a wrong password and a disabled account.
- The cookie is marked `Secure` outside Development.
- Token settings (`Issuer`, `Audience`, `ExpiryMinutes`) are in `appsettings.json` under `Jwt`. The signing key is never committed.

## Testing

```bash
dotnet test
```

Tests live in `tests/ClinicSpace.Api.Tests`. `ApiFactory` starts the real API in-process using `WebApplicationFactory`, swaps SQL Server for an EF Core in-memory database and seeds test users. You do not need Docker to run the tests.

Run a subset with a filter:

```bash
dotnet test --filter "FullyQualifiedName~Auth"
```

## Project structure

```
.
├── ClinicSpace.sln
├── docker-compose.yml          SQL Server for local development
├── .env.example                template for .env
├── db/
│   ├── seed.sql                idempotent seed data
│   └── Practical Exercise Data - Applications Developer B6.xlsx
├── src/ClinicSpace.Api/
│   ├── Auth/                   token, auth service, session cookie
│   ├── Contracts/              DTOs
│   ├── Controllers/            AuthController, RegionsController
│   ├── Data/                   DbContext and entity configurations
│   ├── Domain/                 entities and enums
│   ├── Migrations/             EF Core migrations
│   └── Program.cs              service and pipeline setup
└── tests/ClinicSpace.Api.Tests/
    ├── ApiFactory.cs
    ├── AuthEndpointTests.cs
    └── RegionsEndpointTests.cs
```

## AI Usage

This project was developed with the help of two AI coding assistants, working alongside the developer:

- [Claude Code](https://claude.com/claude-code), Anthropic's AI coding assistant.
- [GitHub Copilot](https://github.com/features/copilot), used in the editor.

- **What AI was used for:** scaffolding and writing code (controllers, services, EF Core configuration, DTOs), writing tests, and drafting documentation such as this README.
- **Human oversight:** all AI-generated changes were reviewed by the developer before being committed. Design decisions, requirements and the final code remain the developer's responsibility.
- **Attribution:** commits written with Claude carry a `Co-Authored-By` trailer naming Claude. Copilot suggestions made in the editor are not tagged in commits.
- **Secrets and data:** no real credentials or patient data are shared with the AI tool. The values in `.env.example` and the seed data are demo values only.

## Licence

See [LICENSE](LICENSE).
