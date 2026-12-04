# Database design

The default local database is `PolarisCARDB`. Infrastructure mappings and EF Core migrations define the schema.

| Object | Purpose |
| --- | --- |
| `AspNet*` | ASP.NET Core Identity users, roles, memberships, claims, logins, and tokens |
| `CorrectiveActions` | Unique CAR number, issue and workflow details, nullable draft assignments, UTC timestamps, and SQL Server rowversion |
| `CarHistory` | Append-only audit events with an actor, UTC timestamp, field, before and after values, and comment |
| `CarAttachments` | Private storage keys and file metadata, with soft-delete attribution and an EF query filter |
| `NotificationOutbox` | Delivery state, retries, and a unique logical delivery key |
| `CarNumberSequence` | Database-backed number allocation for Phase 2 |

CAR references use no-action foreign keys. Indexes support status, severity, plant, assignment, due date, recent history, and pending notification work. UTC timestamps use `datetimeoffset` and due dates use `date`.

Phase 2 allocates the sequence value before insertion, formats `CAR-YYYY-NNNN`, and reserves demo numbers separately from generated numbers. Gaps are acceptable. Save audited changes and outbox entries in the same database transaction as each CAR mutation.

