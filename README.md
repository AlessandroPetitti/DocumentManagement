# Document Management – Part 2: API implementation

Implementation of a representative subset of the REST APIs described in the analysis document
(`Prova tecnica ARUBA.pdf`, Part 1): **Identity Service** (JWT authentication) and **Document Service**
(quotes, proforma invoices, sales orders) on **.NET 10**, ASP.NET Core Web API (controllers) and **MongoDB**.

As the assignment asks for the APIs "at least at a conceptual level", the implementation covers exactly the
required capabilities (document management, generation from another document, search, authentication) and leaves
out the refinements described in the analysis but not needed to demonstrate them (see *Known limitations*).

## Solution structure

```
DocumentManagement.sln
├── src
│   ├── DocumentService
│   │   ├── Documents.Domain          Document aggregate (Quote, Proforma, SalesOrder), value objects, factory, statuses, Result
│   │   ├── Documents.Application     Commands/Queries (CQRS), handlers, DTOs, mapping, validation, repository/data source interfaces
│   │   ├── Documents.Infrastructure  MongoDB: repository (write side), data source (read side), numbering, indexes, health check
│   │   └── Documents.Api             Controllers, JWT, policies, ProblemDetails, OpenAPI
│   └── IdentityService
│       ├── Identity.Application      Login use case, interfaces
│       ├── Identity.Infrastructure   Users from configuration, password hashing, JWT issuance
│       └── Identity.Api              Authentication endpoint
├── tests
│   ├── Documents.Domain.Tests        Domain rules (37 tests)
│   ├── Documents.Application.Tests   Handlers and validation with mocked dependencies (25 tests)
│   ├── Documents.IntegrationTests    Full HTTP pipeline with WebApplicationFactory (11 tests)
│   └── Identity.Tests                Login, JWT, password hashing, user store (10 tests)
├── requests/DocumentManagement.http  Sample flow runnable from the IDE
└── docker-compose.yml                MongoDB for local development
```

Dependencies point inwards (Api → Infrastructure → Application → Domain). The two services do not reference
each other: they only share the JWT contract (issuer, audience, key, `sub`/`name`/`role` claims).
Package versions are centralized in `Directory.Packages.props`; `TreatWarningsAsErrors` is enabled.

## Running locally

Prerequisites: .NET SDK 10, Docker.

```powershell
docker compose up -d
dotnet run --project src/IdentityService/Identity.Api      # http://localhost:5100
dotnet run --project src/DocumentService/Documents.Api     # http://localhost:5200
```

In the Development environment the OpenAPI document is available at `/openapi/v1.json`.
The Identity Service reads its users from the `Users` configuration section; `appsettings.Development.json` defines three demo users:

| User      | Password       | Role    | Permissions on the Document Service                 |
|-----------|----------------|---------|-----------------------------------------------------|
| `viewer`  | `Viewer#2026`  | Viewer  | read                                                |
| `sales`   | `Sales#2026`   | Sales   | read, create, update, generate, send                |
| `manager` | `Manager#2026` | Manager | everything, including approve                       |

The `requests/DocumentManagement.http` file runs the whole flow (login → quote → send → approve → proforma → search).

Tests: `dotnet test` (no external dependencies: the integration tests replace MongoDB with an in-memory data store).

## API

Versioning is in the URL (`/api/v1/...`), as defined in the analysis (§2.7).

### Identity Service – `/api/v1/auth`

| Verb  | Route          | Description                                      | Auth |
|-------|----------------|--------------------------------------------------|------|
| POST  | `/token`       | Login with username/password → JWT access token  | anonymous |

### Document Service – `/api/v1/documents`

| Verb  | Route                              | Description                                                  | Policy |
|-------|------------------------------------|--------------------------------------------------------------|--------|
| GET   | `/`                                | Paged search (`type`, `status`, `customerName`, `sourceDocumentId`, `page`, `pageSize`) | read |
| GET   | `/{id}`                            | Details                                                      | read |
| POST  | `/`                                | Create (201 + `Location`)                                    | write |
| PUT   | `/{id}`                            | Update the content                                           | write |
| POST  | `/{id}/send`                       | Complete → Sent                                              | write |
| POST  | `/{id}/approve`                    | Sent → Approved                                              | approve |
| POST  | `/{id}/derived-documents`          | Generate a derived document (201 + `Location`)               | write |

The documents generated from a given document are found through the search: `GET /api/v1/documents?sourceDocumentId={id}`.

Probes: `/health/live` and `/health/ready` on both services, designed for Kubernetes; the Document Service readiness probe also checks MongoDB.

Status transitions are exposed as **actions** (`/send`, `/approve`) rather than as a `PATCH` of the status:
each one has its own rules and permissions (approval is reserved to the Manager) and the client cannot set arbitrary statuses.

### Create example

```json
POST /api/v1/documents
{
  "type": "Quote",
  "customer": { "customerId": "CUST-001", "name": "Acme Ltd", "vatNumber": "IT01234567890", "address": "1 Main Street, Milan" },
  "currency": "EUR",
  "items": [ { "description": "Managed hosting", "quantity": 2, "unitPrice": 100, "discountPercent": 10, "vatRate": 22 } ],
  "terms": { "validUntil": "2027-01-31" }
}
```

`terms` holds the type-specific terms and only accepts the relevant fields:
Quote → `validUntil`; Proforma → `paymentTerms`, `paymentDueDate`; SalesOrder → `expectedDeliveryDate`, `shippingAddress`.

### Errors

All errors are returned as **ProblemDetails** (RFC 9457) with a `traceId`; business errors
include a `code` field (e.g. `Document.SourceNotApproved`). Technical exception details only go to the logs.

| Application outcome   | HTTP |
|-----------------------|------|
| Validation            | 400 (`errors` per field) |
| Missing/invalid token | 401 |
| Insufficient role     | 403 |
| NotFound              | 404 |
| BusinessRule (transition not allowed, document not editable, derivation not allowed) | 422 |

## Implemented domain rules

- **Statuses**: `Incomplete ↔ Complete → Sent → Approved`. The Incomplete ↔ Complete transition is automatic
  and depends on completeness (customer with VAT number and address, at least one line item, type-specific terms set);
  Send and Approve are explicit actions. A document can be edited only while Incomplete/Complete.
- **Totals** are always calculated from the line items (discount, VAT, commercial rounding to 2 decimals); they are not inputs.
- **Generation**: allowed flow Quote → Proforma, Quote → SalesOrder, Proforma → SalesOrder, only from an **approved** document.
  Customer, currency and line items are copied (snapshot taken at derivation time); the reference is `sourceDocumentId`.
- **Numbering**: progressive per type and year (`QT-2026-000001`, `PF-…`, `SO-…`) through an atomic MongoDB counter.

## Implementation choices

| Requirement | Implementation |
|-------------|----------------|
| ASP.NET Core Web API | Controllers with `[ApiController]`, handlers injected per action (`[FromServices]`), URL versioning (`/api/v1`), OpenAPI document |
| DTOs and mapping | Request contract (Api) → Command/Query (Application) → domain value objects; aggregate → `DocumentDto`. Explicit mapping, without libraries, to keep it readable and checked at compile time |
| Input validation | FluentValidation in the Application layer, run by a decorator in the handler pipeline; invariants stay in the domain (value object factories returning `Result`). MVC's implicit `[Required]` is disabled to keep a single validation point |
| Separation of concerns | Clean Architecture + DDD (non-anemic entities) + CQRS: commands rebuild the aggregate through the repository, queries read read models projected by a dedicated data source |
| Repository pattern | `IDocumentRepository` (Application) / `MongoDocumentRepository` (Infrastructure). The domain does not know MongoDB: separate persistence model (`DocumentRecord`) and rehydration through the `DocumentState` memento |
| Async/await | All I/O is asynchronous, with the `CancellationToken` propagated down to the MongoDB driver |
| Error handling | Result pattern for expected outcomes, global `IExceptionHandler` for unexpected ones, uniform ProblemDetails |
| Logging | Structured `ILogger` in the handlers for the relevant events (creation, update, generation, status changes) |
| Security | HS256 JWT with issuer, audience, signature and lifetime validation; "authenticated user" fallback policy on every endpoint; role-based policies; PBKDF2 password hashing (ASP.NET Core Identity hasher); generic login message that does not reveal whether the user exists |

A **mediator** is deliberately not used: instead of a library (MediatR now has a commercial license) each handler is registered
in DI already decorated with validation (`DependencyInjection.AddCommandHandler`), keeping the pipeline explicit.

The **Result pattern** is defined in the Document Service domain and replicated in a minimal form in the Identity Service,
rather than in a shared library, to preserve the build and deployment autonomy of the services (§2.3 of the analysis).

## Tests

| Project | What it verifies |
|---------|------------------|
| `Documents.Domain.Tests` | Creation of a valid quote and totals calculation; completeness; allowed and disallowed transitions; proforma generated from an approved quote; error from a non-approved document; disallowed derivations; value objects and rounding |
| `Documents.Application.Tests` | Handlers with mocked repository and number generator (NSubstitute) and `FakeTimeProvider`: creation, update, non-editable document, generation, transitions; validators; DI pipeline rejecting an invalid command before the repository |
| `Documents.IntegrationTests` | `WebApplicationFactory` with the real pipeline: 401/403 by role, full quote → proforma flow, 400 with field errors, 422 with code, update, 404 ProblemDetails, OpenAPI document, probes |
| `Identity.Tests` | Login (valid/invalid credentials, unknown user, validation), JWT signature and claims, password hashing, configuration user store |

## Known limitations and next steps

- Described in the analysis but intentionally left out of this conceptual implementation:
  optimistic concurrency with a `version` field (§3.6), rejection of a sent document, users persisted in a dedicated data store,
  manual links between documents (`documentLinks`), asynchronous events to the Notification Service (outbox pattern),
  OpenTelemetry/Application Insights.
- The MongoDB code (repository, data source, indexes, numbering) has not yet been verified against a real instance;
  the natural next step is an integration test with **Testcontainers** (`Testcontainers.MongoDb`).
- The symmetric JWT key is adequate for a single internal issuer; with more consumers or external services an
  asymmetric signature (RS256/ES256) with keys published through JWKS would be preferable.
- In a real environment the signing key and the connection string come from secrets (environment variables / Kubernetes Secret):
  the values in `appsettings.Development.json` are for local development only. TLS is expected to terminate at the
  API Gateway/Ingress.
