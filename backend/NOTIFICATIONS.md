# Visit alerts

Apply the AddVisitNotifications migration before starting this version of the API. It excludes previously completed and missed visits from delivery. Use fictional data only.

The worker checks saved visits every 30 seconds. Flagged completions notify linked active family members. Missed visits notify linked active family members and active administrators. Each recipient gets one inbox entry and one email queue entry per event. Removing a family link hides their inbox items and suppresses pending mail on the next delivery check.

- GET /api/v1/notifications?page=1&pageSize=20 lists the current account's inbox.
- GET /api/v1/notifications/unread-count returns the unread count.
- POST /api/v1/notifications/{id}/read marks one entry read.

## SMTP

Visit email requires an active account with a confirmed email address at delivery. The worker marks ineligible messages Suppressed. In-app alerts remain available to eligible linked users. Verification messages and password recovery are separate from visit alerts.

Email is disabled by default. While disabled the inbox still works and email stays pending. Enabling delivery processes the pending backlog. Review it before enabling. Set Smtp__Enabled, Smtp__Host, Smtp__Port, Smtp__From, Smtp__Username and Smtp__Password through protected runtime configuration. Port 465 uses implicit TLS. Other ports require STARTTLS. Omit credentials only for an authorized relay.

Messages contain a generic sign-in prompt. After a failed delivery the next attempts are delayed by 1, 2, 4 and 8 minutes. After five failures the row remains failed for review. SMTP delivery is at least once. A crash after server acceptance and before saving delivery status may cause a duplicate. A stable Message-ID is used for retries.

## Email verification

Family registration still returns a session immediately. It also queues a verification message when SMTP is enabled. The API never includes the verification token in its response. Admin-created accounts retain their existing confirmation status. Verification does not restrict existing sign-in or visit workflows.

Use HTTPS and the signed-in user's bearer token for all three requests.

1. GET `/api/v1/auth/me` and check `emailConfirmed`.
2. If needed, POST `/api/v1/auth/resend-verification-email` without a body. A 202 means the request was accepted. The worker skips inactive or confirmed accounts and repeats within one minute. A 503 means SMTP is disabled or the queue is full.
3. Copy the token from **Verify your WeCare email address**. POST `/api/v1/auth/verify-email` with a JSON body containing only `token`. The token is valid for 30 minutes. Success returns 204. A malformed, expired, wrong-account or already used token returns 400. Check `/me` again using the same session.

Both POST endpoints share the authentication rate limit. Verification and password recovery share an in-memory queue with independent per-account cooldowns. A restart can discard queued requests. Request another email if needed. A password reset invalidates earlier verification tokens.

## Password recovery

Password recovery uses the same SMTP settings. It does not put tokens in the visit notification log. Use HTTPS and send all fields in a JSON request body.

1. POST `/api/v1/auth/forgot-password` with `email`. A 202 response means the request was queued. Unknown and inactive accounts receive the same response but no email. If SMTP is disabled or the queue is full, the API returns 503.
2. Copy the token from the email titled **Reset your WeCare password**. POST `/api/v1/auth/reset-password` with `email`, `token` and `newPassword`. The token expires after 30 minutes. The password must satisfy Identity rules and contain 8–128 characters.
3. After a 204 response, sign in again. The password change invalidates existing sessions and outstanding reset tokens. Invalid submissions return 400. Both endpoints share the authentication limit of 10 requests per IP per minute and return 429 when exceeded.

All active accounts can recover through their stored mailbox, including families awaiting email verification. The worker attempts one delivery per account per minute per API instance. The 100-entry queue is in memory. After a restart or delivery failure, request a fresh token. Keep Data Protection keys persistent and shared across instances serving the same application.

## Verification

WECARE_FEATURE_TEST_POSTGRES must point to a disposable loopback PostgreSQL instance with a database name beginning with wecare_test_ and permission to create databases. The tests create uniquely named databases on that instance. Dispose of the test instance after the run. Never point tests at a development or production server.
