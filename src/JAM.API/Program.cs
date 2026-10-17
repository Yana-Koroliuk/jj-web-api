using JAM.API.Extensions;
using JAM.Application;
using JAM.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

var services = builder.Services;
var configuration = builder.Configuration;

services.AddCorsPolicy(configuration);

services.AddHttpContextAccessor();

services.AddInfrastructure(configuration);
services.AddApplication();

services.AddQuotaConfiguration(configuration);

services.AddControllersWithKebabCaseRoutes();
services.AddEndpointsApiExplorer();

services.AddSwaggerGenWithAuth(configuration);

services.AddAuthorization();
services.AddJwtAuthentication(configuration);

services.AddStripeConfiguration(configuration);
services.AddOpenAiConfiguration(configuration);

services.AddGlobalExceptionHandler();

services.AddDefaultHealthChecks(configuration);

services.AddOpenTelemetryConfiguration(configuration);

builder.Host.UseSerilog((_, c) => c.ReadFrom.Configuration(configuration));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
    app.ApplyMigrations();
}

app.UseSerilogRequestLogging();

app.UseHttpsRedirection();

app.MapDefaultEndpoints();

app.UseExceptionHandler();

app.UseCors();

app.UseAuthentication();

app.UseAuthorization();

app.MapControllers();

app.Run();

public abstract partial class Program;
