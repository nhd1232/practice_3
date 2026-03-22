using LevenshteinAlgorithm.Fuzzing;
using WinSharpFuzz;

namespace LevenshteinAlgorithm.Fuzzing.Dp;

internal static class Program
{
    private static void Main()
    {
        Fuzzer.LibFuzzer.Run(data =>
        {
            var (source, target) = FuzzInput.ReadLinePair(data, maxChars: 64);
            var algorithm = new global::LevenshteinAlgorithm.LevenshteinDp();
            _ = algorithm.Compute(source, target);
        });
    }
}
