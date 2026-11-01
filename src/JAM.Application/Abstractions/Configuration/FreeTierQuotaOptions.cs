namespace JAM.Application.Abstractions.Configuration;

public sealed class FreeTierQuotaOptions
{
    public const string SectionName = "Quotas:FreeTier";

    public int AiAnalysesPerDay { get; set; } = 3;
    public int UserPatternsPerDay { get; set; } = 3;
    public int AiPersonasTotal { get; set; } = 3;
    public int AiPersonasCustom { get; set; } = 1;
}
