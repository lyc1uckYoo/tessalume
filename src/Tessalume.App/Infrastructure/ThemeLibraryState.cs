using System.IO;

namespace Tessalume.App.Infrastructure;

internal sealed record ThemeUsageRecord
{
    public string ThemeId { get; init; } = string.Empty;

    public DateTimeOffset LastUsedAt { get; init; }

    public int UseCount { get; init; } = 1;
}

internal enum ThemeImportSourceKind
{
    Unsupported,
    Directory,
    ZipArchive,
}

internal static class ThemeLibraryState
{
    public const string DefaultSort = "default";
    public const string RecentSort = "recent";
    public const string NameSort = "name";

    private static readonly HashSet<string> SupportedSorts = new(StringComparer.OrdinalIgnoreCase)
    {
        DefaultSort,
        RecentSort,
        NameSort,
    };

    public static string NormalizeSort(string? value) =>
        SupportedSorts.Contains(value ?? string.Empty)
            ? value!.ToLowerInvariant()
            : DefaultSort;

    public static List<ThemeUsageRecord> NormalizeUsage(
        IEnumerable<ThemeUsageRecord>? records,
        int limit = 100)
    {
        if (limit <= 0) return [];

        return (records ?? [])
            .Where(record => record is not null &&
                !string.IsNullOrWhiteSpace(record.ThemeId) &&
                record.LastUsedAt != default)
            .Select(record => record with
            {
                ThemeId = record.ThemeId.Trim(),
                UseCount = Math.Max(1, record.UseCount),
            })
            .GroupBy(record => record.ThemeId, StringComparer.OrdinalIgnoreCase)
            .Select(group => group
                .OrderByDescending(record => record.LastUsedAt)
                .ThenByDescending(record => record.UseCount)
                .First())
            .OrderByDescending(record => record.LastUsedAt)
            .ThenBy(record => record.ThemeId, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .ToList();
    }

    public static ThemeImportSourceKind ClassifyImportSource(string? path)
    {
        if (string.IsNullOrWhiteSpace(path)) return ThemeImportSourceKind.Unsupported;
        if (Directory.Exists(path)) return ThemeImportSourceKind.Directory;
        return File.Exists(path) && string.Equals(
            Path.GetExtension(path),
            ".zip",
            StringComparison.OrdinalIgnoreCase)
                ? ThemeImportSourceKind.ZipArchive
                : ThemeImportSourceKind.Unsupported;
    }
}
