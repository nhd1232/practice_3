using NUnit.Framework;
using Moq;
using System;
using System.Collections.Generic;
using System.Globalization;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests;

[TestFixture]
public class MutationKillerTests_DuplicateChecker
{
    [Test]
    public void Compute_UsesSettingsFallbackDp_WhenRequestAlgorithmUnknown()
    {
        var request = new DistanceRequest
        {
            Algorithm = "unknown-alg",
            Input = new InputStrings { Source = "a", Target = "a" }
        };

        var settings = new Settings { Algorithm = AlgorithmKind.Dp };

        var fakeAlignment = new AlignmentResult(
            distance: 0,
            alignment: new List<AlignedPair> { new('a', 'a') }
        );

        var dpMock = new Mock<IStringDistance>();
        dpMock.SetupGet(x => x.Name).Returns("dp");
        dpMock.Setup(x => x.Compute("a", "a")).Returns(fakeAlignment);

        var hbStrict = new Mock<IStringDistance>(MockBehavior.Strict);
        hbStrict.SetupGet(x => x.Name).Returns("hirschberg");

        var engine = new LevenshteinEngine(dpMock.Object, hbStrict.Object);

        var res = engine.Compute(request, settings);

        Assert.That(res.Algorithm, Is.EqualTo("dp"));
        dpMock.Verify(x => x.Compute("a", "a"), Times.Once);
    }

    [Test]
    public void Compute_UsesSettingsFallbackHirschberg_WhenRequestAlgorithmUnknown()
    {
        var request = new DistanceRequest
        {
            Algorithm = "unknown-alg",
            Input = new InputStrings { Source = "a", Target = "a" }
        };

        var settings = new Settings { Algorithm = AlgorithmKind.Hirschberg };

        var fakeAlignment = new AlignmentResult(
            distance: 0,
            alignment: new List<AlignedPair> { new('a', 'a') }
        );

        var dpStrict = new Mock<IStringDistance>(MockBehavior.Strict);
        dpStrict.SetupGet(x => x.Name).Returns("dp");

        var hbMock = new Mock<IStringDistance>();
        hbMock.SetupGet(x => x.Name).Returns("hirschberg");
        hbMock.Setup(x => x.Compute("a", "a")).Returns(fakeAlignment);

        var engine = new LevenshteinEngine(dpStrict.Object, hbMock.Object);

        var res = engine.Compute(request, settings);

        Assert.That(res.Algorithm, Is.EqualTo("hirschberg"));
        hbMock.Verify(x => x.Compute("a", "a"), Times.Once);
    }

    [Test]
    public void BuildOperations_IgnoresNullNullPair()
    {
        var alignment = new List<AlignedPair>
        {
            new(null, null)
        };

        var ops = LevenshteinEngine.BuildOperationsFromAlignment(alignment);

        Assert.That(ops, Has.Count.EqualTo(0));
        Assert.That(EditScriptApplier.Apply("ab", ops), Is.EqualTo("ab"));
    }

    [Test]
    public void Compute_ResultInput_EchoesSourceAndTarget()
    {
        var engine = new LevenshteinEngine();

        const string s = "ab";
        const string t = "ac";

        var res = engine.Compute(s, t, AlgorithmKind.Dp);

        Assert.That(res.Input, Is.Not.Null);
        Assert.That(res.Input.Source, Is.EqualTo(s));
        Assert.That(res.Input.Target, Is.EqualTo(t));
    }

    [Test]
    public void Compute_Timestamp_IsSortableInvariantFormat()
    {
        var engine = new LevenshteinEngine();

        var res = engine.Compute("a", "a", AlgorithmKind.Dp);

        Assert.That(res.Timestamp, Is.Not.Null.And.Not.Empty);

        Assert.Multiple(() =>
        {
            Assert.That(res.Timestamp.Length, Is.EqualTo(19));
            Assert.That(res.Timestamp[10], Is.EqualTo('T'));
        });

        var ok = DateTime.TryParseExact(
            res.Timestamp,
            "s",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out _);

        Assert.That(ok, Is.True, "Метка времени должна быть читаемой и иметь формат 's' при использовании InvariantCulture.");
    }
}
