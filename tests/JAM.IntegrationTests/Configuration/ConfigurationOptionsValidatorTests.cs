using JAM.Application.Abstractions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace JAM.IntegrationTests.Configuration;

public class ConfigurationOptionsValidatorTests
{
    [Fact]
    public async Task JwtOptionsValidation_ShouldFailOnStartup_When_RequiredValuesMissing()
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Services.AddSingleton<IValidateOptions<JwtOptions>, JwtOptionsValidator>();
        builder.Services.AddOptions<JwtOptions>()
            .Configure(_ => { })
            .ValidateOnStart();

        using var host = builder.Build();

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public void JwtOptionsValidator_ShouldFail_When_MetadataAddressIsInvalidUri()
    {
        var validator = new JwtOptionsValidator();
        var options = new JwtOptions
        {
            Audience = "account",
            Issuer = "http://localhost:18080/realms/jam-auth",
            MetadataAddress = "not-a-url",
            RequireHttpsMetadata = false,
            ValidateAudience = true,
            ValidateIssuer = true,
            ValidateLifetime = true
        };

        var result = validator.Validate(name: null, options);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains(nameof(JwtOptions.MetadataAddress), StringComparison.Ordinal));
    }

    [Fact]
    public void StripeOptionsValidator_ShouldFail_When_SecretKeyIsEmpty()
    {
        var validator = new StripeOptionsValidator();
        var options = new StripeOptions
        {
            PublishableKey = "pk_test_123",
            SecretKey = string.Empty,
            WebhookSecret = "whsec_test_123",
            ReturnUrl = "http://localhost:5173/app/journals"
        };

        var result = validator.Validate(name: null, options);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains(nameof(StripeOptions.SecretKey), StringComparison.Ordinal));
    }

    [Fact]
    public void CorsSettingsOptionsValidator_ShouldFail_When_AllowedOriginsIsEmpty()
    {
        var validator = new CorsSettingsOptionsValidator();
        var options = new CorsSettingsOptions
        {
            AllowedOrigins = []
        };

        var result = validator.Validate(name: null, options);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains(nameof(CorsSettingsOptions.AllowedOrigins), StringComparison.Ordinal));
    }

    [Fact]
    public void KeycloakOptionsValidator_ShouldFail_When_AdminClientSecretIsEmpty()
    {
        var validator = new KeycloakOptionsValidator();
        var options = new KeycloakOptions
        {
            BaseUrl = "http://localhost:18080",
            Realm = "jam-auth",
            AdminClientId = "jam-auth-admin",
            AdminClientSecret = string.Empty
        };

        var result = validator.Validate(name: null, options);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains(nameof(KeycloakOptions.AdminClientSecret), StringComparison.Ordinal));
    }

    [Fact]
    public void ConnectionStringsOptionsValidator_ShouldFail_When_DefaultConnectionIsEmpty()
    {
        var validator = new ConnectionStringsOptionsValidator();
        var options = new ConnectionStringsOptions
        {
            DefaultConnection = string.Empty
        };

        var result = validator.Validate(name: null, options);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains(nameof(ConnectionStringsOptions.DefaultConnection), StringComparison.Ordinal));
    }

    [Fact]
    public async Task RateLimitingOptionsValidation_ShouldFailOnStartup_When_RequiredValuesMissing()
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Services.AddSingleton<IValidateOptions<RateLimitingOptions>, RateLimitingOptionsValidator>();
        builder.Services.AddOptions<RateLimitingOptions>()
            .Configure(_ => { })
            .ValidateOnStart();

        using var host = builder.Build();

        await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());
    }

    [Fact]
    public async Task RateLimitingOptionsValidation_ShouldSucceedOnStartup_When_DisabledWithoutNestedValues()
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Services.AddSingleton<IValidateOptions<RateLimitingOptions>, RateLimitingOptionsValidator>();
        builder.Services.AddOptions<RateLimitingOptions>()
            .Configure(options => options.Enabled = false)
            .ValidateOnStart();

        using var host = builder.Build();

        await host.StartAsync();
        await host.StopAsync();
    }

    [Fact]
    public void RateLimitingOptionsValidator_ShouldFail_When_BillingWindowIsInvalid()
    {
        var validator = new RateLimitingOptionsValidator();
        var options = new RateLimitingOptions
        {
            AiWrite = new TokenBucketRateLimitOptions
            {
                PermitLimit = 1,
                ReplenishmentPeriodSeconds = 1
            },
            BillingWrite = new FixedWindowRateLimitOptions
            {
                PermitLimit = 1,
                WindowSeconds = 0
            }
        };

        var result = validator.Validate(name: null, options);

        Assert.False(result.Succeeded);
        Assert.Contains(result.Failures!, failure => failure.Contains("BillingWrite:WindowSeconds", StringComparison.Ordinal));
    }

    [Fact]
    public void RateLimitingOptionsValidator_ShouldSucceed_When_DisabledWithoutNestedValues()
    {
        var validator = new RateLimitingOptionsValidator();
        var options = new RateLimitingOptions
        {
            Enabled = false
        };

        var result = validator.Validate(name: null, options);

        Assert.True(result.Succeeded);
    }

}
