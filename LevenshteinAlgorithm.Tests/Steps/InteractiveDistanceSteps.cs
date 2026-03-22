using System;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Reqnroll;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests.Steps;

[Binding]
[Scope(Feature = "Интерактивное вычисление расстояния")]
public sealed class InteractiveDistanceSteps
{
    private readonly Settings _settings = new();
    private readonly LevenshteinEngine _engine = new();

    private string _source = "";
    private string _target = "";
    private MatchResult? _result;
    private string _output = "";

    [Given(@"приложение запущено в режиме консольного меню")]
    public void GivenAppIsInMenu()
    {
        _output = "";
        _source = "";
        _target = "";
        _result = null;
        // Settings по умолчанию уже есть
    }

    [Given(@"в настройках выбран алгоритм ""(.*)""")]
    public void GivenAlgorithmSelected(string alg)
    {
        _settings.Algorithm = AlgorithmKindParser.ParseOrDefault(alg, _settings.Algorithm);
    }

    [When(@"пользователь выбирает пункт меню ""(.*)""")]
    public void WhenUserSelectsMenuItem(string item)
    {
        // В BDD-слое мы не дергаем приватный Program.RunMenu().
        // Интерпретируем "1" как переход в режим вычисления для двух строк.
        Assert.That(item, Is.EqualTo("1").Or.EqualTo("3").Or.EqualTo("2").Or.EqualTo("4").Or.EqualTo("0"));
    }

    [When(@"пользователь вводит source ""(.*)""")]
    public void WhenUserEntersSource(string source) => _source = source ?? "";

    [When(@"пользователь вводит target ""(.*)""")]
    public void WhenUserEntersTarget(string target) => _target = target ?? "";

    [When(@"пользователь подтверждает вычисление")]
    public void WhenUserConfirmsComputation()
    {
        _result = _engine.Compute(_source, _target, _settings.Algorithm);
        _output = RenderHuman(_result);
    }

    [Then(@"система показывает расстояние (\d+)")]
    public void ThenSystemShowsDistance(int expected)
    {
        Assert.That(_result, Is.Not.Null);
        Assert.That(_result!.Distance, Is.EqualTo(expected));
        Assert.That(_output, Does.Contain($"Distance: {expected}"));
    }

    [Then(@"система показывает алгоритм ""(.*)""")]
    public void ThenSystemShowsAlgorithm(string expected)
    {
        Assert.That(_result, Is.Not.Null);
        Assert.That(_result!.Algorithm, Is.EqualTo(expected));
        Assert.That(_output, Does.Contain($"Algorithm: {expected}"));
    }

    [Then(@"система показывает непустой список операций редактирования")]
    public void ThenSystemShowsNonEmptyOps()
    {
        Assert.That(_result, Is.Not.Null);
        Assert.That(_result!.Operations, Is.Not.Null);
        Assert.That(_result.Operations.Count, Is.GreaterThan(0));
    }

    [Then(@"система не выводит сообщение ""(.*)""")]
    public void ThenSystemDoesNotShowMessage(string msg)
    {
        Assert.That(_output, Does.Not.Contain(msg));
    }

    [Then(@"система показывает строку ""(.*)""")]
    public void ThenSystemShowsLine(string line)
    {
        Assert.That(_output, Does.Contain(line));
    }

    [Then(@"список операций пуст")]
    public void ThenOperationsEmpty()
    {
        Assert.That(_result, Is.Not.Null);
        Assert.That(_result!.Operations.Count, Is.EqualTo(0));
    }

    [Then(@"система показывает строку восстановления ""(.*)""")]
    public void ThenSystemShowsRebuild(string expected)
    {
        Assert.That(_result, Is.Not.Null);

        // Проверяем восстановление через реальный аплайер
        string rebuilt = EditScriptApplier.Apply(_source, _result!.Operations);
        Assert.That(rebuilt, Is.EqualTo(expected));

        // И то, что это отображается в "человеческом" выводе
        Assert.That(_output, Does.Contain($"Rebuild check: \"{expected}\""));
    }

    private static string RenderHuman(MatchResult r)
    {
        var sb = new StringBuilder();
        sb.AppendLine($"Input: \"{r.Input.Source}\" -> \"{r.Input.Target}\"");
        sb.AppendLine($"Distance: {r.Distance}");
        sb.AppendLine($"Algorithm: {r.Algorithm}");
        sb.AppendLine("Operations:");

        if (r.Operations.Count == 0)
        {
            sb.AppendLine("  (none)");
        }
        else
        {
            foreach (var op in r.Operations)
                sb.AppendLine($"  {op.Op} pos={op.Pos} from='{op.From}' to='{op.To}'");
        }

        try
        {
            string rebuilt = EditScriptApplier.Apply(r.Input.Source, r.Operations);
            sb.AppendLine($"Rebuild check: \"{rebuilt}\"");
        }
        catch {  }

        return sb.ToString();
    }
}