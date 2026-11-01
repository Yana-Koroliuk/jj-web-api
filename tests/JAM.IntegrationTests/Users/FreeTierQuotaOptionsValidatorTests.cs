using JAM.Application.Abstractions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace JAM.IntegrationTests.Users;

public class FreeTierQuotaOptionsValidatorTests
{
    [Theory]
    [InlineData(0, 3, 3, 1, nameof(FreeTierQuotaOptions.AiAnalysesPerDay))]
    [InlineData(3, 0, 3, 1, nameof(FreeTierQuotaOptions.UserPatternsPerDay))]
    [InlineData(3, 3, 0, 1, nameof(FreeTierQuotaOptions.AiPersonasTotal))]
    [InlineData(3, 3, 3, 0, nameof(FreeTierQuotaOptions.AiPersonasCustom))]
    [InlineData(3, 3, 1, 2, nameof(FreeTierQuotaOptions.AiPersonasCustom))]
    public async Task OptionsValidation_ShouldFailOnStartup_When_LimitsAreInvalid(
        int analysesPerDay,
        int userPatternsPerDay,
        int personasTotal,
        int personasCustom,
        string expectedInvalidField)
    {
        var builder = Host.CreateApplicationBuilder();

        builder.Services.AddSingleton<IValidateOptions<FreeTierQuotaOptions>, FreeTierQuotaOptionsValidator>();
        builder.Services.AddOptions<FreeTierQuotaOptions>()
            .Configure(options =>
            {
                options.AiAnalysesPerDay = analysesPerDay;
                options.UserPatternsPerDay = userPatternsPerDay;
                options.AiPersonasTotal = personasTotal;
                options.AiPersonasCustom = personasCustom;
            })
            .ValidateOnStart();

        using var host = builder.Build();

        var exception = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains(expectedInvalidField, exception.Message, StringComparison.Ordinal);
    }
}
