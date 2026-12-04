# API contracts

Use camelCase JSON properties, GUID identifiers, string enums, ISO 8601 UTC timestamps, and `YYYY-MM-DD` due dates. For mutations that require concurrency, pass the last Base64 SQL Server row version read from the CAR. Swagger describes the intended success types. Phase 1 operation stubs return HTTP 501 for valid requests that pass authorization. Invalid binding can return 400. Anonymous protected requests receive 401 and authenticated users without a CAR role receive 403.

| Method | Route | Request | Intended success |
| --- | --- | --- | --- |
| POST | `/auth/login` | LoginRequest | 200 `LoginResponse` |
| GET | `/api/v1/cars` | CarFilterRequest | 200 `PagedResponse<CarListResponse>` |
| POST | `/api/v1/cars` | CreateCarRequest | 201 `CarResponse` |
| GET | `/api/v1/cars/{id}` | — | 200 `CarResponse` |
| PUT | `/api/v1/cars/{id}` | UpdateCarRequest | 200 `CarResponse` |
| POST | `/api/v1/cars/{id}/transitions` | CarTransitionRequest | 200 `CarResponse` |
| GET | `/api/v1/cars/{id}/allowed-transitions` | — | 200 `IReadOnlyList<AllowedTransitionResponse>` |
| POST | `/api/v1/cars/{id}/reassign` | ReassignCarRequest | 200 `CarResponse` |
| GET | `/api/v1/cars/{id}/history` | — | 200 `IReadOnlyList<CarHistoryResponse>` |
| GET | `/api/v1/cars/{id}/attachments` | — | 200 `IReadOnlyList<CarAttachmentResponse>` |
| POST | `/api/v1/cars/{id}/attachments` | Multipart `file` | 201 `CarAttachmentResponse` |
| GET | `/api/v1/cars/{id}/attachments/{attachmentId}` | — | 200 `FileResult` |
| DELETE | `/api/v1/cars/{id}/attachments/{attachmentId}` | — | 204  |
| GET | `/api/v1/dashboard/summary` | — | 200 `DashboardSummaryResponse` |
| GET | `/health` | — | 200 `Healthy` |

## Examples

Sign-in body

```json
{"usernameOrEmail":"initiator-a@acme.test","password":"<local demo password>"}
```

Proposed login response, with the authenticated session in an HTTPS cookie

```json
{"userId":"synthetic-user-id","displayName":"Demo initiator","roles":["Car.Initiator"]}
```

Create a draft

```json
{"title":"Torque check out of range","description":"Synthetic inspection finding","source":"InternalAudit","severity":"High","plant":"Acme Rockets - Plant 1","line":"Assembly A","partNumber":"AR-1001","ownerId":null,"approverId":null,"dueDate":null}
```

Submit a transition

```json
{"targetStatus":"Containment","rowVersion":"AAAAAAAAAAE=","comment":null}
```

List request and response

```http
GET /api/v1/cars?status=Open&severity=High&sortBy=dueDate&page=1&pageSize=10
```

```json
{"items":[],"page":1,"pageSize":10,"totalCount":0}
```

Current placeholder response

```json
{"title":"This operation is scheduled for Phase 2.","status":501}
```


## Additional payload examples

A CAR detail response includes workflow fields and the Base64 row version for changes.

```json
{
  "id": "00000000-0000-4000-8000-000000000001",
  "carNumber": "CAR-2026-0001",
  "title": "Torque check out of range",
  "description": "Synthetic inspection finding",
  "source": "InternalAudit",
  "severity": "High",
  "plant": "Acme Rockets - Plant 1",
  "line": "Assembly A",
  "partNumber": "AR-1001",
  "status": "Open",
  "initiatorId": "initiator-id",
  "ownerId": "owner-id",
  "approverId": "approver-id",
  "dueDate": "2026-12-15",
  "containmentAction": null,
  "rootCause": null,
  "correctiveActionPlan": null,
  "verificationNotes": null,
  "cancellationComment": null,
  "createdAt": "2026-12-03T10:00:00+00:00",
  "createdBy": "initiator-id",
  "updatedAt": null,
  "updatedBy": null,
  "closedAt": null,
  "rowVersion": "AAAAAAAAAAE="
}
```

An update sends the creation fields, any editable workflow text, and the last read row version. A reassignment request sends the new owner, row version, and optional comment.

```json
{"ownerId":"new-owner-id","rowVersion":"AAAAAAAAAAE=","comment":"Coverage change"}
```

Example allowed transitions and audit entry

```json
[{"targetStatus":"Containment","label":"Start containment","requiresComment":false}]
```

```json
[{"id":"00000000-0000-4000-8000-000000000101","actorId":"initiator-id","occurredAt":"2026-12-03T10:00:00+00:00","eventType":"Transition","field":"status","oldValue":"Draft","newValue":"Open","comment":null}]
```

Upload as `multipart/form-data` under field `file`. Upload and list use this metadata shape. Download returns the attached file and deletion returns 204.

```json
{"id":"00000000-0000-4000-8000-000000000202","fileName":"measurement.csv","contentType":"text/csv","sizeBytes":1440,"uploadedBy":"owner-id","uploadedAt":"2026-12-03T10:10:00+00:00"}
```

Dashboard summary on an empty database

```json
{
  "total": 0,
  "active": 0,
  "closed": 0,
  "overdue": 0,
  "bySeverity": {"Low": 0, "Medium": 0, "High": 0, "Critical": 0},
  "byStatus": {"Draft": 0, "Open": 0, "Containment": 0, "RootCauseAnalysis": 0, "CorrectiveAction": 0, "Verification": 0, "Closed": 0, "Cancelled": 0},
  "recent": []
}
```

In the mock dashboard, active excludes drafts and terminal states. Overdue means a due date earlier than today in UTC and excludes Closed and Cancelled, matching the mock list predicate.

