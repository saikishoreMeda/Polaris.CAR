# Architecture

Polaris CAR is a local modular monolith with one Angular SPA, one ASP.NET Core API, and one SQL Server database.

| Project | Responsibilities | Direct project references |
| --- | --- | --- |
| Domain | CAR and supporting entities, enums, role names, overdue rule | None |
| Application | Service ports and transport DTOs | Domain |
| Infrastructure | SQL Server mapping, Identity and development bootstrap | Application, Domain |
| API | HTTP routes, ProblemDetails, Identity cookie and CAR role policy, Swagger | Application, Infrastructure |
| UnitTests | Domain rules | Domain |
| IntegrationTests | In-process Web API | API |

The SPA switches between mock services through Angular's development configuration and the same-origin API through a local proxy. Mock sessions exist only in browser memory. Phase 2 will add authenticated sessions and server-side record and transition policies. Cookie-authenticated writes will require an antiforgery token before they are enabled.

Use private local file storage on an encrypted disk for Phase 2 attachment processing. Store metadata and soft-delete state in SQL Server. Reserve the outbox for transactional enqueue, separate delivery retries, and reminder deduplication. Liveness stays independent of database availability. Database readiness and Application Insights integration are Phase 2 work.

