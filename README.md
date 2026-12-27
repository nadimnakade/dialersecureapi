# Dialer API Next

Independent .NET 10 API for the employee dialer application. It is deployed side-by-side with the legacy `PickupAPi`; it does not reference or modify that application. Business PDF functionality is deliberately excluded.

## Current foundation

- JWT bearer authentication bound to `X-Device-Id`
- Tokens expire at the next midnight in India Standard Time, requiring a fresh daily login
- Employee active status is checked at login and on every authenticated request
- Existing SQL Server stored procedures are used through async ADO.NET
- Strict configured CORS, login rate limiting, health endpoints and OpenAPI
- No database credentials or signing keys committed to source control
- Recording uploads are atomically stored by SHA-256 content hash, making retries duplicate-safe
- Whistleblower SMTP credentials and recipients are configuration-only secrets

## Local configuration

Use environment variables or .NET user secrets:

```powershell
dotnet user-secrets init --project .\src\DialerApi.Api
dotnet user-secrets set "ConnectionStrings:DialerDatabase" "<connection-string>" --project .\src\DialerApi.Api
dotnet user-secrets set "Jwt:SigningKey" "<at-least-32-random-bytes>" --project .\src\DialerApi.Api
dotnet run --project .\src\DialerApi.Api
```

The mobile client sends the returned token as `Authorization: Bearer <token>` and includes the same handset identifier in `X-Device-Id` on every authenticated request.

Production configuration must also set `RecordingStorage:RootPath` to durable storage and configure the `Whistleblower` section through protected IIS/environment settings. The old hard-coded email password is deliberately not migrated.

## Health endpoints

- `GET /health/live` confirms the process is running.
- `GET /health/ready` confirms SQL Server is reachable.
