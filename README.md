# MPFT Clinic Space

MPFT Clinic Space is an app to support staff in requesting clinical areas, and admin staff in processing those requests.

This repository holds the back-end API (ASP.NET Core, .NET 10) with its tests, and a React front end in [web/](web). The database is SQL Server. The back end (database, API and a catch-all mail server) runs in Docker, so a machine needs nothing but Docker to try the API. The front end runs with Node.


## Contents

- [Architecture](#architecture)
- [Prerequisites](#prerequisites)
- [Quick start (Docker)](#quick-start-docker)
- [Running without Docker for the API](#running-without-docker-for-the-api)
- [Front end (web)](#front-end-web)
- [Docker services](#docker-services)
- [API documentation with Scalar](#api-documentation-with-scalar)
- [API endpoints](#api-endpoints)
- [Security](#security)
- [Email notifications](#email-notifications)
- [Testing](#testing)
- [Project structure](#project-structure)
- [AI Usage](#ai-usage)

## Architecture

```
 Browser / front end            ASP.NET Core API (src/ClinicSpace.Api)             SQL Server 2022
 (http://localhost:5173)                                                           (Docker container)
┌───────────────────┐   HTTP   ┌───────────────────────────────────────────┐  EF Core ┌──────────────┐
│ sends the session │ ───────► │ Controllers ─► Services ─► DbContext      │ ───────► │ Regions      │
│ cookie with every │ ◄─────── │  (Auth, Regions, Requests)                │ ◄─────── │ Sites        │
│ request           │   JSON   │  JWT read from HttpOnly cookie            │          │ Buildings    │
└───────────────────┘          └───────────────────────────────────────────┘          │ Users, Roles │
                                                                                      │ Requests ... │
                                                                                      └──────────────┘
```

| Layer | Folder | Responsibility |
|-------|--------|----------------|
| Controllers | `Controllers/` | HTTP endpoints. They map requests to services and return DTOs. |
| Contracts | `Contracts/` | Request and response DTOs. Entities are never returned directly. |
| Services | `Services/` | Request rules (create, list, decide) and the exceptions the API turns into HTTP errors. |
| Email | `Email/` | `IEmailSender` with a file sender and an SMTP sender. |
| Infrastructure | `Infrastructure/` | CSRF middleware and the global exception handler. |
| Auth | `Auth/` | Password check, JWT creation (`TokenService`, `AuthService`), session cookie handling. |
| Domain | `Domain/` | Entities and enums (`Region`, `Site`, `Building`, `User`, `Role`, `ClinicalSpaceRequest`, `RequestStatus`). |
| Data | `Data/` | EF Core `ClinicSpaceDbContext`, one `IEntityTypeConfiguration` per entity, and migrations. |

Key design decisions:

- **Cookie-only JWT.** The login endpoint puts the token in an `HttpOnly` cookie and never in the response body, so front-end JavaScript cannot read it. The JWT middleware accepts the token only from that cookie; an `Authorization` header is ignored.
- **Location hierarchy.** Region → Site → Building, stored as three normalised tables.
- **Roles.** `Admin` and `Requester`. Requesters create and view their own requests; admins list all requests and accept or reject them. Request statuses are `Submitted`, `Accepted` and `Rejected`.
- **Dependency injection for the database.** Tests replace the SQL Server `DbContext` with an in-memory one without changing application code.

## Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or any Docker engine with Compose). This is all you need for the quick start.
- [.NET 10 SDK](https://dotnet.microsoft.com/download), only if you want to run the API or tests outside Docker.
- [Node.js](https://nodejs.org/) 22 (see `web/.nvmrc`), only for the front end.

## Quick start (Docker)

1. **Create your `.env` file** (the demo values work as they are on your own machine):

   ```bash
   cp .env.example .env
   ```

   | Variable | Used for |
   |----------|----------|
   | `MSSQL_SA_PASSWORD` | Password for the SQL Server `sa` account. |
   | `APP_DB_PASSWORD` | Password for the `clinicspace_app` login the API uses. |
   | `JWT_KEY` | Key used to sign session tokens (32 or more characters). |
   | `DB_PORT`, `API_PORT` | Optional. Host ports for SQL Server (default 1433) and the API (default 8080). |

   Change the demo values before running anywhere other people can reach.

2. **Build and start everything:**

   ```bash
   docker compose up --build --wait
   ```

   This starts SQL Server, runs the one-shot `db-init` job (creates the database and app login, applies the EF Core migrations, grants rights, loads the seed data), then starts the API and Mailpit. It is safe to run again.

3. **Open it:**

   | What | URL |
   |------|-----|
   | API | http://localhost:8080 |
   | Scalar API docs | http://localhost:8080/scalar/v1 |
   | Sent emails (Mailpit) | http://localhost:8025 |

Seed data (regions, sites, buildings and users) comes from the exercise spreadsheet. Passwords are stored as bcrypt hashes. The other seeded users are listed in `db/Practical Exercise Data - Applications Developer B6.xlsx`.

**Test accounts** (demo values from the spreadsheet, for local use only):

| Role | Email | Password |
|------|-------|----------|
| Admin | `pat.jones@example.nhs.uk` | `AdminPass!23` |
| Requester | `riley.green@example.nhs.uk` | `Password123!` |

The Compose file runs the API with `ASPNETCORE_ENVIRONMENT=Development` so that Scalar is served and the login cookie works over plain `http://localhost`. This is for local demos only.

## Running without Docker for the API

To run the API from the .NET SDK with only the database in Docker:

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) and run `dotnet tool restore`.
2. Start the database and initialise it: `docker compose up -d db db-init`.
3. Give the API its secrets with user secrets:

   ```bash
   cd src/ClinicSpace.Api
   dotnet user-secrets set "ConnectionStrings:Default" "Server=localhost,1433;Database=ClinicSpace;User Id=sa;Password=<MSSQL_SA_PASSWORD>;TrustServerCertificate=True"
   dotnet user-secrets set "Jwt:Key" "<same value as JWT_KEY>"
   ```

   The API refuses to start if the connection string or key is missing.
4. Run it:

   ```bash
   dotnet run --project src/ClinicSpace.Api --launch-profile http
   ```

   It listens on `http://localhost:5027` (the `https` profile also serves `https://localhost:7070`). Scalar is at `/scalar/v1` on that port. Emails are written to files (see [Email notifications](#email-notifications)).

New migrations: `dotnet ef migrations add <Name> --project src/ClinicSpace.Api`. `db-init` applies them on the next `docker compose up --build`.

## Front end (web)

The front end is a React 19 + TypeScript app built with Vite, using React Router. It lives in [web/](web).

1. Start the API first (see [Quick start](#quick-start-docker)); it must be on `http://localhost:8080`.
2. Then:

   ```bash
   cd web
   npm install
   npm run dev
   ```

3. Open http://localhost:5173 and sign in with a seeded user.

> **Use `localhost` consistently.** The session cookie is per host name, so signing in on `localhost` does not sign you in on `127.0.0.1`. The API's allowed origin is also `http://localhost:5173`, so open the app on `localhost`, not `127.0.0.1`.

| Script | Purpose |
|--------|---------|
| `npm run dev` | Dev server on port 5173 (fails if the port is taken, because the API only allows that origin). |
| `npm run build` | Type-check and build for production. |
| `npm run lint` | Run ESLint. |
| `npm run preview` | Serve the production build locally. |

How it works:

- **Same origin.** The Vite dev server proxies `/api` to `http://localhost:8080`, so the page and the API share one origin. The `HttpOnly`, `SameSite=Strict` session cookie then works with no CORS setup.
- **One API client.** `src/api.ts` wraps `fetch`, sends `X-Requested-With: ClinicSpace` on every call (needed for [CSRF protection](#security)) and turns error responses into an `ApiError`.
- **Auth.** `AuthProvider` restores the session with `GET /api/auth/me` on page load. `RequireRole` guards routes: `/requests` for Requesters and `/admin` for Admins. `/` redirects each person to their own area.

## Docker services

[docker-compose.yml](docker-compose.yml) defines:

| Service | Purpose |
|---------|---------|
| `db` | SQL Server 2022 Developer (`linux/amd64`, emulated on Apple Silicon). Bound to `127.0.0.1:1433`. Data in the named volume `clinicspace-data`. Health check runs `SELECT 1` through `sqlcmd`. |
| `db-init` | One-shot job built from `db/Dockerfile`. Runs `db/scripts/` (create database, login, migrations, grants) and `db/seed.sql`, then exits. |
| `mailpit` | Catches every email the API sends. Nothing is delivered outside. UI on `127.0.0.1:8025`. |
| `api` | The API, built from `src/ClinicSpace.Api/Dockerfile`. Bound to `127.0.0.1:8080`. |
| `api-tests` | The test suite in a container (profile `test`). |

```bash
docker compose up --build --wait   # start everything
docker compose ps                  # check status
docker compose logs -f api         # follow the API logs
docker compose stop                # stop, keep the data
docker compose down                # remove containers, keep the data
docker compose down -v             # remove containers AND delete all data (a full reset)
```

SQL Server password policy: at least 8 characters, with 3 of 4 character types (upper, lower, digit, symbol). Avoid single quotes and semicolons.

## API documentation with Scalar

In the Development environment the API serves interactive documentation using [Scalar](https://github.com/scalar/scalar), built on the .NET OpenAPI document.

| What | URL |
|------|-----|
| Scalar UI | http://localhost:8080/scalar/v1 (Docker) or http://localhost:5027/scalar/v1 |
| OpenAPI JSON | `/openapi/v1.json` on the same host |

Both are mapped in `Program.cs` only when `app.Environment.IsDevelopment()` is true, so they are not exposed in production.

```csharp
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}
```

### Trying the endpoints in Scalar

1. Start the stack.
2. Open the Scalar UI and run `POST /api/auth/login` with the email and password of a seeded user.
3. The response sets the `HttpOnly` session cookie in your browser. Scalar is served from the same origin as the API, so the browser sends the cookie on later requests.
4. Run `GET /api/auth/me` or `GET /api/regions`. Both need a signed-in user.
5. State-changing calls also need the `X-Requested-With: ClinicSpace` header (see [Security](#security)).

If you get a `401`, log in again (the token lasts 60 minutes by default) and check that the login response had a `Set-Cookie` header.



## API endpoints

| Method | Route | Access | Purpose |
|--------|-------|--------|---------|
| POST | `/api/auth/login` | Anonymous | Checks credentials, sets the session cookie, returns who you are. |
| POST | `/api/auth/logout` | Anonymous | Clears the session cookie. A browser cannot clear an `HttpOnly` cookie itself. |
| GET | `/api/auth/me` | Signed in | Returns the current session. The front end calls this to restore a session after a page refresh. |
| GET | `/api/regions` | Signed in | Lists regions with their sites and buildings. |
| POST | `/api/requests` | Requester | Creates a clinical space request. The requester comes from the session and the status always starts as `Submitted`. |
| GET | `/api/requests/mine` | Requester | Lists the signed-in requester's own requests. |
| GET | `/api/requests/{id}` | Signed in | Request detail. |
| GET | `/api/requests` | Admin | Paged list of all requests with status filter, sort and `page` / `pageSize`. |
| POST | `/api/requests/{id}/decision` | Admin | Accepts or rejects a request (`{"decision":"Accepted"}` or `"Rejected"`). Emails the requester and the budget holder. |

- A failed login returns the same `401` message for an unknown email, a wrong password and a disabled account.
- Token settings (`Issuer`, `Audience`, `ExpiryMinutes`) are in `appsettings.json` under `Jwt`. The signing key is never committed.

## Security

- **Cookie-only JWT**, `HttpOnly`, `SameSite=Strict`, and `Secure` outside Development.
- **CSRF protection.** Every state-changing request (anything but GET, HEAD, OPTIONS, TRACE) must send `X-Requested-With: ClinicSpace`. If an `Origin` header is present it must exactly match `Security:AllowedOrigins` (default `http://localhost:5173`; the Compose file sets it to the API's own origin).
- **Server-side authority.** Requester identity and initial status are never taken from the request body.
- **Least privilege database login.** In Docker the API connects as `clinicspace_app`, not `sa`.

## Email notifications

When an admin decides a request, an email goes to the requester and the budget holder. The sender is chosen by `Email:Mode`:

| Mode | Behaviour |
|------|-----------|
| `File` (default) | Writes each email as a text file under `Email:OutputDirectory` (`sent-emails`). Needs nothing installed. |
| `Smtp` | Sends to `Email:SmtpHost`:`Email:SmtpPort`. The Compose file points this at Mailpit, so read the emails at http://localhost:8025. |

## Testing

```bash
dotnet test
```

Or inside a container, with no local .NET: `docker compose --profile test run --rm api-tests`.

Tests live in `tests/ClinicSpace.Api.Tests` and cover auth, regions, requests, admin decisions (including email) and CSRF protection. `ApiFactory` starts the real API in-process using `WebApplicationFactory`, swaps SQL Server for an EF Core in-memory database and seeds test users. You do not need Docker to run the tests.

Run a subset with a filter:

```bash
dotnet test --filter "FullyQualifiedName~Auth"
```

## Project structure

```
.
├── ClinicSpace.sln
├── docker-compose.yml          db, db-init, mailpit, api, api-tests
├── .env.example                template for .env
├── db/
│   ├── Dockerfile              db-init image (migrations + seed)
│   ├── scripts/                create database, login, grants, run-init.sh
│   ├── seed.sql                idempotent seed data
│   └── Practical Exercise Data - Applications Developer B6.xlsx
├── src/ClinicSpace.Api/
│   ├── Dockerfile              build, test and runtime stages
│   ├── Auth/                   token, auth service, session cookie
│   ├── Contracts/              DTOs
│   ├── Controllers/            Auth, Regions, Requests
│   ├── Data/                   DbContext and entity configurations
│   ├── Domain/                 entities and enums
│   ├── Email/                  IEmailSender, file and SMTP senders
│   ├── Infrastructure/         CSRF middleware, exception handler
│   ├── Migrations/             EF Core migrations
│   ├── Services/               RequestService and exceptions
│   └── Program.cs              service and pipeline setup
├── web/                        React + TypeScript + Vite front end
│   └── src/
│       ├── api.ts              fetch wrapper and ApiError
│       ├── App.tsx             routes
│       ├── Components/         layout
│       ├── Features/Auth/      login, auth context, role guard
│       └── Pages/              placeholder pages
└── tests/ClinicSpace.Api.Tests/
    ├── ApiFactory.cs
    ├── AuthEndpointTests.cs
    ├── RegionsEndpointTests.cs
    ├── RequestsEndpointTests.cs
    ├── AdminRequestsEndpointTests.cs
    └── CsrfProtectionTests.cs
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
