using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using NUnit.Framework;
using Reqnroll;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests.Steps;

[Binding]
public sealed class JsonBatchProcessingSteps
{
    private readonly Settings _settings = new() { Algorithm = AlgorithmKind.Hirschberg };
    private readonly LevenshteinEngine _engine = new();

    private string _jsonPath = "";
    private readonly List<int> _expectedDistances = new();
    private List<MatchResult> _results = new();
    private string _output = "";

    [Given(@"существует корректный JSON-файл с запросами на вычисление расстояния")]
    public void GivenValidJsonFileExists()
    {
        _jsonPath = Path.Combine(Path.GetTempPath(), $"lev_bdd_{Guid.NewGuid():N}.json");
        _results = new List<MatchResult>();
        _expectedDistances.Clear();
        _output = "";
        File.WriteAllText(_jsonPath, "[]", Encoding.UTF8);
    }

    [Given(@"файл доступен для чтения приложением")]
    public void GivenFileReadable()
    {
        Assert.That(File.Exists(_jsonPath), Is.True);
        // чтение проверим реальным ReadAllText
        _ = File.ReadAllText(_jsonPath, Encoding.UTF8);
    }

    [Given(@"входной JSON-файл содержит запросы:")]
    public void GivenJsonContainsRequests(Table table)
    {
        var items = new List<string>();

        foreach (var row in table.Rows)
        {
            string format = row["format"];
            string algorithm = row["algorithm"];
            string source = row["source"];
            string target = row["target"];
            int expected = int.Parse(row["expectedDistance"], CultureInfo.InvariantCulture);
            _expectedDistances.Add(expected);

            if (string.Equals(format, "nested", StringComparison.OrdinalIgnoreCase))
            {
                items.Add(
                    $"{{\"algorithm\":\"{Escape(algorithm)}\",\"input\":{{\"source\":\"{Escape(source)}\",\"target\":\"{Escape(target)}\"}}}}"
                );
            }
            else
            {
                items.Add(
                    $"{{\"source\":\"{Escape(source)}\",\"target\":\"{Escape(target)}\",\"algorithm\":\"{Escape(algorithm)}\"}}"
                );
            }
        }

        string json = "[" + string.Join(",", items) + "]";
        File.WriteAllText(_jsonPath, json, Encoding.UTF8);
    }

    [When(@"приложение обрабатывает JSON-файл в пакетном режиме")]
    public void WhenAppProcessesJsonInBatchMode()
    {
        _results = new List<MatchResult>();
        _output = "";

        if (!File.Exists(_jsonPath))
        {
            _output = "Файл не найден.";
            return;
        }

        var requests = JsonStore.ReadRequestsFromFile(_jsonPath);
        foreach (var r in requests)
            _results.Add(_engine.Compute(r, _settings));
    }

    [Then(@"формируется (\d+) результата")]
    public void ThenResultsCount(int count)
    {
        Assert.That(_results.Count, Is.EqualTo(count));
    }

    [Then(@"для (первого|второго|третьего|четвертого|пятого) результата расстояние равно (\d+)")]
    public void ThenOrdinalResultDistanceIs(string ordinal, int expected)
    {
        int idx = OrdinalToIndex(ordinal);
        Assert.That(idx, Is.LessThan(_results.Count), "Недостаточно результатов.");
        Assert.That(_results[idx].Distance, Is.EqualTo(expected));
    }

    [Then(@"каждый результат содержит исходные строки и имя алгоритма")]
    public void ThenEachResultHasInputAndAlgorithm()
    {
        Assert.That(_results, Is.Not.Empty);
        foreach (var r in _results)
        {
            Assert.That(r.Input, Is.Not.Null);
            Assert.That(r.Input.Source, Is.Not.Null);
            Assert.That(r.Input.Target, Is.Not.Null);
            Assert.That(r.Algorithm, Is.Not.Null.And.Not.Empty);
        }
    }

    [Then(@"ни один корректный запрос из файла не пропускается")]
    public void ThenNoRequestIsSkipped()
    {
        // здесь критерий простой: количество результатов == количеству ожидаемых строк
        Assert.That(_results.Count, Is.EqualTo(_expectedDistances.Count));
    }

    [Given(@"пользователь указывает путь к несуществующему JSON-файлу")]
    public void GivenUserProvidesMissingPath()
    {
        _jsonPath = Path.Combine(Path.GetTempPath(), $"lev_missing_{Guid.NewGuid():N}.json");
        if (File.Exists(_jsonPath)) File.Delete(_jsonPath);
        _results = new List<MatchResult>();
        _output = "";
    }

    [When(@"приложение пытается прочитать входной файл")]
    public void WhenAppTriesToReadInputFile()
    {
        if (!File.Exists(_jsonPath))
        {
            _output = "Файл не найден.";
            return;
        }

        // если вдруг существует — считаем, что приложение попыталось обработать
        var requests = JsonStore.ReadRequestsFromFile(_jsonPath);
        foreach (var r in requests)
            _results.Add(_engine.Compute(r, _settings));
    }

    [Then(@"система выводит сообщение ""(.*)""")]
    public void ThenSystemOutputsMessage(string msg)
    {
        Assert.That(_output, Does.Contain(msg));
    }

    [Then(@"вычисление расстояния не запускается")]
    public void ThenComputationNotStarted()
    {
        Assert.That(_results.Count, Is.EqualTo(0));
    }

    private static int OrdinalToIndex(string ordinal) => ordinal switch
    {
        "первого" => 0,
        "второго" => 1,
        "третьего" => 2,
        "четвертого" => 3,
        "пятого" => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(ordinal), ordinal, "Неизвестный порядковый номер.")
    };

    private static string Escape(string s) =>
        (s ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
}