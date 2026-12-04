# Phase 2 tasks

1. **Developer 1** implements local sign-in and sign-out with Identity, CSRF protection, rate limits, validation, lockout, and authorization tests for sessions with and without CAR roles.
2. **Developer 2** implements list and dashboard queries, draft creation, sequence allocation, field editing, allowed transitions, reassignment, and the guarded workflow. Translate stale row versions to HTTP 409 and audit each mutation in the same transaction. Test the eight transitions, including reject and cancel comments.
3. **Developer 3** integrates authentication, dashboard, list, and form submission with real API responses. Implement field-level validation and handle API errors.
4. **Developer 4** enables detail actions based on allowed transitions, adds streamed private file processing and upload progress, and connects audit history. Enforce the file count, 25 MiB size cap, extension and content allow-list, SHA-256, current CAR status, and uploader permissions.
5. **Developer 5** defines notification routing and safe payloads, dispatches outbox rows with retries, schedules reminders using a testable clock, routes all non-production delivery to test destinations, and adds telemetry.
6. **Technical lead** verifies integration, concurrency, accessibility, and end-to-end demo scenarios before closing the next phase.

