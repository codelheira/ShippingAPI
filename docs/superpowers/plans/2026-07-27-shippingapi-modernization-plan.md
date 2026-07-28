# ShippingAPI Modernization — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use `superpowers:subagent-driven-development` to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Modernize ShippingAPI from .NET Core 3.1 MVC to .NET 8 + FastEndpoints + Vertical Slice Architecture, preserving all existing API contracts.

**Architecture:** Vertical slices in `Features/` folder, one file per endpoint containing Request, Response, Validator, and Endpoint. Domain entities in `Domain/`, DbContext in `Data/`, cross-cutting in `Shared/`.

**Tech Stack:** .NET 8, FastEndpoints, EF Core 8, FluentValidation, Serilog, OpenTelemetry, Testcontainers, Docker

---

## File Structure Map

```
src/ShippingAPI/
├── Program.cs                          # Bootstrap: FastEndpoints, Serilog, EF Core, Health Checks
├── ShippingAPI.csproj                  # net8.0, package references
├── appsettings.json                    # ConnectionStrings, Serilog config
├── Domain/
│   ├── Carga.cs                        # Entity + IEntityTypeConfiguration
│   ├── Veiculo.cs                      # Entity + config
│   ├── StatusCarga.cs                  # Entity + config (lookup table)
│   ├── TipoVeiculo.cs                  # Entity + config (lookup table)
│   └── AppResult.cs                    # Generic Result<T> with factory methods
├── Data/
│   └── ShippingDbContext.cs            # DbContext + OnModelCreating
├── Features/
│   ├── Carga/
│   │   ├── CriarCarga.cs               # POST /api/cargas
│   │   ├── ListarCargas.cs             # GET /api/cargas?page=&pageSize=
│   │   ├── ObterCargaPorId.cs          # GET /api/cargas/{id}
│   │   ├── ConfirmarCarga.cs           # PATCH /api/cargas/{id}/confirmar
│   │   └── CancelarCarga.cs            # PATCH /api/cargas/{id}/cancelar
│   ├── Veiculo/
│   │   ├── CriarVeiculo.cs             # POST /api/veiculos
│   │   ├── ListarVeiculos.cs           # GET /api/veiculos?page=&pageSize=
│   │   ├── ObterVeiculoPorId.cs        # GET /api/veiculos/{id}
│   │   └── ExcluirVeiculo.cs           # DELETE /api/veiculos/{id}
│   └── Health/
│       └── HealthEndpoint.cs           # GET /healthz, GET /healthz/db
├── Shared/
│   ├── GlobalExceptionHandler.cs       # IGlobalExceptionHandler — domain → HTTP mapping
│   └── PagedList.cs                    # PagedList<T> generic pagination wrapper
├── Dockerfile                          # Multi-stage: sdk build → aspnet runtime
└── docker-compose.yml                  # API + SQL Server services

tests/ShippingAPI.Tests/
├── ShippingAPI.Tests.csproj            # xUnit + NSubstitute + Testcontainers
├── GlobalTestFixture.cs                # Testcontainer SQL Server lifecycle
└── Features/
    ├── Carga/
    │   ├── CriarCargaTests.cs
    │   ├── ListarCargasTests.cs
    │   ├── ObterCargaPorIdTests.cs
    │   ├── ConfirmarCargaTests.cs
    │   └── CancelarCargaTests.cs
    └── Veiculo/
        ├── CriarVeiculoTests.cs
        ├── ListarVeiculosTests.cs
        ├── ObterVeiculoPorIdTests.cs
        └── ExcluirVeiculoTests.cs
```

---

## Removals

| File | Reason |
|------|--------|
| `Startup.cs` | Replaced by `Program.cs` (.NET 6+ style) |
| `Controllers/CargaController.cs` | Replaced by 5 FastEndpoints files |
| `Controllers/VeiculoController.cs` | Replaced by 4 FastEndpoints files |
| `Service/CargaService.cs` | Logic inlined into endpoint handlers |
| `Service/VeiculoService.cs` | Logic inlined into endpoint handlers |
| `Service/Interface/ICargaService.cs` | No longer needed |
| `Service/Interface/IVeiculoService.cs` | No longer needed |
| `Repository/GenericRepository.cs` | DbContext used directly in handlers |
| `Repository/IGenericRepository.cs` | No longer needed |
| `Utils/Extensions.cs` | Replaced by DTO mapping in endpoints |
| `Enum/StatusCargaEnum.cs` | Replaced by StatusCarga lookup entity |
| `SQL/SQL Script V1.sql` | EF Core migrations handle schema |

---

### Task 1: Project Scaffolding

**Files:**
- Create: `src/ShippingAPI/ShippingAPI.csproj`
- Create: `src/ShippingAPI/Program.cs`
- Create: `src/ShippingAPI/appsettings.json`
- Create: `ShippingAPI.sln`

**🎯 Responsibility:** Bootstrap .NET 8 project with all NuGet dependencies, FastEndpoints pipeline, Serilog configuration.

**📐 Public Contract:**
- `ShippingAPI.csproj`: TargetFramework `net8.0`, package references:
  - `FastEndpoints` (latest stable)
  - `FastEndpoints.Swagger` (Swagger auto-generation)
  - `Microsoft.EntityFrameworkCore` v8.x
  - `Microsoft.EntityFrameworkCore.SqlServer` v8.x
  - `Microsoft.EntityFrameworkCore.Tools` v8.x (PrivateAssets=all)
  - `FluentValidation` (latest stable)
  - `Serilog.AspNetCore` (latest stable)
  - `Serilog.Sinks.Console`
  - `Serilog.Sinks.File`
  - `OpenTelemetry.Extensions.Hosting`
  - `Microsoft.Extensions.Diagnostics.HealthChecks.EntityFrameworkCore`
- `Program.cs`:
  - `WebApplication.CreateBuilder(args)` with `builder.Host.UseSerilog()`
  - Register: `builder.Services.AddFastEndpoints()`, `AddSwaggerDoc()`, `AddDbContext<ShippingDbContext>(...)`, health checks, OpenTelemetry
  - `app.UseFastEndpoints()`, `app.UseOpenApi()`, `app.UseSwaggerUi()`, `app.MapHealthChecks()`
- `appsettings.json`: `ConnectionStrings.DefaultConnection`, `Serilog` section (Console + File sinks)
- `ShippingAPI.sln`: Solution file referencing `src/ShippingAPI/ShippingAPI.csproj`

**✅ Acceptance Criteria:**
- `dotnet restore && dotnet build` succeeds with zero errors and zero warnings
- `dotnet run` starts without crashing (health check may fail without DB)

**📦 Dependencies:** None (first task)

---

### Task 2: Domain Models + DbContext

**Files:**
- Create: `src/ShippingAPI/Domain/Carga.cs`
- Create: `src/ShippingAPI/Domain/Veiculo.cs`
- Create: `src/ShippingAPI/Domain/StatusCarga.cs`
- Create: `src/ShippingAPI/Domain/TipoVeiculo.cs`
- Create: `src/ShippingAPI/Domain/AppResult.cs`
- Create: `src/ShippingAPI/Data/ShippingDbContext.cs`

**🎯 Responsibility:** Port existing EF Core entities to .NET 8 with `IEntityTypeConfiguration<T>`, add custom AppResult pattern for domain-level error handling.

**📐 Public Contract:**

`Carga` (entity):
- `Id` (int, PK, auto-increment)
- `Responsavel` (string, required, max 200)
- `Origem` (string, required, max 200)
- `Destino` (string, required, max 200)
- `DataCriacao` (DateTime, default UtcNow)
- `StatusCargaId` (int, FK → StatusCarga)
- `VeiculoId` (int, FK → Veiculo)
- Navigation: `StatusCarga`, `Veiculo`
- Inner class `Configuration : IEntityTypeConfiguration<Carga>`

`Veiculo` (entity):
- `Id` (int, PK, auto-increment)
- `Placa` (string, required, max 8)
- `TipoVeiculoId` (int, FK → TipoVeiculo)
- Navigation: `TipoVeiculo`
- Inner class `Configuration : IEntityTypeConfiguration<Veiculo>`

`StatusCarga` (lookup entity):
- `Id` (int, PK)
- `Nome` (string, required, max 50)
- Inner class `Configuration : IEntityTypeConfiguration<StatusCarga>`

`TipoVeiculo` (lookup entity):
- `Id` (int, PK)
- `Nome` (string, required, max 50)
- Inner class `Configuration : IEntityTypeConfiguration<TipoVeiculo>`

`AppResult<T>` (custom Result pattern):
- Properties: `IsSuccess` (bool), `Value` (T?), `Error` (AppError?)
- `AppError` inner record: `Code` (string), `Message` (string)
- Static factories: `Success(T value)`, `NotFound(string message)`, `Conflict(string message)`, `ValidationError(string message)`, `Failure(string code, string message)`
- Implicit operator: `T → AppResult<T>` (for success wrapping)
- `Match(Action<T>, Action<AppError>)` for branching without exceptions

`ShippingDbContext`:
- Constructor: `ShippingDbContext(DbContextOptions<ShippingDbContext> options)`
- DbSets: `Cargas`, `Veiculos`, `StatusCargas`, `TiposVeiculo`
- `OnModelCreating`: apply all entity configurations, seed lookup data (StatusCarga, TipoVeiculo)

**✅ Acceptance Criteria:**
- `dotnet build` succeeds with zero errors/warnings
- `dotnet ef migrations add InitialCreate` generates a valid migration
- Lookup tables seeded with same values as original SQL script

**📦 Dependencies:** Task 1 (project scaffold)

---

### Task 3: Carga Endpoints (5 files)

**Files:**
- Create: `src/ShippingAPI/Features/Carga/CriarCarga.cs`
- Create: `src/ShippingAPI/Features/Carga/ListarCargas.cs`
- Create: `src/ShippingAPI/Features/Carga/ObterCargaPorId.cs`
- Create: `src/ShippingAPI/Features/Carga/ConfirmarCarga.cs`
- Create: `src/ShippingAPI/Features/Carga/CancelarCarga.cs`

**🎯 Responsibility:** Replace `CargaController` (134 lines) with 5 focused FastEndpoints files, each containing Request record, Response record, FluentValidation Validator, and Endpoint class.

**📐 Public Contracts (one per file):**

**CriarCarga.cs:**
- `CriarCargaRequest` record: `Responsavel` (string), `Origem` (string), `Destino` (string), `VeiculoId` (int)
- `CriarCargaValidator : AbstractValidator<CriarCargaRequest>`: NotEmpty + MaxLength on string fields, GreaterThan(0) on VeiculoId
- `CriarCargaResponse` record: `Id`, `Responsavel`, `Origem`, `Destino`, `Status`, `DataCriacao`, `VeiculoPlaca`
- `CriarCargaEndpoint : Endpoint<CriarCargaRequest, CriarCargaResponse>`:
  - POST `/api/cargas`
  - Handler: validates Veiculo exists → creates Carga with StatusCarga "Pendente" → saves → returns 201 with response
  - Returns: 201 Created, 404 Not Found (Veiculo), 400 ValidationProblem

**ListarCargas.cs:**
- `ListarCargasRequest` record: `Page` (int, default 1), `PageSize` (int, default 10)
- `ListarCargasValidator`: GreaterThan(0) on Page and PageSize, LessThanOrEqualTo(100) on PageSize
- `CargaItemResponse` record: `Id`, `Responsavel`, `Origem`, `Destino`, `Status`, `DataCriacao`, `VeiculoPlaca`
- `ListarCargasEndpoint : Endpoint<ListarCargasRequest, PagedList<CargaItemResponse>>`:
  - GET `/api/cargas`
  - Handler: query Cargas with Include(Veiculo).Include(StatusCarga), apply pagination, project to response
  - Returns: 200 with PagedList

**ObterCargaPorId.cs:**
- `ObterCargaPorIdRequest` record: route param `Id` (int)
- `CargaDetalhadaResponse` record: full detail including all fields + Veiculo info + Status info
- `ObterCargaPorIdEndpoint : Endpoint<ObterCargaPorIdRequest, CargaDetalhadaResponse>`:
  - GET `/api/cargas/{id}`
  - Handler: Find carga by id with Includes → NotFound if missing → map to response
  - Returns: 200, 404

**ConfirmarCarga.cs:**
- `ConfirmarCargaRequest` record: route param `Id` (int)
- `ConfirmarCargaResponse` record: same as CriarCargaResponse
- `ConfirmarCargaEndpoint : Endpoint<ConfirmarCargaRequest, ConfirmarCargaResponse>`:
  - PATCH `/api/cargas/{id}/confirmar`
  - Handler: Find carga → NotFound if missing → Conflict if not "Pendente" → set StatusCarga to "Confirmado" → save
  - Returns: 200, 404, 409

**CancelarCarga.cs:**
- `CancelarCargaRequest` record: route param `Id` (int)
- `CancelarCargaResponse` record: same as CriarCargaResponse
- `CancelarCargaEndpoint : Endpoint<CancelarCargaRequest, CancelarCargaResponse>`:
  - PATCH `/api/cargas/{id}/cancelar`
  - Handler: Find carga → NotFound if missing → Conflict if already "Cancelado" or "Confirmado" → set StatusCarga to "Cancelado" → save
  - Returns: 200, 404, 409

**✅ Acceptance Criteria:**
- All 5 endpoints build without errors
- Each endpoint file is under 60 lines
- Swagger documentation auto-generated via FastEndpoints attributes
- Behavior matches original CargaController exactly

**📦 Dependencies:** Task 2 (Domain + DbContext)

---

### Task 4: Veiculo Endpoints (4 files)

**Files:**
- Create: `src/ShippingAPI/Features/Veiculo/CriarVeiculo.cs`
- Create: `src/ShippingAPI/Features/Veiculo/ListarVeiculos.cs`
- Create: `src/ShippingAPI/Features/Veiculo/ObterVeiculoPorId.cs`
- Create: `src/ShippingAPI/Features/Veiculo/ExcluirVeiculo.cs`

**🎯 Responsibility:** Replace `VeiculoController` (115 lines) with 4 focused FastEndpoints files.

**📐 Public Contracts (one per file):**

**CriarVeiculo.cs:**
- `CriarVeiculoRequest` record: `Placa` (string), `TipoVeiculoId` (int)
- `CriarVeiculoValidator`: Placa NotEmpty, MaxLength(8), Matches("[A-Z]{3}[0-9]{1}[A-Z]{1}[0-9]{2}") (Mercosul pattern); TipoVeiculoId GreaterThan(0)
- `CriarVeiculoResponse` record: `Id`, `Placa`, `TipoVeiculo`
- `CriarVeiculoEndpoint : Endpoint<CriarVeiculoRequest, CriarVeiculoResponse>`:
  - POST `/api/veiculos`
  - Handler: validates TipoVeiculo exists → checks Placa uniqueness → Conflict if duplicate → creates Veiculo → saves
  - Returns: 201, 400, 404 (TipoVeiculo), 409 (Placa duplicada)

**ListarVeiculos.cs:**
- `ListarVeiculosRequest` record: `Page` (int, default 1), `PageSize` (int, default 10)
- `VeiculoItemResponse` record: `Id`, `Placa`, `TipoVeiculo`
- `ListarVeiculosEndpoint : Endpoint<ListarVeiculosRequest, PagedList<VeiculoItemResponse>>`:
  - GET `/api/veiculos`
  - Handler: query Veiculos with Include(TipoVeiculo), paginate, project
  - Returns: 200

**ObterVeiculoPorId.cs:**
- `ObterVeiculoPorIdRequest` record: route param `Id` (int)
- `VeiculoDetalhadoResponse` record: `Id`, `Placa`, `TipoVeiculo`, `Cargas` (list of CargaItemResponse)
- `ObterVeiculoPorIdEndpoint : Endpoint<ObterVeiculoPorIdRequest, VeiculoDetalhadoResponse>`:
  - GET `/api/veiculos/{id}`
  - Handler: Find veiculo with Includes → NotFound if missing → map with associated cargas
  - Returns: 200, 404

**ExcluirVeiculo.cs:**
- `ExcluirVeiculoRequest` record: route param `Id` (int)
- `ExcluirVeiculoEndpoint : Endpoint<ExcluirVeiculoRequest>`:
  - DELETE `/api/veiculos/{id}`
  - Handler: Find veiculo → NotFound if missing → Conflict if associated cargas exist → remove → save
  - Returns: 204, 404, 409

**✅ Acceptance Criteria:**
- All 4 endpoints build without errors
- Each endpoint file is under 60 lines
- Behavior matches original VeiculoController exactly

**📦 Dependencies:** Task 2 (Domain + DbContext), Task 3 (PagedList<T> shared dependency)

---

### Task 5: Cross-Cutting Infrastructure

**Files:**
- Create: `src/ShippingAPI/Shared/GlobalExceptionHandler.cs`
- Create: `src/ShippingAPI/Shared/PagedList.cs`

**🎯 Responsibility:** Global error handling middleware mapping domain errors to HTTP ProblemDetails, and generic pagination utility.

**📐 Public Contract:**

`PagedList<T>` (record):
- Properties: `Items` (IReadOnlyList<T>), `Page` (int), `PageSize` (int), `TotalCount` (int), `TotalPages` (int)
- Properties: `HasPreviousPage` (bool), `HasNextPage` (bool)
- Static factory: `CreateAsync(IQueryable<T> source, int page, int pageSize, CancellationToken ct)` — materializes one page plus total count

`GlobalExceptionHandler : IGlobalExceptionHandler`:
- Handles: `ValidationFailureException` → 400 with errors, `KeyNotFoundException` → 404, `InvalidOperationException` with "conflict" → 409, unhandled → 500
- Response format: RFC 7807 ProblemDetails JSON

**✅ Acceptance Criteria:**
- `dotnet build` succeeds
- PagedList integration test: 50 items with pageSize=10 → TotalPages=5, HasNextPage true on page 1
- Exception handler: throwing KeyNotFoundException returns 404 ProblemDetails JSON

**📦 Dependencies:** Tasks 3, 4 (endpoints consume these)

---

### Task 6: Observability + Health Checks

**Files:**
- Modify: `src/ShippingAPI/Program.cs` — add Serilog, health checks, OTEL registration
- Modify: `src/ShippingAPI/appsettings.json` — add Serilog configuration
- Create: `src/ShippingAPI/Features/Health/HealthEndpoint.cs`

**🎯 Responsibility:** Structured logging via Serilog, liveness/readiness probes, OpenTelemetry tracing.

**📐 Public Contract:**

`HealthEndpoint` (FastEndpoints):
- `GET /healthz` → 200 "Healthy" (liveness, no dependencies)
- `GET /healthz/db` → 200 "Healthy" or 503 "Unhealthy" (checks SQL Server connectivity)

Serilog configuration in `appsettings.json`:
- Minimum level: Information (Warning for Microsoft/System namespaces)
- Sinks: Console (formatted), File (`logs/shipping-api-.log`, rolling interval: Day)

OpenTelemetry in `Program.cs`:
- Traces exporter: Console (dev) / OTLP (configurable via env var)
- Metrics: Runtime instrumentation

**✅ Acceptance Criteria:**
- `GET /healthz` returns 200
- `GET /healthz/db` returns 200 when SQL Server is available
- Console logs appear in structured JSON format
- Log file created in `logs/` directory

**📦 Dependencies:** Tasks 1-5 (app must be functional)

---

### Task 7: Containerization

**Files:**
- Create: `Dockerfile`
- Create: `docker-compose.yml`
- Create: `.dockerignore`

**🎯 Responsibility:** Multi-stage Docker image for production deployment, docker-compose for local development with SQL Server.

**📐 Contract:**

`Dockerfile`:
- Stage 1 (build): `mcr.microsoft.com/dotnet/sdk:8.0`, copy csproj → restore, copy source → publish
- Stage 2 (runtime): `mcr.microsoft.com/dotnet/aspnet:8.0`, copy publish output, expose 8080
- ENTRYPOINT: `dotnet ShippingAPI.dll`

`docker-compose.yml`:
- Service `api`: build from Dockerfile, ports `8080:8080`, depends_on `sqlserver`, environment `ConnectionStrings__DefaultConnection`
- Service `sqlserver`: `mcr.microsoft.com/mssql/server:2022-latest`, SA_PASSWORD, port 1433, healthcheck

`.dockerignore`: exclude `bin/`, `obj/`, `.git/`, `docs/`, `tests/`, `*.md`

**✅ Acceptance Criteria:**
- `docker compose build` succeeds
- `docker compose up` starts both services
- `curl http://localhost:8080/healthz` returns 200
- `curl http://localhost:8080/swagger` returns Swagger UI HTML

**📦 Dependencies:** Tasks 1-6 (complete API)

---

### Task 8: Integration Tests

**Files:**
- Create: `tests/ShippingAPI.Tests/ShippingAPI.Tests.csproj`
- Create: `tests/ShippingAPI.Tests/GlobalTestFixture.cs`
- Create: `tests/ShippingAPI.Tests/Features/Carga/CriarCargaTests.cs`
- Create: `tests/ShippingAPI.Tests/Features/Carga/ListarCargasTests.cs`
- Create: `tests/ShippingAPI.Tests/Features/Carga/ObterCargaPorIdTests.cs`
- Create: `tests/ShippingAPI.Tests/Features/Carga/ConfirmarCargaTests.cs`
- Create: `tests/ShippingAPI.Tests/Features/Carga/CancelarCargaTests.cs`
- Create: `tests/ShippingAPI.Tests/Features/Veiculo/CriarVeiculoTests.cs`
- Create: `tests/ShippingAPI.Tests/Features/Veiculo/ListarVeiculosTests.cs`
- Create: `tests/ShippingAPI.Tests/Features/Veiculo/ObterVeiculoPorIdTests.cs`
- Create: `tests/ShippingAPI.Tests/Features/Veiculo/ExcluirVeiculoTests.cs`

**🎯 Responsibility:** Integration tests for all endpoints against real SQL Server via Testcontainers, using WebApplicationFactory for in-process testing.

**📐 Public Contract:**

`ShippingAPI.Tests.csproj`:
- TargetFramework `net8.0`
- Packages: `xUnit`, `NSubstitute`, `Testcontainers.SqlServer`, `FluentAssertions`, `Microsoft.AspNetCore.Mvc.Testing`

`GlobalTestFixture : IAsyncLifetime`:
- Initialize: creates SQL Server testcontainer, runs EF migrations, seeds lookup data
- Dispose: stops container
- Exposes: `HttpClient`, `IServiceScope` factory

Test files (one per endpoint):
- Each test file has a `[Fact]` for happy path, `[Fact]` for each error path
- `CriarCargaTests`: valid request → 201, invalid (missing Responsavel) → 400, non-existent VeiculoId → 404
- `ListarCargasTests`: seed 25 cargas → request pageSize=10 → TotalCount=25, Items.Count=10
- `ObterCargaPorIdTests`: existing id → 200 with correct data, non-existent → 404
- `ConfirmarCargaTests`: pendente → 200 + status=Confirmado, já confirmada → 409
- `CancelarCargaTests`: pendente → 200 + status=Cancelado, já cancelada → 409
- `CriarVeiculoTests`: valid → 201, duplicate placa → 409
- `ListarVeiculosTests`: pagination verification
- `ObterVeiculoPorIdTests`: existing → 200, non-existent → 404
- `ExcluirVeiculoTests`: no cargas → 204, has cargas → 409

**✅ Acceptance Criteria:**
- All tests pass with `dotnet test`
- Each endpoint has at least 2 tests (happy + error path)
- Tests run in CI without external dependencies (testcontainers handles SQL Server)

**📦 Dependencies:** Task 7 (containerization understanding), Tasks 3-4 (endpoints)

---

## Execution Order

```
Task 1 (Scaffold)
    │
    ▼
Task 2 (Domain + DbContext)
    │
    ├──────────────────┐
    ▼                  ▼
Task 3 (Carga EP)  Task 5 (Shared Infra)
    │                  │
    ├──────────────────┘
    ▼
Task 4 (Veiculo EP)
    │
    ▼
Task 6 (Observability) ──► Task 7 (Docker)
    │                           │
    └───────────┬───────────────┘
                ▼
           Task 8 (Tests)
```
