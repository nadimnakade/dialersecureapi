# Legacy migration inventory

The source is `D:\1up\Api\PickupAPi`. It remains unchanged and independently deployable.

## Included

1. Authentication, device registration and employee status
2. Dashboard and follow-ups
3. Manual dialer and auto dialer
4. Call status updates and call logs
5. Recording upload, duplicate prevention and confirmed-device deletion workflow
6. Remaining pickup and dialer endpoints used by the mobile application

The active Ionic application route inventory is covered by automated route/authentication contract tests in `RouteContractTests.cs`.

## Explicitly excluded

- `BusinessPdfController` and all Business PDF code
- General PDF/report generation unless mobile usage proves it is required
- Document360 and unrelated application features

## Rules

- No route is migrated until its legacy behavior and mobile usage are documented.
- Existing stored procedures remain unchanged unless a measured issue requires a versioned replacement.
- State-changing and upload routes honour an idempotency key.
- List routes are paginated.
- Authenticated routes derive employee identity from JWT, never from an impersonable request value.
