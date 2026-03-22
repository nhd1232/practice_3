using System.Collections.Generic;

namespace LevenshteinAlgorithm;

public sealed class MatchResult
{
    public InputStrings Input { get; init; } = new();
    public int Distance { get; init; }
    public List<EditOperation> Operations { get; init; } = new();
    public string Algorithm { get; init; } = "dp";
    public double ExecutionTimeMs { get; init; }
    public string Timestamp { get; init; } = "";
}

public sealed class EditOperation
{
    public string Op { get; init; } = "";
    public int Pos { get; init; }
    public string? From { get; init; }
    public string? To { get; init; }
}
