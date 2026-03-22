using NUnit.Framework;
using Moq;
using System.Collections.Generic;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests;

[TestFixture]
public class MockingTests
{
    private sealed class StubDistance : IStringDistance
    {
        public string Name => "stub";
        private readonly AlignmentResult _result;
        public StubDistance(AlignmentResult result) => _result = result;
        public AlignmentResult Compute(string source, string target) => _result;
    }

    private sealed class SpyDistance : IStringDistance
    {
        public string Name => "spy";
        public readonly List<(string s, string t)> Calls = new();
        private readonly AlignmentResult _result;
        public SpyDistance(AlignmentResult result) => _result = result;
        public AlignmentResult Compute(string source, string target)
        {
            Calls.Add((source, target));
            return _result;
        }
    }

    [Test]
    public void Engine_UsesDp_WhenAlgorithmIsDp_MoqMock_VerifyCalled()
    {
        var fakeAlignment = new AlignmentResult(
            distance: 0,
            alignment: new List<AlignedPair> { new('a', 'a') }
        );

        var dpMock = new Mock<IStringDistance>();
        dpMock.SetupGet(x => x.Name).Returns("dp");
        dpMock.Setup(x => x.Compute(It.IsAny<string>(), It.IsAny<string>()))
              .Returns(fakeAlignment);

        var hbStrict = new Mock<IStringDistance>(MockBehavior.Strict);
        hbStrict.SetupGet(x => x.Name).Returns("hirschberg");

        var engine = new LevenshteinEngine(dpMock.Object, hbStrict.Object);

        var res = engine.Compute("a", "a", AlgorithmKind.Dp);

        dpMock.Verify(x => x.Compute("a", "a"), Times.Once);

        Assert.That(res.Algorithm, Is.EqualTo("dp"));
        Assert.That(res.Distance, Is.EqualTo(0));
    }


    [Test]
    public void Engine_CallsSpyDistance_WithSameInputs()
    {
        var alignment = new AlignmentResult(1, new List<AlignedPair> { new('a', null) });
        var spy = new SpyDistance(alignment);
        var stub = new StubDistance(alignment);

        var engine = new LevenshteinEngine(dp: spy, hirschberg: stub);

        var res = engine.Compute("a", "", AlgorithmKind.Dp);

        Assert.That(spy.Calls, Has.Count.EqualTo(1));
        Assert.That(spy.Calls[0].s, Is.EqualTo("a"));
        Assert.That(spy.Calls[0].t, Is.EqualTo(""));

        Assert.That(res.Distance, Is.EqualTo(1));
        Assert.That(EditScriptApplier.Apply("a", res.Operations), Is.EqualTo(""));
    }
}
