# Team allocation

| Owner | Work area | Shared dependencies |
| --- | --- | --- |
| Developer 1 | Auth, Identity, authorization, schema, migrations, seed | Coordinate identity and policy with Developers 2 and 4 |
| Developer 2 | CAR use cases, workflow, history writes, concurrency | Own CAR transaction boundary. Coordinate outbox enqueue with Developer 5 |
| Developer 3 | Angular login, dashboard, register, create | Maintain shared layout and agree API DTO changes with lead |
| Developer 4 | Angular detail, attachments, audit timeline | Coordinate attachment API and private storage interface with Developers 1 and 2 |
| Developer 5 | Outbox, reminders, notification adapters and monitoring | Own dispatcher and delivery policy. Agree schema changes with Developer 1 |
| Technical lead | Architecture, contracts, integration, review and demo | Approve wire and schema changes and run acceptance checks |

Develop features through their application ports. Use fixtures in Angular mock mode until real routes are available. Keep migration edits with the database owner and land shared contract changes before dependent implementations.

