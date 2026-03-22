using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace LevenshteinAlgorithm;

public sealed class LevenshteinEngine
{
    private readonly IStringDistance _dp;
    private readonly IStringDistance _hirschberg;

    public LevenshteinEngine()
        : this(new LevenshteinDp(), new LevenshteinHirschberg())
    {
    }

    public LevenshteinEngine(IStringDistance dp, IStringDistance hirschberg)
    {
        _dp = dp ?? throw new ArgumentNullException(nameof(dp));
        _hirschberg = hirschberg ?? throw new ArgumentNullException(nameof(hirschberg));
    }

    public MatchResult Compute(string source, string target, AlgorithmKind algorithm)
    {
        var req = new DistanceRequest
        {
            Algorithm = algorithm.ToJsonName(),
            Input = new InputStrings { Source = source ?? "", Target = target ?? "" }
        };

        return Compute(req, new Settings { Algorithm = algorithm });
    }

    public MatchResult Compute(DistanceRequest request, Settings settings)
    {
        request ??= new DistanceRequest();
        settings ??= new Settings();

        string source = request.Input?.Source ?? "";
        string target = request.Input?.Target ?? "";

        var chosen = AlgorithmKindParser.ParseOrDefault(request.Algorithm, settings.Algorithm);
        var algo = (chosen == AlgorithmKind.Dp) ? _dp : _hirschberg;

        var sw = Stopwatch.StartNew();
        AlignmentResult alignment = algo.Compute(source, target);
        List<EditOperation> ops = BuildOperationsFromAlignment(alignment.Alignment);
        sw.Stop();

        return new MatchResult
        {
            Input = new InputStrings { Source = source, Target = target },
            Distance = alignment.Distance,
            Operations = ops,
            Algorithm = algo.Name,
            ExecutionTimeMs = sw.Elapsed.TotalMilliseconds,
            Timestamp = DateTime.Now.ToString("s")
        };
    }

    public static List<EditOperation> BuildOperationsFromAlignment(IReadOnlyList<AlignedPair> alignment)
    {
        var ops = new List<EditOperation>();
        int pos = 0;

        foreach (var p in alignment)
        {
            if (p.Source is not null && p.Target is not null)
            {
                if (p.Source.Value == p.Target.Value)
                {
                    pos++;
                    continue;
                }

                ops.Add(new EditOperation
                {
                    Op = "replace",
                    Pos = pos,
                    From = p.Source.Value.ToString(),
                    To = p.Target.Value.ToString()
                });
                pos++;
                continue;
            }

            if (p.Source is not null && p.Target is null)
            {
                ops.Add(new EditOperation
                {
                    Op = "delete",
                    Pos = pos,
                    From = p.Source.Value.ToString(),
                    To = null
                });
                continue;
            }

            if (p.Source is null && p.Target is not null)
            {
                ops.Add(new EditOperation
                {
                    Op = "insert",
                    Pos = pos,
                    From = null,
                    To = p.Target.Value.ToString()
                });
                pos++;
            }
        }

        return ops;
    }
}
