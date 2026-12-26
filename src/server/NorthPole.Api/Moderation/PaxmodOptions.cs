namespace NorthPole.Api.Moderation;

/// <summary>Bound from configuration section "Paxmod" (env: Paxmod__ApiKey / PAXMOD_API_KEY via compose).</summary>
public sealed class PaxmodOptions
{
    /// <summary>Bearer token for https://www.paxmod.com/api/v1/text. Empty = Paxmod off.</summary>
    public string? ApiKey { get; set; }

    /// <summary>HTTP timeout in milliseconds. Bounded so a slow API never stalls the party.</summary>
    public int TimeoutMs { get; set; } = 12_000;

    public bool IsConfigured => !string.IsNullOrWhiteSpace(ApiKey);

    public string TrimmedKey => ApiKey?.Trim() ?? "";
}
