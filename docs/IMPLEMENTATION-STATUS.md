# Phase 2 implementation status

## Core functionality

- ASP.NET Core Identity sign-in and logout use a secure HTTP-only cookie. The API checks a CSRF token on writes, limits sign-in attempts, and rejects accounts without a CAR role.
- Role inheritance follows the requirements. Owners can create their own drafts. Approvers can perform owner stage work when assigned. The creator opens a draft, the assigned owner advances the work, and an approver verifies, rejects, cancels, or reassigns as allowed.
- The domain state machine checks required fields and comments. Closed and cancelled records are read-only. SQL Server allocates unique CAR numbers and enforces row-version concurrency.
- CAR state, append-only audit entries, and event outbox records are saved together. Attachment metadata and audit updates use the same row-version guard to serialize concurrent changes to a CAR.
- Attachment bytes live in a private directory. The API validates size, count, allowed extensions, and content. Downloads require a CAR role and stream as attachments. Removal hides metadata and retains bytes for audit.
- Angular uses the real API by default. The UI includes assignment selection, draft editing, workflow actions, evidence upload progress and download, audit history, and database-backed dashboard queries. Explicit development mock mode remains available.
- The synthetic CSV import provisions demo Identity accounts and adds missing records in one database transaction. It preserves existing records and skips delivery.

## Database

Phase 2 uses the existing initial migration. The live integration fixture uses a randomly named disposable SQL Server database. Set `POLARIS_TEST_SQL_CONNECTION` to an authorized test-server connection with create and drop database rights to exercise real migrations, sequence allocation, row versions, audit, and outbox writes.

## Phase boundary

Outbox entries are pending. Delivery adapters, email or Teams dispatch, scheduled reminders, and external telemetry are future work.

## Verification

- The .NET test run passed 23 unit tests and 11 HTTP or model integration tests. The HTTP suite uses an isolated Identity data store and covers cookie sign-in, logout, CSRF, role and ownership checks, workflow rejection, listing and dashboard, audit and outbox records, and authorized attachment handling.
- The Angular production build and all four tests passed. The API transport tests check cookie credentials, CSRF headers, and the request row version.
- The SQL Server integration test was skipped because the execution session could not reach the configured `.\SQLEXPRESS` instance. Live schema application, seed import, SQL sequence and row-version behavior, and browser flows against a SQL-backed API remain unverified in this session.
- The original business requirements and one-day build plan were available. The separately named implementation-plan PDF was unavailable.
