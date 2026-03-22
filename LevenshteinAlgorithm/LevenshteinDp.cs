using System;
using System.Collections.Generic;

namespace LevenshteinAlgorithm;

public sealed class LevenshteinDp : IStringDistance
{
    public string Name => "dp";

    public AlignmentResult Compute(string source, string target)
    {
        source ??= string.Empty;
        target ??= string.Empty;

        int n = source.Length;
        int m = target.Length;

        var dp = new int[n + 1, m + 1];

        for (int i = 0; i <= n; i++) dp[i, 0] = i;
        for (int j = 0; j <= m; j++) dp[0, j] = j;

        for (int i = 1; i <= n; i++)
        {
            char a = source[i - 1];
            for (int j = 1; j <= m; j++)
            {
                char b = target[j - 1];
                int cost = (a == b) ? 0 : 1;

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
                int cost = (source[x - 1] == target[y - 1]) ? 0 : 1;
                int sub = dp[x - 1, y - 1] + cost;

                if (dp[x, y] == sub)
                {
                    alignment.Add(new AlignedPair(source[x - 1], target[y - 1]));
                    x--; y--;
                    continue;
                }
            }

            if (x > 0)
            {
                int del = dp[x - 1, y] + 1;
                if (dp[x, y] == del)
                {
                    alignment.Add(new AlignedPair(source[x - 1], null));
                    x--;
                    continue;
                }
            }

            #if FUZZING_BUGS
            alignment.Add(new AlignedPair(null, source[y - 1]));
            #else
            alignment.Add(new AlignedPair(null, target[y - 1]));
            #endif
            y--;
        }

        alignment.Reverse();
        return new AlignmentResult(dp[n, m], alignment);
    }
}
