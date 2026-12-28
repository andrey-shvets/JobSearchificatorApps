using System.Globalization;

namespace JobSearch.Data;

/// <summary>
/// Text format of the timestamp columns: ISO 8601 UTC with seconds, for example <c>2026-12-22T10:15:00Z</c>.
/// </summary>
internal static class StoredTimestamp
{
    public static string Format(DateTimeOffset value) =>
        value.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    public static DateTimeOffset Parse(string value) =>
        DateTimeOffset.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal);
}
