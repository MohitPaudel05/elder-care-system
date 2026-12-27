# Visit alerts

Apply the AddVisitNotifications migration before starting this version of the API. It excludes previously completed and missed visits from delivery. Use fictional data only.

The worker checks saved visits every 30 seconds. Flagged completions notify linked active family members. Missed visits notify linked active family members and active administrators. Each recipient gets one inbox entry and one email queue entry per event. Removing a family link hides their inbox items and suppresses pending mail on the next delivery check.

- GET /api/v1/notifications?page=1&pageSize=20 lists the current account's inbox.
- GET /api/v1/notifications/unread-count returns the unread count.
- POST /api/v1/notifications/{id}/read marks one entry read.

## SMTP

Email is disabled by default. While disabled the inbox still works and email stays pending. Enabling delivery processes the pending backlog. Review it before enabling. Set Smtp__Enabled, Smtp__Host, Smtp__Port, Smtp__From, Smtp__Username and Smtp__Password through protected runtime configuration. Port 465 uses implicit TLS. Other ports require STARTTLS. Omit credentials only for an authorized relay.

Messages contain a generic sign-in prompt. After a failed delivery the next attempts are delayed by 1, 2, 4 and 8 minutes. After five failures the row remains failed for review. SMTP delivery is at least once. A crash after server acceptance and before saving delivery status may cause a duplicate. A stable Message-ID is used for retries.

## Verification

WECARE_FEATURE_TEST_POSTGRES must point to a disposable loopback PostgreSQL instance with a database name beginning with wecare_test_ and permission to create databases. The tests create uniquely named databases on that instance. Dispose of the test instance after the run. Never point tests at a development or production server.
