using JAM.API.Extensions;
using JAM.Application;
using JAM.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

var services = builder.Services;
var configuration = builder.Configuration;

services.AddHttpContextAccessor();
services.AddSingleton(TimeProvider.System);

services.AddInfrastructure(configuration);
services.AddRequiredConfiguration(configuration);
services.AddApplication();

services.AddQuotaConfiguration(configuration);
services.AddRateLimitingConfiguration(configuration);

services.AddCorsPolicy();

services.AddControllersWithKebabCaseRoutes();
services.AddEndpointsApiExplorer();

services.AddSwaggerGenWithAuth();

services.AddAuthorization();
services.AddJwtAuthentication();

services.AddStripeConfiguration();
services.AddOpenAiConfiguration();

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

app.UseRouting();

app.UseCors();

app.UseAuthentication();

app.UseRateLimiter();

app.UseAuthorization();

app.MapControllers();

app.Run();

public abstract partial class Program;
