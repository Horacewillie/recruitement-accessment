# Employee Task Management System

## Run with Docker (recommended)

Requires Docker Desktop. On Apple Silicon, enable Rosetta in Docker Desktop, because SQL Server runs under amd64 emulation.

```bash
cp .env.example .env
docker compose up --build
```

The values in `.env.example` work as they are. Change `MSSQL_SA_PASSWORD` and `JWT_SIGNING_KEY` if you want your own.

| Service | URL                           |
|---------|-------------------------------|
| Web     | http://localhost:3000         |
| API     | http://localhost:5080/swagger |

The database is migrated and seeded on startup. Log in with `demo@taskmanager.local` / `Password123`, or register a new account.

To stop the app, run `docker compose down`. Add `-v` to also delete the database.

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
