var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume()
    .WithPgAdmin();

var threatLensDb = postgres.AddDatabase("threatlens");

var redis = builder.AddRedis("redis").WithRedisInsight();

// First-run secrets. Aspire generates each value on the first run and keeps it
// in its secrets store on this machine (~/.aspire/secrets, under this project's
// UserSecretsId), so a fresh clone needs no setup and no service
// has to print a secret for someone to copy out of its log. Both show in the
// Aspire dashboard: the admin password as the threatlens-admin-password
// parameter, the ingest key as THREATLENS_INGEST_KEY on ingest-api.
var adminPassword = builder.AddParameter(
    "threatlens-admin-password",
    new GenerateParameterDefault { MinLength = 24, Special = false },
    secret: true,
    persist: true);

var ingestKey = builder.AddParameter(
    "threatlens-ingest-key",
    new GenerateParameterDefault { MinLength = 43, Special = false },
    secret: true,
    persist: true);

builder.AddProject<Projects.ThreatLens_Ingest_Api>("ingest-api")
    .WithReference(threatLensDb)
    .WithReference(redis)
    .WithEnvironment("THREATLENS_INGEST_KEY", ReferenceExpression.Create($"tl_{ingestKey}"))
    .WaitFor(threatLensDb)
    .WaitFor(redis);

builder.AddProject<Projects.ThreatLens_Correlator_Worker>("correlator")
    .WithReference(threatLensDb)
    .WithReference(redis)
    .WaitFor(threatLensDb)
    .WaitFor(redis);

builder.AddProject<Projects.ThreatLens_Query_Api>("query-api")
    .WithReference(threatLensDb)
    .WaitFor(threatLensDb);

builder.AddProject<Projects.ThreatLens_Dashboard>("dashboard")
    .WithReference(threatLensDb)
    .WithReference(redis)
    .WithEnvironment("THREATLENS_ADMIN_PASSWORD", adminPassword)
    .WaitFor(threatLensDb)
    .WaitFor(redis);

builder.Build().Run();
