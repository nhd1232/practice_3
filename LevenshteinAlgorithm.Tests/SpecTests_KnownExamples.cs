using NUnit.Framework;
using System.Collections.Generic;

namespace LevenshteinAlgorithm.Tests;

[TestFixture]
public class SpecTests_KnownExamples
{
    private static IEnumerable<TestCaseData> Cases()
    {
        yield return new TestCaseData("", "", 0);
        yield return new TestCaseData("", "a", 1);
        yield return new TestCaseData("a", "b", 1);
        yield return new TestCaseData("a", "ab", 1);
        yield return new TestCaseData("ab", "", 2);
        yield return new TestCaseData("abc", "yabd", 2);
        yield return new TestCaseData("", "коты", 4);
        yield return new TestCaseData("", "xyz", 3);
        yield return new TestCaseData("кот", "код", 1);
    }

    [TestCaseSource(nameof(Cases))]
    public void Distance_IsExpected_ForBothAlgorithms(string source, string target, int expected)
    {
        var engine = new LevenshteinAlgorithm.LevenshteinEngine();

        var dp = engine.Compute(source, target, LevenshteinAlgorithm.AlgorithmKind.Dp);
        var hb = engine.Compute(source, target, LevenshteinAlgorithm.AlgorithmKind.Hirschberg);

        Assert.Multiple(() =>
        {
            Assert.That(dp.Distance, Is.EqualTo(expected));
            Assert.That(hb.Distance, Is.EqualTo(expected));

            Assert.IsNotNull(dp.Operations);
            Assert.IsNotNull(hb.Operations);

            Assert.That(dp.Operations, Has.Count.EqualTo(expected));
            Assert.That(hb.Operations, Has.Count.EqualTo(expected));
        });

        var dpRebuilt = LevenshteinAlgorithm.EditScriptApplier.Apply(source, dp.Operations);
        var hbRebuilt = LevenshteinAlgorithm.EditScriptApplier.Apply(source, hb.Operations);

        Assert.AreEqual(target, dpRebuilt);
        Assert.AreEqual(target, hbRebuilt);
    }
}
