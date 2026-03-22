using NUnit.Framework;
using System.Collections.Generic;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests;

[TestFixture]
public class StructuralTests_BuildOperations_StatementAndBranch
{
    [Test]
    public void BuildOperations_EmptyAlignment_ReturnsEmpty_AndCoversReturn()
    {
        var alignment = new List<AlignedPair>();

        var ops = LevenshteinEngine.BuildOperationsFromAlignment(alignment);

        Assert.That(ops, Is.Not.Null);
        Assert.That(ops, Has.Count.EqualTo(0));
    }

    [Test]
    public void BuildOperations_MatchBranch_IncrementsPos_AndAddsNothing()
    {
        var alignment = new List<AlignedPair>
        {
            new('a','a'),
            new('b','b'),
        };

        var ops = LevenshteinEngine.BuildOperationsFromAlignment(alignment);

        Assert.That(ops, Has.Count.EqualTo(0));
    }

    [Test]
    public void BuildOperations_ReplaceBranch_AddsReplace_WithCorrectPos_AndPosIncrements()
    {
        var alignment = new List<AlignedPair>
        {
            new('a','a'),
            new('b','c'),
        };

        var ops = LevenshteinEngine.BuildOperationsFromAlignment(alignment);

        Assert.That(ops, Has.Count.EqualTo(1));
        Assert.That(ops[0].Op, Is.EqualTo("replace"));
        Assert.That(ops[0].Pos, Is.EqualTo(1));
        Assert.That(ops[0].From, Is.EqualTo("b"));
        Assert.That(ops[0].To, Is.EqualTo("c"));

        Assert.That(EditScriptApplier.Apply("ab", ops), Is.EqualTo("ac"));
    }

    [Test]
    public void BuildOperations_DeleteBranch_AddsDelete_WithCorrectPos_AndPosDoesNotIncrement()
    {
        var alignment = new List<AlignedPair>
        {
            new('a','a'),
            new('b', null),
            new('c','d'),
        };

        var ops = LevenshteinEngine.BuildOperationsFromAlignment(alignment);

        Assert.That(ops, Has.Count.EqualTo(2));

        Assert.That(ops[0].Op, Is.EqualTo("delete"));
        Assert.That(ops[0].Pos, Is.EqualTo(1));
        Assert.That(ops[0].From, Is.EqualTo("b"));
        Assert.That(ops[0].To, Is.Null);

        Assert.That(ops[1].Op, Is.EqualTo("replace"));
        Assert.That(ops[1].Pos, Is.EqualTo(1));
        Assert.That(ops[1].From, Is.EqualTo("c"));
        Assert.That(ops[1].To, Is.EqualTo("d"));

        Assert.That(EditScriptApplier.Apply("abc", ops), Is.EqualTo("ad"));
    }

    [Test]
    public void BuildOperations_InsertBranch_AddsInsert_WithCorrectPos_AndPosIncrements()
    {
        var alignment = new List<AlignedPair>
        {
            new('a','a'),
            new(null,'x'),
            new('b','b'),
        };

        var ops = LevenshteinEngine.BuildOperationsFromAlignment(alignment);

        Assert.That(ops, Has.Count.EqualTo(1));
        Assert.That(ops[0].Op, Is.EqualTo("insert"));
        Assert.That(ops[0].Pos, Is.EqualTo(1));
        Assert.That(ops[0].From, Is.Null);
        Assert.That(ops[0].To, Is.EqualTo("x"));

        Assert.That(EditScriptApplier.Apply("ab", ops), Is.EqualTo("axb"));
    }

    [Test]
    public void BuildOperations_BothNullPair_DoesNotAddOperation_AndProcessingContinues()
    {
        var alignment = new List<AlignedPair>
    {
        new('a', 'a'),
        new(null, null),
        new('b', 'c'),
    };

        var ops = LevenshteinEngine.BuildOperationsFromAlignment(alignment);

        Assert.That(ops, Has.Count.EqualTo(1));
        Assert.That(ops[0].Op, Is.EqualTo("replace"));
        Assert.That(ops[0].Pos, Is.EqualTo(1));
        Assert.That(ops[0].From, Is.EqualTo("b"));
        Assert.That(ops[0].To, Is.EqualTo("c"));

        Assert.That(EditScriptApplier.Apply("ab", ops), Is.EqualTo("ac"));
    }

    [Test]
    public void BuildOperations_AllBranchesInOnePass_CoversAllStatementsAndContinues()
    {
        var alignment = new List<AlignedPair>
        {
            new('a','a'),
            new('b','c'),
            new('d', null),
            new(null,'x'),
        };

        var ops = LevenshteinEngine.BuildOperationsFromAlignment(alignment);

        Assert.That(ops, Has.Count.EqualTo(3));

        Assert.That(ops[0].Op, Is.EqualTo("replace"));
        Assert.That(ops[0].Pos, Is.EqualTo(1));
        Assert.That(ops[0].From, Is.EqualTo("b"));
        Assert.That(ops[0].To, Is.EqualTo("c"));

        Assert.That(ops[1].Op, Is.EqualTo("delete"));
        Assert.That(ops[1].Pos, Is.EqualTo(2));
        Assert.That(ops[1].From, Is.EqualTo("d"));
        Assert.That(ops[1].To, Is.Null);

        Assert.That(ops[2].Op, Is.EqualTo("insert"));
        Assert.That(ops[2].Pos, Is.EqualTo(2));
        Assert.That(ops[2].From, Is.Null);
        Assert.That(ops[2].To, Is.EqualTo("x"));

        Assert.That(EditScriptApplier.Apply("abd", ops), Is.EqualTo("acx"));
    }
}
