# Security

This document captures ThreatLens's current security posture, known
hardening, threat assumptions, and how to disclose vulnerabilities.
The project is dual-licensed (AGPLv3 / commercial); see `LICENSE`
and `COMMERCIAL.md`.

## Reporting a vulnerability

Email **support@wickitlab.com** with details and, if possible, a
proof of concept. Please do not file public GitHub issues for
security-sensitive reports. A response typically follows within a
few business days.

## Trust boundaries

- **Ingest API → Postgres.** External producers cross this boundary.
  Authenticated via bearer API key
  (`src/ThreatLens.ServiceDefaults/ApiKeyEndpointFilter.cs`).
- **Query API → Postgres.** External consumers cross this boundary.
  Same bearer-key filter on every endpoint.
- **Dashboard browser → Dashboard server.** Authenticated with a
  cookie session (`src/ThreatLens.Dashboard/DashboardAuth.cs`,
  `Cookie.HttpOnly = true`, `SameSite = Strict`).
- **Dashboard server → Query API.** Internal hop. The Dashboard
  attaches its own service-credential bearer key on every request
  via `BearerKeyHandler` in
  `src/ThreatLens.Dashboard/QueryApiCredential.cs`.
- **Correlator Worker → Postgres.** Same-process trust; no external
  callers.

## Authentication and credentials

- **API keys.** 32 random bytes (`RandomNumberGenerator.Fill`) base64-
  url encoded with a `tl_` prefix
  (`src/ThreatLens.Data/ApiKeyAuth.cs`). Only a SHA-256 hash is
  persisted. Lookups compare hashes in fixed time
  (`CryptographicOperations.FixedTimeEquals`). Plaintext keys are
  never logged. `RevokedAt` short-circuits validation. `LastUsedAt` updates are throttled to once
  per 5 minutes to avoid write amplification.
- **Bootstrap ingest key.** Seeded on first Ingest API startup
  from `THREATLENS_INGEST_KEY`, which must be `tl_` plus at least
  32 characters (`src/ThreatLens.Ingest.Api/IngestAuth.cs`,
  `src/ThreatLens.Data/BootstrapSecrets.cs`). Never logged; a fresh
  install without it refuses to start. Rotated by inserting a new
  key and revoking the old row.
- **Service credentials.** The Dashboard's outbound key is created
  on first run via `EnsureServiceCredentialAsync` and stored in
  `service_credentials.raw_key` in plaintext alongside its hashed
  `api_keys` row, so the Dashboard can read the key back at startup.
  This means anyone with read access to the Postgres `service_credentials`
  table can impersonate the Dashboard against the Query API.
- **Dashboard passwords.** PBKDF2-SHA256, 200,000 iterations, 16-byte
  random salt, 32-byte hash, stored as
  `pbkdf2$iters$saltHex$hashHex` (`PasswordHasher.cs`). The
  iteration count is read out of the stored hash so future bumps
  don't invalidate existing passwords. Verification uses
  `CryptographicOperations.FixedTimeEquals`.
- **Bootstrap admin.** Created on first Dashboard startup if the
  `users` table is empty
  (`DashboardAuth.SeedBootstrapAdminAsync`). Password taken from
  `THREATLENS_ADMIN_PASSWORD`, at least 12 characters, and never
  logged; a fresh install without it refuses to start rather than
  make one up and print it.
- **Where the bootstrap secrets come from.** The AppHost generates
  both on the first run (`GenerateParameterDefault`, persisted) and
  keeps them in Aspire's secrets store on the developer's machine
  (`~/.aspire/secrets/<UserSecretsId>/`) as
  `Parameters:threatlens-admin-password` and
  `Parameters:threatlens-ingest-key`, the same way Aspire keeps the
  Postgres password it generates.

## Cookie / session hardening

In `DashboardAuth.AddDashboardAuth`:

- `Cookie.HttpOnly = true`
- `Cookie.SameSite = SameSiteMode.Strict`
- `Cookie.SecurePolicy = SameAsRequest`
- 8-hour expiry with sliding renewal
- Authorization fallback policy requires authentication for all
  endpoints by default

`Program.cs` for the Dashboard also calls `UseHttpsRedirection`,
`UseHsts` (non-development), and `UseAntiforgery`.

## Input handling

- **Regex DoS.** The Correlator runs every rule with a 1-second
  `MatchTimeout`. Patterns that throw `RegexMatchTimeoutException` or
  `ArgumentException` (invalid pattern) are logged and skipped, not
  fatal (`src/ThreatLens.Correlator.Worker/Worker.cs`).
- **SQL injection.** All persistence goes through EF Core; no raw
  SQL is built from user input.
- **Pagination clamps.** The Query API clamps `limit` to 1..500
  (`Math.Clamp` in `src/ThreatLens.Query.Api/Program.cs`), preventing
  unbounded reads.

## Known limitations and threats

- **Plaintext service credential.** As above, the Dashboard's
  service key is stored as plaintext. Acceptable for single-host
  dev, not appropriate for shared production databases.
- **No rate limiting.** Neither API uses ASP.NET rate limiting
  middleware, so a stolen key has no throttling between it and
  Postgres.
- **Migrations on startup.** Every service applies pending
  migrations on boot (`MigrateOneAtATimeAsync`, which holds a
  Postgres advisory lock so only one service migrates at a time).
  A compromised service account therefore has DDL rights on the
  database.
- **Health endpoints.** `/health` and `/alive` are mapped only in
  development (`ServiceDefaults/Extensions.cs`); production exposure
  needs a deliberate decision.
- **No audit log.** API key use, login attempts, and rule changes
  are not separately audited beyond standard request logs.
- **Bootstrap secrets in Aspire's secrets store.** Under Aspire,
  the generated admin password and ingest key sit in plaintext in
  the AppHost's file under `~/.aspire/secrets` on the developer's
  machine, next to the Postgres password Aspire generates.
