namespace JobReviewer.Api.Tests.Infrastructure;

/// <summary>
/// An <c>evaluation</c> row to seed. Defaults describe a completed evaluation without a verdict; a test that needs a verdict sets it.
/// </summary>
public sealed record EvaluationRow(long JobId)
{
    public int? EvaluationScore { get; init; } = 7;

    public string? Verdict { get; init; }

    public IReadOnlyList<string>? Reasons { get; init; } = ["Matches the target role"];

    public IReadOnlyList<string>? MissingRequirements { get; init; } = [];

    public string Backend { get; init; } = "anthropic";

    public string Model { get; init; } = "model";

    public string InputHash { get; init; } = "hash";

    public string Status { get; init; } = "completed";

    public string? Error { get; init; }

    public DateTimeOffset EvaluatedAt { get; init; } = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
}
