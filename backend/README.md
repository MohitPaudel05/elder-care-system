# WeCare backend

## Run locally

Use the .NET 10 SDK selected by `global.json` and a local PostgreSQL server. Run commands from `backend`. Use fictional records for development. Configure credentials through the API project's .NET User Secrets or protected environment settings. Keep secrets out of source control, screenshots and logs.

| Setting | Purpose |
| --- | --- |
| `ConnectionStrings__Default` | Npgsql connection to the intended development database |
| `Jwt__Key` | Random signing secret, at least 32 characters |
| `SeedAdmin__Email`, `SeedAdmin__Password` | Optional initial administrator. Startup creates the account only if absent. Remove bootstrap credentials after provisioning. |
| `VisitScheduling__TimeZone` | Care-local calendar, default Asia/Kathmandu |
| `VisitScheduling__WeeksAhead`, `VisitScheduling__IntervalMinutes` | Default two-week window refreshed every 15 minutes |
| `MissedVisits__Cutoff`, `MissedVisits__IntervalMinutes` | Default 20:00 local time, checked every five minutes |
| `Smtp__Enabled` | Set false for a local demo without delivery. Review pending email before enabling. See [notification setup](NOTIFICATIONS.md). |

Use a colon in place of the double underscore for User Secrets. Confirm the database target before applying migrations. The API seeds roles at startup and expects a migrated schema.

```powershell
dotnet tool restore
dotnet restore ElderCare.sln
dotnet build ElderCare.sln --no-restore
dotnet ef migrations list --project src/ElderCare.Infrastructure --startup-project src/ElderCare.Api -- --environment Development
# Only for a new database or pending migrations after checking the target
dotnet ef database update --project src/ElderCare.Infrastructure --startup-project src/ElderCare.Api -- --environment Development
dotnet run --project src/ElderCare.Api --launch-profile https
```

Check `https://localhost:7045/health`. In Development, open `/scalar/v1` for interactive requests or `/openapi/v1.json` for the OpenAPI document. Use HTTPS and send a bearer token in the Authorization header. Send JSON bodies, ISO dates and timestamps with offsets.

## API workflow

Paths below are relative to `/api/v1`. The OpenAPI document gives the complete request and response schemas.

| Requirement | Requests and expected results |
| --- | --- |
| FR-01 | POST `auth/register` creates a Family account. POST `auth/login` returns a session. GET and PATCH `auth/me` read or update the caller's profile. Send an explicit null to clear the phone. POST `auth/change-password` with currentPassword and newPassword or POST `auth/logout` ends all sessions. See [verification and recovery](NOTIFICATIONS.md). |
| FR-02, FR-03 | Family POSTs `elderly`, then `elderly/{id}/emergency-contacts`. GET, PATCH and DELETE use the corresponding resource ID. The primary family member controls edits. Up to two contacts per parent. |
| FR-04 | Admin POSTs `admin/users` with the Nurse role. The admin or nurse configures `nurses/{userId}/profile`. Admin POSTs `admin/nurse-assignments` with elderlyId, nurseId, startDate, visitFrequencyPerWeek and one or two distinct weekday names in recurringDays. End with POST `admin/nurse-assignments/{id}/end`. |
| FR-05 | Automatic generation runs while the API is running. Admin can POST `admin/visits/generate-recurring`. Nurse GETs `nurse/my-assignments` and `nurse/visits`. |
| FR-06, FR-07 | Nurse GETs `nurse/parents/{elderlyId}` for the address, medical details, schedule and emergency contacts. POST `visits/{id}/complete` or `visits/adhoc`. Manual flags require requiresAttention and attentionDetails. |
| FR-08 | GET `elderly/{id}/visits`, `visits/latest`, `vitals/latest` or `vitals/history` under the same parent. Latest vitals skip notes-only visits. Visit lists accept page and pageSize (1–100). Without pageSize the original list behavior remains. |
| FR-09, FR-10 | Eligible outstanding scheduled visits become missed at the configured cutoff. GET `notifications` or `notifications/unread-count`, then POST `notifications/{id}/read`. |
| FR-12 | Owner POSTs `elderly/{id}/family/invitations` with userId and relation. Recipient GETs `family/invitations` then POSTs `family/invitations/{id}/accept`. Owner can DELETE `elderly/{id}/family/{userId}` to revoke access. |
| FR-13 | Admin GETs `admin/reports/visits`, `admin/reports/missed`, `admin/reports/assignments` or `admin/reports/notifications` with inclusive from and to dates. |

Scheduled completion must refer to the scheduled care-local day. An omitted visitedAt uses the current instant. Only a still-scheduled visit can be completed. A visit already marked missed stays missed. Use an ad hoc visit for actual additional care. Supply a measurement, condition, observation or flag explanation. Omit vitals if none were measured. For example, a fictional assessment without readings could be submitted as follows.

```json
{
  "generalCondition": "Visit completed",
  "observations": "Measurements declined at this visit.",
  "requiresAttention": false
}
```

A validation failure returns 400. Expect 401 for an invalid session, 403 for a restricted role, 404 for an unavailable record and 409 for conflicting state. Refresh before retrying a conflict. Login and recovery endpoints share an IP rate limit and can return 429.

## Storage and operations

- Api owns HTTP, authorization and error handling. Application defines workflows, validators and contracts. Domain defines entities and transitions. Infrastructure implements Identity, EF Core, MailKit and hosted workers.
- Identity users and roles connect through memberships. Parents have no login. FamilyElderly links a family account to a parent once. Primary ownership is separate from shared access. Parent deletion is soft.
- Each nurse can have one professional profile. Assignments link nurses and parents. Scheduled visits reference the assignment. Ad hoc visits have no assignment ID. A visit has at most one HealthVitals row. Each notification belongs to a recipient and visit, unique by visit, recipient, event and channel.
- Six migrations cover Identity, parent profiles, emergency contacts, nurse profiles and assignments, visits and vitals, and notifications. Async API writes use PostgreSQL transaction locks for contact limits, duplicate phone numbers and overlapping assignments. Direct SQL writers bypass these application checks.
- Manual attention flags are available. Automatic clinical reference ranges remain on hold. Input validation limits do not classify abnormal readings.
- Doctor appointments are excluded. SMS and alternative sign-in providers remain future work.

## Verification

Run `dotnet test ElderCare.sln`. Database tests skip unless explicitly configured. For a full run set both `WECARE_TEST_POSTGRES` and `WECARE_FEATURE_TEST_POSTGRES` to a disposable PostgreSQL instance on 127.0.0.1 with an empty database named with the prefix `wecare_test_` and permission to create databases. Use a fresh test database each run. Never use the development connection. Dispose of the test cluster afterward.

`CareWorkflowTests` creates fictional accounts and exercises the admin, family and nurse workflow over HTTP. `AccountApiTests` uses a test mailbox. `ConcurrentWriteTests` checks simultaneous requests against PostgreSQL. Scheduling, missed detection, reporting, sharing, revocation and delivery also have dedicated tests. Verify that the test summary shows zero skips before relying on database coverage.
