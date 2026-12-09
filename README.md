# Outwork

AI-powered fitness planner. It generates personalized workout plans from a user's profile, health constraints and feedback, and tracks workout history and body-weight progress.

## Stack

- **Backend:** ASP.NET Core 10, EF Core 10 (Npgsql), ASP.NET Identity, JWT Bearer
- **Database:** PostgreSQL 16
- **AI:** Google Gemini, called only from the backend
- **Frontend:** React + TypeScript + Vite, shadcn/ui, Tailwind CSS
- **Tests:** xUnit (unit), Playwright (e2e)
- **Infra:** Docker + Docker Compose

## Project layout

```
Outwork.API/              ASP.NET Core API (folder-based Clean Architecture)
  Domain/                 entities, enums, value objects, interfaces (no external deps)
  Services/               application logic
  Infrastructure/         EF Core, repositories, AI client, JWT
  Controllers/            thin HTTP layer
  DTOs/  Middleware/  Extensions/
Outwork.UnitTests/        xUnit unit tests
client/                   React SPA, served by nginx in Docker
```

See [CLAUDE.md](CLAUDE.md) for the architecture rules and conventions.

## Getting started

1. Copy the environment template and fill in the values:

   ```bash
   cp .env.example .env
   ```

   At minimum, set `POSTGRES_PASSWORD`, `JWT_SECRET` (a random string of at least 32 bytes; production refuses to start with a shorter or placeholder value) and `AI_API_KEY` (a Gemini key from https://aistudio.google.com/apikey). Never commit `.env`.

2. Start everything.

   **Development** (API with `dotnet watch`, auth rate limit relaxed):

   ```bash
   docker compose -f docker-compose.dev.yml up --build
   ```

   | Service | URL |
   |---|---|
   | Client (nginx build, no hot reload) | http://localhost:5173 |
   | API | http://localhost:5000 |
   | PostgreSQL | localhost:5432 |

   **Production-like:**

   ```bash
   docker compose up --build
   ```

   The app is served at http://localhost. nginx proxies `/api` to the API, which is not exposed directly.

EF Core migrations are applied automatically when the API starts.

Dev and prod compose share the `outwork` network name, but prod pins its subnet (`172.28.0.0/16`) so the API can trust nginx's `X-Forwarded-For`. When switching between them, run `docker compose down` (or `docker compose -f docker-compose.dev.yml down`) first so the network is recreated. Volumes are kept.

## API

All endpoints live under `/api/{resource}` and require a JWT, except `/api/auth/*`.

| Controller | Purpose |
|---|---|
| `/api/auth` | register, login, change password |
| `/api/profile` | user profile and body metrics |
| `/api/workout` | generate plans, history (`?page=1&pageSize=10`), feedback |
| `/api/progress` | weight entries and stats |

Errors are returned as `{ "error": "message" }`.

## Running locally without Docker

Start PostgreSQL (or point at your own instance):

```bash
docker compose -f docker-compose.dev.yml up -d db
```

Run the API on port 5000, where the Vite proxy expects it:

```bash
dotnet run --project Outwork.API --urls http://localhost:5000
```

```bash
cd client && npm install && npm run dev
```

The API needs `ConnectionStrings__Default`, `Jwt__Secret`, `Jwt__Issuer`, `Jwt__Audience` and `AI__ApiKey` in its environment. The Vite dev server proxies `/api` to `http://localhost:5000`.

## Tests

Unit tests:

```bash
dotnet test Outwork.slnx
```

E2E tests run against a real API and database. The AI call is mocked.

```bash
docker compose -f docker-compose.dev.yml up -d db api
```

```bash
cd client && npx playwright install chromium && npm run test:e2e
```

Run e2e against the dev compose: it raises the auth rate limit, so the suite doesn't hit 429s.

Lint and type-check the client:

```bash
cd client && npm run lint && npm run build
```
