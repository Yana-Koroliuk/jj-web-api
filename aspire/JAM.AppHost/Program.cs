var builder = DistributedApplication.CreateBuilder(args);

var sqlPassword = builder.AddParameter("sql-password");

var sql = builder.AddSqlServer("jam-sql", sqlPassword, 1433).WithDataVolume().AddDatabase("DefaultConnection", "JamDb");

var keycloak = builder.AddKeycloak("keycloak", 18080).WithDataVolume();

builder.AddProject<Projects.JAM_API>("jam-api")
    .WithReference(sql)
    .WaitFor(sql)
    .WithReference(keycloak)
    .WaitFor(keycloak)
    .WithEnvironment("Authentication__MetadataAddress", "http://localhost:18080/realms/jam-auth/.well-known/openid-configuration");

builder.Build().Run();
