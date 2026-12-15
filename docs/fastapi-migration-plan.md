# FastAPI Migration Plan

## Goal and scope

Replace the ASP.NET Core API and its application/infrastructure layers with a
Python API built on FastAPI, while keeping the Angular client, SQL Server
database, and externally visible behavior working during the transition. This
document is a migration plan, not a decision to begin the migration.

The migration must preserve the existing database schema and data, versioned
`/api/v1` routes, JSON contracts, status codes, validation rules, authentication
and authorization behavior, and health/readiness behavior. Avoid a
simultaneous domain redesign or frontend rewrite.

## Current baseline

- The API is an ASP.NET Core minimal API using JWT authentication,
  versioned endpoints, OpenAPI, and Scalar.
- Application services and domain entities are separated from SQL Server
  persistence. The persistence layer uses EF Core and migrations.
- The Aspire AppHost provisions SQL Server, runs the EF migration service before
  the API, and starts the Angular application.
- The Angular application consumes the API; API routes and response details
  therefore form a compatibility boundary.
- Tests include domain and application tests plus API integration tests; the
  integration and application suites use SQL Server through Testcontainers.

Before implementation, record a route-by-route baseline from the endpoint
definitions and integration tests: methods and paths, request/response
examples, status codes, validation/error responses, authorization requirements,
and relevant database effects.

## Comparable technology choices

| Existing responsibility | Python option to evaluate |
| --- | --- |
| ASP.NET Core API and endpoint routing | FastAPI with typed path/query/body parameters and dependency injection |
| Request/response DTOs and validation | Pydantic v2 models; keep domain rules independently testable |
| EF Core / SQL Server access | SQLAlchemy 2.x with the Microsoft SQL Server ODBC driver |
| EF Core schema migrations | Alembic, introduced only after the current schema is baselined and compared |
| JWT authentication and authorization | FastAPI security dependencies with a maintained JWT library; preserve issuer, audience, signing-key, claims, and role semantics |
| OpenAPI and Scalar | FastAPI-generated OpenAPI; retain or replace the current API documentation UI only if its contract and operational use are preserved |
| xUnit and Testcontainers | pytest, HTTPX test client, and the existing SQL Server Testcontainers strategy |
| .NET Aspire AppHost | First evaluate Aspire's Python support against the current .NET AppHost; use it to orchestrate the Python API, SQL Server, migration job, and Angular app if it meets the required lifecycle and diagnostics needs |

Pin supported versions when implementation begins. Confirm SQL Server driver
support, deployment/runtime compatibility, and the current Aspire Python
integration documentation as part of the initial spike rather than assuming
the current .NET AppHost can host Python resources without changes.

## Phased migration

### 1. Capture contracts and risks

- Inventory all authentication, customer, item, position, vendor, and
  warehouse endpoints, plus readiness and database health behavior.
- Turn existing integration tests and frontend API usage into a compatibility
  checklist, including pagination/list behavior, nullability, casing, error
  payloads, and generated identifiers where applicable.
- Document SQL Server tables, keys, constraints, indexes, identity tables, and
  current EF migration history. Identify any EF-specific behaviors that need
  explicit SQLAlchemy equivalents.
- Verify the current JWT issuer, audience, key configuration, claims
  transformation, token lifetime, and password-verification flow. Do not
  assume ASP.NET Identity password hashes can be verified by a Python library.

**Exit gate:** A reviewed baseline exists for API, auth, and database behavior;
unknowns affecting data or authentication have an agreed resolution.

### 2. Prove the target stack

- Build a small FastAPI vertical slice with one read-only endpoint, Pydantic
  models, SQLAlchemy connectivity to a disposable SQL Server, and a pytest
  integration test.
- Exercise the chosen Python resource in Aspire: startup ordering, injected
  connection strings, health checks, logs/traces, and shutdown. Decide whether
  to retain the current C# AppHost or use Aspire's Python implementation for
  orchestration; this is a tooling decision separate from the API migration.
- Validate secure configuration handling, local development setup, container
  builds, and CI support before selecting dependency and packaging conventions.

**Exit gate:** The proof of concept connects to SQL Server and runs under the
chosen Aspire arrangement without changing the production schema.

### 3. Establish Python layers and database ownership

- Create Python packages with explicit API, application/use-case, domain, and
  infrastructure boundaries. Keep business invariants out of HTTP request
  handlers and persistence models.
- Map the current schema with SQLAlchemy and compare metadata against the
  database. Use explicit table/column names and preserve existing key,
  nullability, length, and relationship semantics.
- Keep EF Core as the sole schema migration authority during coexistence.
  Introduce Alembic only with an agreed ownership cutover: baseline the existing
  database, review generated operations, and prove upgrade/downgrade behavior
  on a copy. Never let EF and Alembic independently modify the same schema.
- Preserve Identity data. Choose and test either continued validation through
  a compatible identity/token authority or a controlled credential migration
  (for example, password reset/re-enrollment); do not silently invalidate or
  weaken existing credentials.

### 4. Port API behavior incrementally

- Implement endpoints by feature behind the same `/api/v1` contracts, starting
  with a low-risk read path and then writes.
- Match success and failure status codes, validation rules, response models,
  cancellation behavior, and authorization policy. Keep domain factories and
  invariants equivalent when porting each use case.
- Run old and new implementations against isolated databases or read-only
  comparisons. Do not run dual writes. Route production traffic to the new API
  only after its feature passes contract and data checks.
- Keep Angular unchanged during API replacement. Use its existing flows as
  end-to-end regression coverage and change client code only for an explicitly
  approved contract correction.

### 5. Cut over, observe, and retire .NET API

- Deploy the Python API alongside the existing API, with compatible secrets,
  connection settings, health checks, and rollback capability.
- Canary traffic by route or environment; monitor errors, latency, SQL
  behavior, authentication failures, and readiness before expanding traffic.
- Keep database backups and a tested rollback path. Roll back API traffic
  without reverting or forking schema changes.
- After all routes and operational jobs are migrated and the rollback window
  closes, remove the .NET API and migration service, then remove EF migration
  tooling only after Alembic (if adopted) is the documented sole schema owner.

## Acceptance criteria

- Existing Angular workflows pass against the FastAPI implementation without
  unplanned client changes.
- Route-level compatibility tests cover methods, paths, response schemas,
  status codes, validation, authentication, and authorization.
- Python unit and SQL Server integration tests cover domain rules, application
  use cases, persistence behavior, and health/readiness checks.
- Aspire startup provisions or connects to SQL Server, runs exactly one
  migration mechanism before the API is ready, and starts the UI; diagnostics
  and secret handling are equivalent to the current development workflow.
- A production-like rehearsal demonstrates data preservation, deployment,
  monitoring, and rollback before the .NET API is decommissioned.
