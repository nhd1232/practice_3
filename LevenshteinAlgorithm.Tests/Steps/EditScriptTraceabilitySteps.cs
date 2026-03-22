using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using NUnit.Framework;
using Reqnroll;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests.Steps;

[Binding]
public sealed class EditScriptTraceabilitySteps
{
    private string _source = "";
    private readonly List<AlignedPair> _alignment = new();
    private List<EditOperation> _ops = new();
    private string? _rebuilt;
    private Exception? _applyException;

    [Given(@"source строка равна ""(.*)""")]
    public void GivenSourceString(string source)
    {
        _source = source ?? "";
        _alignment.Clear();
        _ops = new List<EditOperation>();
        _rebuilt = null;
        _applyException = null;
    }

    [Given(@"выравнивание символов имеет вид:")]
    public void GivenAlignment(Table table)
    {
        _alignment.Clear();

        foreach (var row in table.Rows)
        {
            string s = row["source"];
            string t = row["target"];

            char? sc = string.IsNullOrEmpty(s) ? (char?)null : s[0];
            char? tc = string.IsNullOrEmpty(t) ? (char?)null : t[0];

            _alignment.Add(new AlignedPair(sc, tc));
        }
    }

    [When(@"движок строит список edit operations")]
    public void WhenEngineBuildsEditOps()
    {
        _ops = LevenshteinEngine.BuildOperationsFromAlignment(_alignment);
    }

    [When(@"модуль EditScriptApplier применяет операции к source строке")]
    public void WhenApplierAppliesOps()
    {
        try
        {
            _rebuilt = EditScriptApplier.Apply(_source, _ops);
            _applyException = null;
        }
        catch (Exception ex)
        {
            _applyException = ex;
        }
    }

    [Then(@"восстановленная строка равна ""(.*)""")]
    public void ThenRebuiltIs(string expected)
    {
        Assert.That(_applyException, Is.Null, _applyException?.Message);
        Assert.That(_rebuilt, Is.EqualTo(expected));
    }

    [Then(@"список операций равен:")]
    public void ThenOpsEqual(Table table)
    {
        var expected = new List<(string op, int pos, string? from, string? to)>();

        foreach (var row in table.Rows)
        {
            string op = row["op"];
            int pos = int.Parse(row["pos"], CultureInfo.InvariantCulture);

            string fromCell = row["from"];
            string toCell = row["to"];

            string? from = string.IsNullOrEmpty(fromCell) ? null : fromCell;
            string? to = string.IsNullOrEmpty(toCell) ? null : toCell;

            expected.Add((op, pos, from, to));
        }

        Assert.That(_ops.Count, Is.EqualTo(expected.Count), "Число операций не совпало.");

        for (int i = 0; i < expected.Count; i++)
        {
            Assert.That(_ops[i].Op, Is.EqualTo(expected[i].op), $"op[{i}]");
            Assert.That(_ops[i].Pos, Is.EqualTo(expected[i].pos), $"pos[{i}]");
            Assert.That(_ops[i].From, Is.EqualTo(expected[i].from), $"from[{i}]");
            Assert.That(_ops[i].To, Is.EqualTo(expected[i].to), $"to[{i}]");
        }
    }

    [Then(@"в списке операций нет неизвестной команды")]
    public void ThenNoUnknownOp()
    {
        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "replace", "delete", "insert" };
        Assert.That(_ops.All(o => allowed.Contains(o.Op)), Is.True, "Найдена неизвестная команда в ops.");
    }

    [Given(@"список операций содержит операцию:")]
    public void GivenOpsContainsOperation(Table table)
    {
        _ops = new List<EditOperation>();

        foreach (var row in table.Rows)
        {
            string op = row["op"];
            int pos = int.Parse(row["pos"], CultureInfo.InvariantCulture);

            string fromCell = row["from"];
            string toCell = row["to"];

            string? from = string.IsNullOrEmpty(fromCell) ? null : fromCell;
            string? to = string.IsNullOrEmpty(toCell) ? null : toCell;

            _ops.Add(new EditOperation { Op = op, Pos = pos, From = from, To = to });
        }
    }

    [Then(@"возникает ошибка применения сценария правок")]
    public void ThenApplyErrorOccurs()
    {
        Assert.That(_applyException, Is.Not.Null, "Ожидалась ошибка, но применения прошло успешно.");
    }

    [Then(@"причина ошибки связана с неизвестной операцией")]
    public void ThenReasonIsUnknownOperation()
    {
        Assert.That(_applyException, Is.Not.Null);
        Assert.That(_applyException, Is.TypeOf<InvalidOperationException>());
        Assert.That(_applyException!.Message, Does.Contain("Неизвестная операция"));
    }
}