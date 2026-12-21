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

// The services are added by project path, relative to this project's folder.
// Aspire 17 made AddProject<T> obsolete; AddDotnetProject builds each service
// when the AppHost starts, so the AppHost needs no project references to them.
builder.AddDotnetProject("ingest-api", "../ThreatLens.Ingest.Api/ThreatLens.Ingest.Api.csproj")
    .WithReference(threatLensDb)
    .WithReference(redis)
    .WithEnvironment("THREATLENS_INGEST_KEY", ReferenceExpression.Create($"tl_{ingestKey}"))
    .WaitFor(threatLensDb)
    .WaitFor(redis);

builder.AddDotnetProject("correlator", "../ThreatLens.Correlator.Worker/ThreatLens.Correlator.Worker.csproj")
    .WithReference(threatLensDb)
    .WithReference(redis)
    .WaitFor(threatLensDb)
    .WaitFor(redis);

builder.AddDotnetProject("query-api", "../ThreatLens.Query.Api/ThreatLens.Query.Api.csproj")
    .WithReference(threatLensDb)
    .WaitFor(threatLensDb);

builder.AddDotnetProject("dashboard", "../ThreatLens.Dashboard/ThreatLens.Dashboard.csproj")
    .WithReference(threatLensDb)
    .WithReference(redis)
    .WithEnvironment("THREATLENS_ADMIN_PASSWORD", adminPassword)
    .WaitFor(threatLensDb)
    .WaitFor(redis);

builder.Build().Run();
