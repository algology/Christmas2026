using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NorthPole.Core.Text;
using NorthPole.Data;
using NorthPole.Data.Entities;

namespace NorthPole.Api.Moderation;

/// <summary>Admin-editable blocked words, stored as JSON in settings. Empty = word filter off.</summary>
public sealed class WordListStore(IServiceScopeFactory scopes)
{
    public const string SettingKey = "blocked-words";
    private volatile string[] _words = [];

    public IReadOnlyList<string> Words => _words;

    public async Task InitializeAsync(CancellationToken ct = default)
    {
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var setting = await db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == SettingKey, ct);
        _words = ParseStored(setting?.Value);
    }

    public string AsText() => string.Join('\n', _words);

    public async Task SetAsync(string? raw, CancellationToken ct = default)
    {
        var words = WordListFilter.ParseList(raw).ToArray();
        var json = JsonSerializer.Serialize(words);
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var setting = await db.Settings.FirstOrDefaultAsync(s => s.Key == SettingKey, ct);
        if (setting is null) db.Settings.Add(new AppSetting { Key = SettingKey, Value = json });
        else { setting.Value = json; setting.UpdatedAt = DateTimeOffset.UtcNow; }
        await db.SaveChangesAsync(ct);
        _words = words;
    }

    private static string[] ParseStored(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return [];
        try
        {
            var list = JsonSerializer.Deserialize<List<string>>(value) ?? [];
            return WordListFilter.ParseList(string.Join('\n', list)).ToArray();
        }
        catch (JsonException)
        {
            return WordListFilter.ParseList(value).ToArray();
        }
    }
}
