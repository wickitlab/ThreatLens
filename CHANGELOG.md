# Changelog

All notable changes to this project are documented here. Format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/). No version has been
tagged yet.

## Unreleased

### Changed

- Repo-wide em dash to hyphen cleanup, including a follow-up fix that restored a vendored Bootstrap
  file the cleanup had touched by mistake (#86, #87)
- ROADMAP.md refreshed with v1 acceptance criteria and milestones
- License section normalized to plain-text dual-license form (#74, #76)
- Dependabot schedule set to monthly; routine dependency bumps across Aspire, EF Core, Npgsql, and
  the test stack
- The AppHost adds its services with `AddDotnetProject` from `Aspire.Hosting.Dotnet`, because Aspire 17
  made `AddProject<T>` obsolete (four CS0618 build warnings). It builds the services itself when it
  starts, so it no longer references them as projects
- CI installs the .NET version `global.json` pins, and fails on build warnings and on packages with a
  known high or critical vulnerability

### Added

- Ingest API, Query API, Correlator worker, and Blazor dashboard scaffolding on .NET Aspire
- CI (`ci.yml`) running restore, build, and tests; CodeQL scanning (`security.yml`)

### Fixed

- The AppHost now passes the database to the dashboard, which could not start under Aspire without it
- Posting the sign-in form without its fields shows the normal error instead of failing with a 500
- A fresh database gets its tables again. Since the EF Core 10.0.15 bump (#9) the services shipped EF Core
  Relational 10.0.14, so the migrations, built against 10.0.15, never loaded. `ThreatLens.Data` now
  references Relational 10.0.15 directly
- Services no longer race each other through the migrations on a fresh database, where the slower one
  crashed with "relation already exists". Each takes a Postgres advisory lock first, so one migrates and
  the rest find nothing left to apply
- The dashboard can create its Query API credential again. `EnsureServiceCredentialAsync` opened its own
  transaction, which the retrying execution strategy of Aspire's Npgsql integration refuses; one
  `SaveChanges` already writes both rows atomically

### Security

- The bootstrap admin password and the first ingest key now come from `THREATLENS_ADMIN_PASSWORD` and
  `THREATLENS_INGEST_KEY`, which the AppHost generates once and keeps in Aspire's secrets store
  (`~/.aspire/secrets`). The services
  no longer make them up and write them to the application log, and a fresh install without them
  refuses to start (CodeQL `cs/cleartext-storage-of-sensitive-information` and
  `cs/exposure-of-sensitive-information`)
