# Outwork — Claude Code Instructions

## Project
AI-powered fitness planner that generates personalized workout plans based on user profile, health constraints, and feedback.

## Architecture
Single ASP.NET Core 10 project with folder-based Clean Architecture:
- Domain/ — entities, enums, value objects, interfaces. ZERO external dependencies.
- Services/ — application logic, orchestration. Depends on Domain interfaces only.
- Infrastructure/ — EF Core 10, repositories, AI client, JWT. Implements Domain interfaces.
- Controllers/ — thin HTTP layer. Calls services, returns DTOs. No business logic.
- DTOs/ — request/response objects. No behavior, no domain logic.
- Middleware/ — cross-cutting concerns (exception handling, logging).
- Extensions/ — DI registration, service configuration.

## Rules
- Target framework: net10.0 (LTS)
- Domain folder must NEVER reference Infrastructure, Services, or Controllers
- Services depend on interfaces from Domain, never on concrete implementations
- Controllers must be thin — delegate everything to Services
- All dependencies injected via constructor (no service locator, no static)
- Use record types for DTOs and Value Objects
- Entities use private setters with public methods for state changes
- Never return entities from Controllers — always map to DTOs
- Every public method in Services and Repositories must be async
- Use CancellationToken in all async methods

## SOLID
- S: Each class has one reason to change (PromptBuilder builds, Parser parses, Validator validates)
- O: New AI providers via IAiWorkoutGenerator, no changes to WorkoutService
- L: Any IAiWorkoutGenerator implementation is interchangeable
- I: Small focused interfaces (IWorkoutRepository, IUserProfileRepository — not one IRepository)
- D: Services depend on abstractions, Infrastructure provides implementations

## Tech Stack
- .NET 10, EF Core 10, ASP.NET Identity, JWT Bearer
- PostgreSQL (runs in Docker, connection string from environment variables)
- React 19 + TypeScript + Vite
- shadcn/ui + Tailwind CSS for UI components
- Google Gemini API for workout generation (called from backend only)
- Docker + Docker Compose for all services
- xUnit + Moq + FluentAssertions for unit tests, Playwright for e2e

## Docker
- Backend: multi-stage build (sdk:10.0 → aspnet:10.0), non-root user
- Frontend: multi-stage build (node → nginx:alpine), SPA routing via nginx
- PostgreSQL: official postgres:16-alpine image, data in Docker volume
- All services connected via Docker bridge network
- Environment variables via .env file (never commit secrets)
- Dev: docker compose -f docker-compose.dev.yml up --build
- Prod: docker compose up --build

## Database
- PostgreSQL 16 via Docker
- EF Core 10 with Npgsql provider
- Migrations via dotnet ef
- Connection string from environment: ConnectionStrings__Default
- Owned types for value objects (BodyMetrics)
- Indexes on UserId columns

## Naming Conventions
- Interfaces: I{Name} (IWorkoutRepository, IAiWorkoutGenerator)
- DTOs: {Name}Request, {Name}Response (ProfileRequest, WorkoutResponse)
- Services: {Resource}Service (WorkoutService, ProfileService)
- Repositories: {Entity}Repository (WorkoutRepository)
- Controllers: {Resource}Controller
- Configurations: {Entity}Configuration
- Tests: {ClassName}Tests
- Test methods: Method_Scenario_ExpectedResult

## File Organization
- One class per file
- File name matches class name
- Enums in Domain/Enums/, one file per enum
- Value Objects in Domain/ValueObjects/
- EF configurations in Infrastructure/Data/Configurations/

## API Conventions
- REST endpoints: /api/{resource}
- Use [Authorize] on all endpoints except auth
- Return ActionResult<T> from controllers
- Use proper HTTP status codes (200, 201, 204, 400, 401, 404, 500)
- Pagination via query params: ?page=1&pageSize=10
- Error responses: { "error": "message" }

## Git
- Conventional commits: feat/fix/refactor/test/docs/style/chore
- Example: feat: add workout generation endpoint