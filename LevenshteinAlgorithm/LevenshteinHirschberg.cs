using System;
using System.Collections.Generic;

namespace LevenshteinAlgorithm;

public sealed class LevenshteinHirschberg : IStringDistance
{
    public string Name => "hirschberg";

    public AlignmentResult Compute(string source, string target)
    {
        source ??= string.Empty;
        target ??= string.Empty;

        var align = Align(source.AsSpan(), target.AsSpan());
        int dist = ComputeDistanceFromAlignment(align);
        return new AlignmentResult(dist, align);
    }

    private static List<AlignedPair> Align(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
    {
        if (a.Length == 0)
        {
            var res = new List<AlignedPair>(b.Length);
            for (int j = 0; j < b.Length; j++) res.Add(new AlignedPair(null, b[j]));
            return res;
        }

        if (b.Length == 0)
        {
            var res = new List<AlignedPair>(a.Length);
            for (int i = 0; i < a.Length; i++) res.Add(new AlignedPair(a[i], null));
            return res;
        }

        if (a.Length == 1 || b.Length == 1)
            return SolveSmallByDp(a, b);

        int mid = a.Length / 2;

        ReadOnlySpan<char> aLeft = a[..mid];
        ReadOnlySpan<char> aRight = a[mid..];

        int[] leftCosts = ComputeLastRowCosts(aLeft, b);
        int[] rightCosts = ComputeLastRowCosts(ReverseSpan(aRight), ReverseSpan(b));

        int m = b.Length;
        int split = 0;
        int best = int.MaxValue;

        for (int j = 0; j <= m; j++)
        {
            int total = leftCosts[j] + rightCosts[m - j];
            if (total < best)
            {
                best = total;
                split = j;
            }
        }

        var left = Align(aLeft, b[..split]);
        var right = Align(aRight, b[split..]);

        left.AddRange(right);
        return left;
    }

    private static int[] ComputeLastRowCosts(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
    {
        int m = b.Length;
        int[] prev = new int[m + 1];
        int[] curr = new int[m + 1];

        for (int j = 0; j <= m; j++) prev[j] = j;

        for (int i = 1; i <= a.Length; i++)
        {
            curr[0] = i;
            char ca = a[i - 1];

            for (int j = 1; j <= m; j++)
            {
                char cb = b[j - 1];
                int cost = (ca == cb) ? 0 : 1;

                int del = prev[j] + 1;
                int ins = curr[j - 1] + 1;
                int sub = prev[j - 1] + cost;

                curr[j] = Math.Min(sub, Math.Min(del, ins));
            }

            var tmp = prev;
            prev = curr;
            curr = tmp;
        }

        return prev;
    }

    private static ReadOnlySpan<char> ReverseSpan(ReadOnlySpan<char> s)
    {
        char[] arr = s.ToArray();
        Array.Reverse(arr);
        return arr;
    }

    private static List<AlignedPair> SolveSmallByDp(ReadOnlySpan<char> a, ReadOnlySpan<char> b)
    {
        int n = a.Length;
        int m = b.Length;

        var dp = new int[n + 1, m + 1];
        for (int i = 0; i <= n; i++) dp[i, 0] = i;
        for (int j = 0; j <= m; j++) dp[0, j] = j;

        for (int i = 1; i <= n; i++)
        {
            char ca = a[i - 1];
            for (int j = 1; j <= m; j++)
            {
                char cb = b[j - 1];
                int cost = (ca == cb) ? 0 : 1;

                int del = dp[i - 1, j] + 1;
                int ins = dp[i, j - 1] + 1;
                int sub = dp[i - 1, j - 1] + cost;

                dp[i, j] = Math.Min(sub, Math.Min(del, ins));
            }
        }

        int x = n, y = m;
        var alignment = new List<AlignedPair>(n + m);

        while (x > 0 || y > 0)
        {
            if (x > 0 && y > 0)
            {
                int cost = (a[x - 1] == b[y - 1]) ? 0 : 1;
                int sub = dp[x - 1, y - 1] + cost;

                if (dp[x, y] == sub)
                {
                    alignment.Add(new AlignedPair(a[x - 1], b[y - 1]));
                    x--; y--;
                    continue;
                }
            }

            if (x > 0)
            {
                int del = dp[x - 1, y] + 1;
                if (dp[x, y] == del)
                {
                    alignment.Add(new AlignedPair(a[x - 1], null));
                    x--;
                    continue;
                }
            }

            alignment.Add(new AlignedPair(null, b[y - 1]));
            y--;
        }

        alignment.Reverse();
        return alignment;
    }

    private static int ComputeDistanceFromAlignment(IReadOnlyList<AlignedPair> align)
    {
        int d = 0;
        foreach (var p in align)
        {
            if (p.Source is null || p.Target is null) { d++; continue; }
            if (p.Source.Value != p.Target.Value) d++;
        }
        return d;
    }
}
