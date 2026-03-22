using NUnit.Framework;
using Reqnroll;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests.Steps;

[Binding]
[Scope(Feature = "Выбор алгоритма и резервное значение из настроек")]
public sealed partial class AlgorithmSelectionSteps
{
    private readonly Settings _settings = new();
    private readonly LevenshteinEngine _engine = new();

    private DistanceRequest? _request;
    private MatchResult? _result;

    private AlgorithmKind _fallback;
    private AlgorithmKind _parsed;

    [Given(@"приложение хранит текущий алгоритм в объекте Settings")]
    public void GivenAppStoresCurrentAlgorithm()
    {
        Assert.That(_settings, Is.Not.Null);
    }

    [Given(@"текущий алгоритм в настройках равен ""(.*)""")]
    public void GivenCurrentAlgorithmIs(string alg)
    {
        _settings.Algorithm = AlgorithmKindParser.ParseOrDefault(alg, _settings.Algorithm);
    }

    [When(@"пользователь выбирает пункт меню ""(.*)""")]
    public void WhenUserSelectsMenuItem(string item)
    {
        Assert.That(item, Is.EqualTo("3"));
    }

    [When(@"вводит значение ""(.*)""")]
    public void WhenUserEntersAlgorithmValue(string value)
    {
        _settings.Algorithm = AlgorithmKindParser.ParseOrDefault(value, _settings.Algorithm);
    }

    [Then(@"текущий алгоритм в настройках становится ""(.*)""")]
    public void ThenAlgorithmBecomes(string expected)
    {
        Assert.That(_settings.Algorithm.ToJsonName(), Is.EqualTo(expected));
    }

    [Then(@"следующее вычисление выполняется алгоритмом ""(.*)""")]
    public void ThenNextComputeUses(string expected)
    {
        var r = _engine.Compute("a", "a", _settings.Algorithm);
        Assert.That(r.Algorithm, Is.EqualTo(expected));
    }

    [Given(@"входной запрос содержит algorithm ""(.*)""")]
    public void GivenRequestHasAlgorithm(string alg)
    {
        _request ??= new DistanceRequest { Input = new InputStrings() };
        _request.Algorithm = alg;
    }

    [Given(@"входной запрос содержит source ""(.*)"" и target ""(.*)""")]
    public void GivenRequestHasStrings(string source, string target)
    {
        _request ??= new DistanceRequest { Input = new InputStrings() };
        _request.Input.Source = source;
        _request.Input.Target = target;
    }

    [When(@"движок вычисляет расстояние по запросу")]
    public void WhenEngineComputesByRequest()
    {
        Assert.That(_request, Is.Not.Null);
        _result = _engine.Compute(_request!, _settings);
    }

    [Then(@"результирующий algorithm равен ""(.*)""")]
    public void ThenResultAlgorithmIs(string expected)
    {
        Assert.That(_result, Is.Not.Null);
        Assert.That(_result!.Algorithm, Is.EqualTo(expected));
    }

    [Then(@"расстояние равно (\d+)")]
    public void ThenDistanceIs(int expected)
    {
        Assert.That(_result, Is.Not.Null);
        Assert.That(_result!.Distance, Is.EqualTo(expected));
    }

    [Then(@"запрос не отклоняется только из-за неизвестного имени алгоритма")]
    public void ThenRequestNotRejected()
    {
        Assert.That(_result, Is.Not.Null);
        // если бы отклонился — был бы exception и test бы упал раньше.

    }

    [Given(@"fallback алгоритм равен ""(.*)""")]
    public void GivenFallbackAlgorithm(string fallback)
    {
        _fallback = AlgorithmKindParser.ParseOrDefault(fallback, AlgorithmKind.Hirschberg);
    }

    [When(@"парсер обрабатывает значение ""(.*)""")]
    public void WhenParserParses(string input)
    {
        _parsed = AlgorithmKindParser.ParseOrDefault(input, _fallback);
    }

    [Then(@"выбранный алгоритм равен ""(.*)""")]
    public void ThenParsedAlgorithmIs(string expected)
    {
        Assert.That(_parsed.ToJsonName(), Is.EqualTo(expected));
    }
}



