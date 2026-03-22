using System;

namespace LevenshteinAlgorithm;

public sealed class Settings
{
    public AlgorithmKind Algorithm { get; set; } = AlgorithmKind.Hirschberg;
    public bool PrettyJson { get; set; } = true;
}

public enum AlgorithmKind
{
    Dp,
    Hirschberg
}

public static class AlgorithmKindParser
{
    public static AlgorithmKind ParseOrDefault(string? s, AlgorithmKind fallback)
    {
        if (string.IsNullOrWhiteSpace(s)) return fallback;
        s = s.Trim().ToLowerInvariant();

        return s switch
        {
            "dp" or "dynamic" or "динамика" or "matrix" => AlgorithmKind.Dp,
            "hirschberg" or "хиршберг" => AlgorithmKind.Hirschberg,
            _ => fallback
        };
    }

    public static string ToJsonName(this AlgorithmKind kind) =>
        kind == AlgorithmKind.Dp ? "dp" : "hirschberg";
}
