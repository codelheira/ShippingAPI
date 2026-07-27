# ADR: ShippingAPI Modernization — .NET 8 + Vertical Slice Architecture

**Date**: 2026-07-27
**Status**: Approved
**Author**: Senior Engineer (AI-assisted)

---

## Context

ShippingAPI is a .NET Core 3.1 REST API for shipping/cargo management with 2 controllers (Carga, Veiculo), 4 EF Core entities, a generic repository layer, and unit tests. The stack is obsolete:

- .NET Core 3.1 reached EOL in December 2022
- Startup.cs bootstrap pattern is deprecated since .NET 6
- Newtonsoft.Json superseded by System.Text.Json
- No validation, no structured logging, no health checks, no containerization
- Controllers expose EF entities directly — no DTOs
- No global error handling

The project has 23 source files, 117 code graph nodes, and 454 edges. Its small size makes it an ideal candidate for a deep modernization without excessive risk.

---

## Decision

### ADR-001: Target .NET 8 (LTS) + C# 12

**.NET 8** chosen over .NET 9 because:
- LTS support until November 2026 vs STS for .NET 9
- Broader ecosystem compatibility (packages, CI/CD, hosting)
- .NET 9 features (mostly EF Core 9 improvements) are additive; upgrade path from 8→9 is trivial

### ADR-002: FastEndpoints over Minimal APIs or MVC Controllers

**FastEndpoints** chosen because:
- **REPR pattern** (Request-Endpoint-Response): each endpoint is a self-contained class — no fat controllers
- Performance on par with Minimal APIs, significantly faster than MVC
- Built-in FluentValidation integration, auto-discovery, OpenAPI support
- Scales well: adding features means adding files, not growing a single class
- 6k+ GitHub stars, MIT license, active maintenance

**Alternatives rejected**:
- Minimal APIs raw → disorganized at scale (accumulates in Program.cs or scattered extension methods)
- MVC Controllers → more boilerplate, slower, harder to test individual endpoints
- Carter → smaller community, fewer features than FastEndpoints

### ADR-003: Vertical Slice Architecture over Clean/Onion

**Vertical slices** chosen because:
- Each feature folder contains everything that feature needs (endpoint, request, response, validation, handler)
- No horizontal coupling: changing Carga doesn't risk breaking Veiculo
- The project is small — Clean Architecture would be over-engineering
- FastEndpoints naturally encourages vertical slices

### ADR-004: Custom AppResult over FluentResults or OneOf

**Custom `AppResult<T>`** chosen because:
- Generic Result libraries leak abstraction: every consumer must handle all error types
- Domain-specific result types are more expressive: `CargaResult.NotFound(id)` vs `Result.Fail("not found")`
- Zero external dependency
- FastEndpoints already handles HTTP status code mapping

### ADR-005: EF Core DbContext Direct over Generic Repository

**DbContext direct in handlers** chosen because:
- EF Core DbContext already implements Repository + Unit of Work patterns
- Generic repository adds abstraction without adding value
- Vertical slice handlers are the natural place for query logic
- Query objects (for complex reads) can use Dapper when needed

### ADR-006: xUnit + NSubstitute over Moq

**NSubstitute** chosen because:
- Moq SponsorLink controversy (2023) damaged trust in the package supply chain
- NSubstitute has cleaner syntax, active maintenance, no controversy
- xUnit is the de facto standard (used by Microsoft for .NET runtime)

### ADR-007: Testcontainers over InMemory Database

**Testcontainers SQL Server** chosen because:
- InMemory provider does not enforce relational constraints — tests can pass while production fails
- Testcontainers spin up real SQL Server in Docker, giving realistic integration test behavior
- One-time container startup cost is negligible for this project's test suite

---

## C4 — Container Diagram

```
┌──────────────────────────────────────────────────────────┐
│                    Docker Container                       │
│                                                           │
│  ┌────────────────────────────────────────────────────┐  │
│  │              ASP.NET 8 + FastEndpoints              │  │
│  │                                                     │  │
│  │  ┌──────────────────────────────────────────────┐  │  │
│  │  │           Global Error Middleware              │  │  │
│  │  │  (domain → HTTP status code mapping)           │  │  │
│  │  └──────────────────────────────────────────────┘  │  │
│  │                                                     │  │
│  │  ┌──────────────────────────────────────────────┐  │  │
│  │  │          FluentValidation Pipeline             │  │  │
│  │  │  (auto-discovered per FastEndpoints)           │  │  │
│  │  └──────────────────────────────────────────────┘  │  │
│  │                                                     │  │
│  │  ┌───────────┐  ┌───────────┐  ┌──────────────┐  │  │
│  │  │ Carga     │  │ Veiculo   │  │ Health       │  │  │
│  │  │ Endpoints │  │ Endpoints │  │ Endpoint     │  │  │
│  │  │ (5 files) │  │ (4 files) │  │              │  │  │
│  │  └─────┬─────┘  └─────┬─────┘  └──────────────┘  │  │
│  │        │              │                            │  │
│  │  ┌─────▼──────────────▼─────┐                      │  │
│  │  │    ShippingDbContext      │                      │  │
│  │  │    (EF Core 8)            │                      │  │
│  │  └────────────┬──────────────┘                      │  │
│  └───────────────┼─────────────────────────────────────┘  │
│                  │                                         │
│           ┌──────▼──────┐                                  │
│           │  SQL Server  │                                  │
│           │ (Azure SQL / │                                  │
│           │  Local Dev)  │                                  │
│           └─────────────┘                                  │
└──────────────────────────────────────────────────────────┘

Infrastructure:
  Serilog → Console + File sinks
  OpenTelemetry → traces/metrics export (OTLP)
  Swagger/OpenAPI → auto-generated via FastEndpoints
  Health Checks → /healthz + /healthz/db
```

---

## C4 — Component Diagram (Feature Slice Example)

```
Features/Carga/CriarCarga.cs
┌────────────────────────────────────────┐
│  CriarCargaRequest (record)            │
│    Responsavel: string                 │
│    Origem: string                      │
│    Destino: string                     │
│    VeiculoId: int                      │
├────────────────────────────────────────┤
│  CriarCargaValidator : AbstractValidator│
│    RuleFor(x => x.Responsavel)         │
│      .NotEmpty().MaxLength(200)        │
│    RuleFor(x => x.VeiculoId)           │
│      .GreaterThan(0)                   │
├────────────────────────────────────────┤
│  CriarCargaResponse (record)           │
│    Id: int                             │
│    Responsavel: string                 │
│    Status: string                      │
│    DataCriacao: DateTime               │
├────────────────────────────────────────┤
│  CriarCargaEndpoint : Endpoint<...>    │
│    HandleAsync() → handler logic       │
│    Returns 201 Created                 │
│    Returns 404 if Veiculo not found    │
│    Returns 400 on validation failure   │
└────────────────────────────────────────┘
```

---

## Public Contracts — API Endpoints

### Carga

| Method | Path | Request | Response | Status |
|--------|------|---------|----------|--------|
| `GET` | `/api/cargas` | Query: `page`, `pageSize` | `PagedList<CargaResponse>` | 200 |
| `GET` | `/api/cargas/{id}` | — | `CargaResponse` | 200 / 404 |
| `POST` | `/api/cargas` | `CriarCargaRequest` | `CargaResponse` | 201 / 400 / 404 |
| `PATCH` | `/api/cargas/{id}/confirmar` | — | `CargaResponse` | 200 / 404 / 409 |
| `PATCH` | `/api/cargas/{id}/cancelar` | — | `CargaResponse` | 200 / 404 / 409 |

### Veiculo

| Method | Path | Request | Response | Status |
|--------|------|---------|----------|--------|
| `GET` | `/api/veiculos` | Query: `page`, `pageSize` | `PagedList<VeiculoResponse>` | 200 |
| `GET` | `/api/veiculos/{id}` | — | `VeiculoResponse` | 200 / 404 |
| `POST` | `/api/veiculos` | `CriarVeiculoRequest` | `VeiculoResponse` | 201 / 400 |
| `DELETE` | `/api/veiculos/{id}` | — | — | 204 / 404 |

### Health

| Method | Path | Response |
|--------|------|----------|
| `GET` | `/healthz` | 200 (liveness) |
| `GET` | `/healthz/db` | 200 or 503 (readiness) |

---

## Implementation Tasks

### T-01: Project Scaffolding
- 📁 `src/ShippingAPI/ShippingAPI.csproj` — Target `net8.0`, add package refs
- 📁 `ShippingAPI.sln` — Update solution structure
- 📁 `src/ShippingAPI/Program.cs` — Minimal bootstrap: `builder.Services.AddFastEndpoints()` + `app.UseFastEndpoints()`
- 🎯 Bootstrap .NET 8 project with FastEndpoints, Serilog, EF Core 8, FluentValidation
- ✅ `dotnet build` succeeds with zero warnings

### T-02: Domain Models + DbContext
- 📁 `src/ShippingAPI/Domain/Carga.cs` — Entity with EF configuration via attributes
- 📁 `src/ShippingAPI/Domain/Veiculo.cs` — Entity
- 📁 `src/ShippingAPI/Domain/StatusCarga.cs` — Entity (lookup)
- 📁 `src/ShippingAPI/Domain/TipoVeiculo.cs` — Entity (lookup)
- 📁 `src/ShippingAPI/Domain/AppResult.cs` — Custom Result<T> with Success/NotFound/Conflict/ValidationError factories
- 📁 `src/ShippingAPI/Data/ShippingDbContext.cs` — DbContext with OnModelCreating
- 🎯 Port existing entity models to .NET 8, add AppResult pattern
- ✅ Build passes, domain types are immutable where appropriate (init-only properties)

### T-03: Carga Endpoints (5 files)
- 📁 `Features/Carga/CriarCarga.cs` — POST endpoint
- 📁 `Features/Carga/ListarCargas.cs` — GET with pagination
- 📁 `Features/Carga/ObterCargaPorId.cs` — GET by id
- 📁 `Features/Carga/ConfirmarCarga.cs` — PATCH confirm
- 📁 `Features/Carga/CancelarCarga.cs` — PATCH cancel
- 🎯 Replace CargaController (134 lines) with 5 focused endpoint files (~30 lines each)
- 📐 Each file exports: Request record, Response record, Validator (FluentValidation), Endpoint (FastEndpoints)
- ✅ `dotnet build` + tests for each endpoint

### T-04: Veiculo Endpoints (4 files)
- 📁 `Features/Veiculo/CriarVeiculo.cs` — POST endpoint
- 📁 `Features/Veiculo/ListarVeiculos.cs` — GET with pagination
- 📁 `Features/Veiculo/ObterVeiculoPorId.cs` — GET by id
- 📁 `Features/Veiculo/ExcluirVeiculo.cs` — DELETE endpoint
- 🎯 Replace VeiculoController (115 lines) with 4 focused endpoint files
- ✅ Build + tests pass

### T-05: Cross-Cutting Infrastructure
- 📁 `Shared/GlobalErrorHandlingMiddleware.cs` — Maps AppResult errors to HTTP status codes
- 📁 `Shared/ValidationFilter.cs` — (optional, FastEndpoints natively supports FluentValidation)
- 📁 `Shared/Pagination.cs` — PagedList<T> utility
- 🎯 Global error handling for NotFound (404), Conflict (409), Validation (400), unexpected (500)
- ✅ Integration test: invalid request → 400 with ProblemDetails

### T-06: Observability
- 📁 `Program.cs` — Configure Serilog (Console + File sinks)
- 📁 `Program.cs` — Add health checks (`/healthz`, `/healthz/db`)
- 📁 `appsettings.json` — Serilog configuration section
- 🎯 Structured logging via Serilog, liveness/readiness probes
- ✅ Health check endpoint returns 200, logs appear in structured format

### T-07: Containerization
- 📁 `Dockerfile` — Multi-stage build (sdk → aspnet)
- 📁 `docker-compose.yml` — API + SQL Server services
- 📁 `.dockerignore` — Exclude bin/obj/.git
- 🎯 Production-ready container image, docker-compose for local dev
- ✅ `docker compose up` starts API + SQL Server, health check passes

### T-08: Integration Tests
- 📁 `tests/ShippingAPI.Tests/ShippingAPI.Tests.csproj` — xUnit + NSubstitute + Testcontainers
- 📁 `tests/ShippingAPI.Tests/Features/Carga/CriarCargaTests.cs`
- 📁 `tests/ShippingAPI.Tests/Features/Carga/ListarCargasTests.cs`
- 📁 `tests/ShippingAPI.Tests/Features/Veiculo/CriarVeiculoTests.cs`
- 📁 `tests/ShippingAPI.Tests/Features/Veiculo/ListarVeiculosTests.cs`
- 🎯 Integration tests against real SQL Server via Testcontainers
- ✅ All tests pass with `dotnet test`

---

## Acceptance Criteria

1. `dotnet build` — zero errors, zero warnings
2. `dotnet test` — all tests pass (unit + integration)
3. `docker compose up` — API responds to health check
4. All existing API behaviors preserved (backward compatible contracts)
5. Swagger UI available at `/swagger`
6. Structured logs visible in console output

---

## Dependencies Between Tasks

```
T-01 (Scaffold) ──► T-02 (Domain + DbContext)
                         │
              ┌──────────┴──────────┐
              ▼                     ▼
         T-03 (Carga EP)      T-04 (Veiculo EP)
              │                     │
              └──────────┬──────────┘
                         ▼
                   T-05 (Infra)
                         │
                    ┌────┴────┐
                    ▼         ▼
               T-06 (Obs)  T-07 (Docker)
                    │         │
                    └────┬────┘
                         ▼
                   T-08 (Tests)
```

---

## Risks

| Risk | Mitigation |
|------|-----------|
| Backward compatibility break | Keep existing response shapes; add new fields, never remove |
| EF Core migration from 3.1 to 8 | Fresh migration from existing schema since this is a refactor, not live migration |
| FastEndpoints learning curve | It follows REPR pattern — one file per endpoint, intuitive for MVC developers |
| Testcontainers requires Docker | Acceptable; Docker is a prerequisite already for the containerization task |
