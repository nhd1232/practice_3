using NUnit.Framework;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests;

[TestFixture]
public class AlgorithmKindParserTests
{
    [TestCase(null, AlgorithmKind.Dp, AlgorithmKind.Dp)]
    [TestCase("", AlgorithmKind.Hirschberg, AlgorithmKind.Hirschberg)]
    [TestCase("   ", AlgorithmKind.Dp, AlgorithmKind.Dp)]
    [TestCase("dp", AlgorithmKind.Hirschberg, AlgorithmKind.Dp)]
    [TestCase("DP", AlgorithmKind.Hirschberg, AlgorithmKind.Dp)]
    [TestCase(" dynamic ", AlgorithmKind.Hirschberg, AlgorithmKind.Dp)]
    [TestCase("динамика", AlgorithmKind.Hirschberg, AlgorithmKind.Dp)]
    [TestCase("matrix", AlgorithmKind.Hirschberg, AlgorithmKind.Dp)]
    [TestCase("hirschberg", AlgorithmKind.Dp, AlgorithmKind.Hirschberg)]
    [TestCase("ХИРШБЕРГ", AlgorithmKind.Dp, AlgorithmKind.Hirschberg)]
    [TestCase("unknown", AlgorithmKind.Dp, AlgorithmKind.Dp)]
    public void ParseOrDefault_ReturnsExpected(string? input, AlgorithmKind fallback, AlgorithmKind expected)
    {
        var actual = AlgorithmKindParser.ParseOrDefault(input, fallback);
        Assert.That(actual, Is.EqualTo(expected));
    }

    [TestCase(AlgorithmKind.Dp, "dp")]
    [TestCase(AlgorithmKind.Hirschberg, "hirschberg")]
    public void ToJsonName_ReturnsExpected(AlgorithmKind kind, string expected)
    {
        Assert.That(kind.ToJsonName(), Is.EqualTo(expected));
    }
}
