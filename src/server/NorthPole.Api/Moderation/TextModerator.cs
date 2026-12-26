using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NorthPole.Core.Text;

namespace NorthPole.Api.Moderation;

/// <summary>
/// Screens player-typed text before it reaches the TV: admin word list first, then optional
/// Paxmod when the host has turned it on and an API key is configured. Fail-open on Paxmod errors.
/// </summary>
public sealed class TextModerator(
    IHttpClientFactory httpFactory,
    IOptions<PaxmodOptions> options,
    WordListStore words,
    ILogger<TextModerator> log)
{
    public const string HttpClientName = "paxmod";

    public bool PaxmodAvailable => options.Value.IsConfigured;

    /// <summary>
    /// True when the text should be rejected. Word-list hits always block. Paxmod runs only when
    /// <paramref name="paxmodEnabled"/> is true and an API key is set; network/non-2xx → allow.
    /// </summary>
    public async Task<bool> IsBlockedAsync(string? text, bool paxmodEnabled, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        if (WordListFilter.ContainsBlocked(text, words.Words)) return true;
        if (!paxmodEnabled || !options.Value.IsConfigured) return false;
        return await IsPaxmodFlaggedAsync(text, ct);
    }

    private async Task<bool> IsPaxmodFlaggedAsync(string text, CancellationToken ct)
    {
        try
        {
            var client = httpFactory.CreateClient(HttpClientName);
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://www.paxmod.com/api/v1/text");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", options.Value.TrimmedKey);
            req.Content = JsonContent.Create(new { message = text });
            using var res = await client.SendAsync(req, ct);
            if (!res.IsSuccessStatusCode)
            {
                log.LogWarning("Paxmod returned {Status}; allowing text (fail-open)", (int)res.StatusCode);
                return false;
            }
            await using var stream = await res.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            if (!doc.RootElement.TryGetProperty("content_moderation", out var mod) ||
                !mod.TryGetProperty("flagged", out var flagged) ||
                flagged.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                log.LogWarning("Paxmod response missing content_moderation.flagged; allowing text (fail-open)");
                return false;
            }
            return flagged.GetBoolean();
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException or OperationCanceledException)
        {
            log.LogWarning(ex, "Paxmod check failed; allowing text (fail-open)");
            return false;
        }
    }
}
