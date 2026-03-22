using System;
using System.Collections.Generic;

namespace LevenshteinAlgorithm;

public interface IStringDistance
{
    string Name { get; }

    AlignmentResult Compute(string source, string target);
}

public readonly record struct AlignedPair(char? Source, char? Target);

public sealed class AlignmentResult
{
    public int Distance { get; }
    public IReadOnlyList<AlignedPair> Alignment { get; }

    public AlignmentResult(int distance, IReadOnlyList<AlignedPair> alignment)
    {
        Distance = distance;
        Alignment = alignment ?? throw new ArgumentNullException(nameof(alignment));
    }
}
