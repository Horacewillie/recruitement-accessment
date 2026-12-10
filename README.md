# Employee Task Management System

## Run with Docker (recommended)

You don't need to install .NET, Node or SQL Server. Docker builds and runs everything.

### Before you start

1. Install [Docker Desktop](https://www.docker.com/products/docker-desktop/) and start it.
2. **On an Apple Silicon Mac (M1 or later):** in Docker Desktop, go to *Settings → General* and turn on *Use Rosetta for x86_64/amd64 emulation*. SQL Server has no ARM image.
3. Give Docker at least 2 GB of memory (*Settings → Resources*). SQL Server needs it.
4. Make sure ports `3000`, `5080` and `1433` are free.

### Start

```bash
cp .env.example .env
docker compose up --build
```

The `.env` file is required: without it, `docker compose` stops with "set MSSQL_SA_PASSWORD in .env". The values in `.env.example` work as they are, so you don't need to edit anything. If you do change them:

- `MSSQL_SA_PASSWORD` must be at least 8 characters and include three of these four: uppercase, lowercase, digits and symbols. Otherwise SQL Server won't start.
- `JWT_SIGNING_KEY` must be at least 32 characters.

The first build downloads images and packages, which can take a few minutes. The app is ready once the `api` container logs `Now listening on`.

| Service | URL                           |
|---------|-------------------------------|
| Web     | http://localhost:3000         |
| API     | http://localhost:5080/swagger |

The database is migrated and seeded on startup. Log in with `demo@taskmanager.local` / `Password123`, or register a new account.

To stop the app, run `docker compose down`. Add `-v` to also delete the database.

If you change `MSSQL_SA_PASSWORD` after the first run, also run `docker compose down -v`. The existing database keeps the old password.

## Run without Docker

Requires the .NET 8 SDK, Node 20+, and a SQL Server instance. To run only SQL Server in Docker, use `docker compose up sqlserver`.

### API

```bash
cd backend/src/TaskManagement.Api
cp appsettings.example.json appsettings.Development.json   # set the connection string and signing key
dotnet run                                                 # http://localhost:5080/swagger
```

Migrations and seed data are applied on startup. To apply migrations manually instead:

```bash
cd backend
dotnet ef database update -p src/TaskManagement.Infrastructure -s src/TaskManagement.Infrastructure
```

### Web

```bash
cd frontend
cp .env.example .env.local
npm install
npm run dev                    # http://localhost:3000
```

## Run the tests

```bash
cd backend
dotnet test
```

The integration tests start SQL Server with Testcontainers, so Docker must be running. To use an existing server instead, set `TEST_SQL_CONNECTION` to its connection string.
