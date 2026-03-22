using NUnit.Framework;
using System;
using System.Collections.Generic;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests;

[TestFixture]
public class NegativeTests_EditScriptApplier
{
    [Test]
    public void Apply_Throws_OnUnknownOperation()
    {
        var ops = new List<EditOperation>
        {
            new() { Op = "swap", Pos = 0, From = "a", To = "b" }
        };

        Assert.Throws<InvalidOperationException>(() => EditScriptApplier.Apply("a", ops));
    }

    [Test]
    public void Apply_Throws_OnOutOfRangeDelete()
    {
        var ops = new List<EditOperation>
        {
            new() { Op = "delete", Pos = 99, From = "x" }
        };

        Assert.Throws<ArgumentOutOfRangeException>(() => EditScriptApplier.Apply("abc", ops));
    }

    [Test]
    public void Apply_Throws_OnInsertMissingTo()
    {
        var ops = new List<EditOperation>
        {
            new() { Op = "insert", Pos = 0, To = null }
        };

        Assert.Throws<InvalidOperationException>(() => EditScriptApplier.Apply("", ops));
    }
}
