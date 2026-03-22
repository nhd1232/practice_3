using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using Reqnroll;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests.Steps;

[Binding]
public sealed partial class AlgorithmComparisonLoadSteps
{
    // Ограничение effective-size для автоматизированного прогона,
    // чтобы DP-матрица не превышала разумный объём памяти.
    private const int MaxAutoLen = 2048;
    private const long DpMemoryGuardBytes = 256L * 1024 * 1024;
    private readonly LevenshteinEngine _engine = new();

    private readonly List<string> _unitTestsMentioned = new();
    private bool _measureTimes;
    private bool _measureMemory;
    private TimeSpan _budget = TimeSpan.FromMinutes(30);

    private readonly List<ExperimentCase> _preliminaryCases = new();
    private readonly List<ExperimentLogEntry> _journal = new();

    private ExperimentCase? _currentCase;
    private string _source = "";
    private string _target = "";
    private MatchResult? _dp;
    private MatchResult? _hb;

    private long _memEstimateDp;
    private long _memEstimateHb;


    private sealed record ExperimentCase(
        string Family, string Alphabet,
        int SourceLen, int TargetLen,
        double MutationRate);

    private sealed record ExperimentLogEntry(
        string CaseId,
        bool Executed,
        int RequestedSourceLen,
        int RequestedTargetLen,
        int EffectiveSourceLen,
        int EffectiveTargetLen,
        double GenMs,
        double LoadMs,
        double? DpMs,
        double? HbMs,
        long? MemEstimateDp,
        long? MemEstimateHb,
        string? ExcludedReason);


    [Given(@"существует unit-тест ""(.*)""")]
    public void GivenUnitTestExists(string name) => _unitTestsMentioned.Add(name);

    [Given(@"для каждого эксперимента измеряются времена генерации данных, загрузки данных и решения задачи")]
    public void GivenMeasureTimes() => _measureTimes = true;

    [Given(@"для каждого эксперимента фиксируется оценка потребления памяти")]
    public void GivenMeasureMemory() => _measureMemory = true;

    [Given(@"предельное время одного нагрузочного эксперимента ограничено 30 минутами")]
    public void GivenBudgetIs30Minutes() => _budget = TimeSpan.FromMinutes(30);


    [Given(@"для предварительного эксперимента подготовлены наборы данных:")]
    public void GivenPreliminaryCases(Table table)
    {
        _preliminaryCases.Clear();
        _journal.Clear();

        foreach (var row in table.Rows)
        {
            string family = row["family"];
            string alphabet = row["alphabet"];
            int sLen = int.Parse(row["sourceLength"], CultureInfo.InvariantCulture);
            int tLen = int.Parse(row["targetLength"], CultureInfo.InvariantCulture);
            double rate = ParseDouble(row["mutationRate"]);

            _preliminaryCases.Add(new ExperimentCase(family, alphabet, sLen, tLen, rate));
        }
    }

    [When(@"оба алгоритма запускаются на каждом предварительном наборе данных")]
    public void WhenBothAlgorithmsRunOnEachPreliminaryCase()
    {
        Assert.That(_preliminaryCases, Is.Not.Empty);

        // Масштабируем длины
        int maxRequested = _preliminaryCases.Max(c => Math.Max(c.SourceLen, c.TargetLen));
        double scale = maxRequested <= MaxAutoLen ? 1.0 : (double)MaxAutoLen / maxRequested;

        foreach (var c in _preliminaryCases)
        {
            int effS = Math.Max(1, (int)Math.Round(c.SourceLen * scale));
            int effT = Math.Max(1, (int)Math.Round(c.TargetLen * scale));

            // Memory guard: оценка DP-матрицы на requested-size
            long dpBytesRequested = 4L * (c.SourceLen + 1L) * (c.TargetLen + 1L);
            bool excludedByMemory = IsExcludedByMemoryGuard(c.SourceLen, c.TargetLen);

            // Генерация данных (preliminary всегда генерирует in-memory)
            var swGen = Stopwatch.StartNew();
            string s, t;
            if (!TryLoadDatasetFromFile(c.Family, out s, out t))
            {
                s = GenerateSource(c.Family, c.Alphabet, effS);
                t = GenerateTargetFromSource(s, c.Alphabet, effT, c.MutationRate);
            }
            swGen.Stop();

            // Имитация загрузки данных в request
            var swLoad = Stopwatch.StartNew();
            var req = new DistanceRequest { Algorithm = null, Input = new InputStrings { Source = s, Target = t } };
            swLoad.Stop();

            if (excludedByMemory)
            {
                var entry = new ExperimentLogEntry(
                    CaseId: $"{c.Family}/{c.Alphabet}/{c.SourceLen}x{c.TargetLen}",
                    Executed: false,
                    RequestedSourceLen: c.SourceLen,
                    RequestedTargetLen: c.TargetLen,
                    EffectiveSourceLen: effS,
                    EffectiveTargetLen: effT,
                    GenMs: swGen.Elapsed.TotalMilliseconds,
                    LoadMs: swLoad.Elapsed.TotalMilliseconds,
                    DpMs: null,
                    HbMs: null,
                    MemEstimateDp: null,
                    MemEstimateHb: null,
                    ExcludedReason: $"DP-матрица на requested-size ({c.SourceLen}x{c.TargetLen}) " +
                                   $"требует ~{dpBytesRequested / (1024 * 1024)} MiB > 256 MiB."
                );
                _journal.Add(entry);
                PrintJournalLine("PRE", entry);
                continue;
            }

            // Запуск обоих алгоритмов на effective-size
            long mem0 = GC.GetTotalMemory(forceFullCollection: true);
            var dp = _engine.Compute(req.Input.Source, req.Input.Target, AlgorithmKind.Dp);
            long mem1 = GC.GetTotalMemory(forceFullCollection: true);

            long mem2 = GC.GetTotalMemory(forceFullCollection: true);
            var hb = _engine.Compute(req.Input.Source, req.Input.Target, AlgorithmKind.Hirschberg);
            long mem3 = GC.GetTotalMemory(forceFullCollection: true);

            var execEntry = new ExperimentLogEntry(
                CaseId: $"{c.Family}/{c.Alphabet}/{c.SourceLen}x{c.TargetLen}",
                Executed: true,
                RequestedSourceLen: c.SourceLen,
                RequestedTargetLen: c.TargetLen,
                EffectiveSourceLen: effS,
                EffectiveTargetLen: effT,
                GenMs: swGen.Elapsed.TotalMilliseconds,
                LoadMs: swLoad.Elapsed.TotalMilliseconds,
                DpMs: dp.ExecutionTimeMs,
                HbMs: hb.ExecutionTimeMs,
                MemEstimateDp: Math.Max(0, mem1 - mem0),
                MemEstimateHb: Math.Max(0, mem3 - mem2),
                ExcludedReason: null
            );
            _journal.Add(execEntry);
            PrintJournalLine("PRE", execEntry);
        }
    }

    [Then(@"максимальным считается самый большой набор с учётом ограничений автоматизированного прогона")]
    public void ThenMaxIsLargestWithinAutoRunConstraints()
    {
        var executed = _journal.Where(x => x.Executed).ToList();
        var excluded = _journal.Where(x => !x.Executed).ToList();

        Assert.That(executed, Is.Not.Empty, "Нет ни одного выполненного кейса в preliminary.");

        foreach (var entry in _journal)
        {
            bool mustBeExcluded = IsExcludedByMemoryGuard(entry.RequestedSourceLen, entry.RequestedTargetLen);
            Assert.That(entry.Executed, Is.EqualTo(!mustBeExcluded),
                $"Case {entry.CaseId} has inconsistent state with memory guard.");
        }

        var largeExcluded = excluded.Where(x =>
            x.RequestedSourceLen >= 10000 && x.RequestedTargetLen >= 10000).ToList();
        Assert.That(largeExcluded, Is.Not.Empty,
            "Кейсы 10000×10000 должны быть исключены по ограничению памяти DP-матрицы.");

        var smallExecuted = executed.Where(x =>
            x.RequestedSourceLen <= 5000 && x.RequestedTargetLen <= 5000).ToList();
        Assert.That(smallExecuted, Is.Not.Empty,
            "Кейсы 5000×5000 должны быть выполнены (dpBytes < 256 MiB).");

        var eligibleByMemory = _journal
            .Where(x => !IsExcludedByMemoryGuard(x.RequestedSourceLen, x.RequestedTargetLen))
            .ToList();

        long maxEligibleRequested = eligibleByMemory
            .Max(x => (long)x.RequestedSourceLen * x.RequestedTargetLen);
        long maxExecutedRequested = executed
            .Max(x => (long)x.RequestedSourceLen * x.RequestedTargetLen);

        Assert.That(maxExecutedRequested, Is.EqualTo(maxEligibleRequested),
            "Максимальный выполненный набор должен совпадать с максимальным набором, допустимым memory guard.");

        var max = executed.OrderByDescending(x => (long)x.EffectiveSourceLen * x.EffectiveTargetLen).First();

        Assert.That(_budget, Is.EqualTo(TimeSpan.FromMinutes(30)));

        TestContext.Progress.WriteLine(
            $"MAX | caseId={max.CaseId} " +
            $"| requested={max.RequestedSourceLen}x{max.RequestedTargetLen} " +
            $"| effective={max.EffectiveSourceLen}x{max.EffectiveTargetLen} " +
            $"| excluded_count={excluded.Count} | executed_count={executed.Count}");
    }
    [Then(@"в журнал эксперимента сохраняются времена генерации, загрузки и вычисления")]
    public void ThenJournalHasTimes()
    {
        Assert.That(_measureTimes, Is.True);
        Assert.That(_journal, Is.Not.Empty);
        Assert.That(_journal.All(x => x.GenMs >= 0 && x.LoadMs >= 0), Is.True);
        // Для выполненных кейсов обязательны dp/hb times
        Assert.That(_journal.Where(x => x.Executed).All(x => x.DpMs.HasValue && x.HbMs.HasValue), Is.True);
    }

    [Then(@"в журнал эксперимента сохраняется оценка потребления памяти")]
    public void ThenJournalHasMemoryEstimate()
    {
        Assert.That(_measureMemory, Is.True);
        Assert.That(_journal, Is.Not.Empty);
        // Для выполненных кейсов обязательны оценки памяти (GC.GetTotalMemory estimate)
        Assert.That(_journal.Where(x => x.Executed).All(x => x.MemEstimateDp.HasValue && x.MemEstimateHb.HasValue), Is.True);
    }

    [Then(@"наборы, исключённые по ограничениям памяти DP-матрицы, помечаются в журнале как невыполненные")]
    public void ThenExcludedByMemoryGuardAreMarkedAsNotExecuted()
    {
        var excluded = _journal.Where(x => !x.Executed).ToList();
        var executed = _journal.Where(x => x.Executed).ToList();

        Assert.That(excluded, Is.Not.Empty,
            "Ожидался хотя бы один кейс, исключённый по ограничениям памяти DP-матрицы.");

        foreach (var entry in excluded)
        {
            Assert.That(entry.Executed, Is.False,
                $"Кейс {entry.CaseId} должен быть помечен как невыполненный.");

            Assert.That(entry.DpMs, Is.Null,
                $"DpMs должен быть null для исключённого кейса {entry.CaseId}");
            Assert.That(entry.HbMs, Is.Null,
                $"HbMs должен быть null для исключённого кейса {entry.CaseId}");
            Assert.That(entry.MemEstimateDp, Is.Null,
                $"MemEstimateDp должен быть null для исключённого кейса {entry.CaseId}");
            Assert.That(entry.MemEstimateHb, Is.Null,
                $"MemEstimateHb должен быть null для исключённого кейса {entry.CaseId}");

            Assert.That(entry.ExcludedReason, Is.Not.Null.And.Not.Empty,
                $"ExcludedReason должен быть заполнен для исключённого кейса {entry.CaseId}");

            Assert.That(entry.ExcludedReason, Does.Contain("MiB"),
                $"ExcludedReason должен указывать на ограничение памяти DP-матрицы ({entry.CaseId}).");

            Assert.That(IsExcludedByMemoryGuard(entry.RequestedSourceLen, entry.RequestedTargetLen), Is.True,
                $"Кейс {entry.CaseId} помечен как excluded, но не подпадает под memory guard.");
        }

        Assert.That(executed, Is.Not.Empty,
            "Ожидался хотя бы один выполненный кейс для сравнения с исключёнными.");

        long maxExecReq = executed.Max(x => (long)x.RequestedSourceLen * x.RequestedTargetLen);

        foreach (var entry in excluded)
        {
            long exReq = (long)entry.RequestedSourceLen * entry.RequestedTargetLen;

            Assert.That(exReq, Is.GreaterThan(maxExecReq),
                $"Excluded кейс {entry.CaseId} (requested={entry.RequestedSourceLen}x{entry.RequestedTargetLen}) " +
                $"должен быть строго крупнее любого выполненного.");
        }
    }
    [Given(@"загружен набор данных ""(.*)"" с алфавитом ""(.*)""")]
    public void GivenLoadedDatasetFamilyAlphabet(string family, string alphabet)
    {
        _currentCase = new ExperimentCase(family, alphabet, 0, 0, 0);
        _source = "";
        _target = "";
        _dp = null;
        _hb = null;
        _memEstimateDp = 0;
        _memEstimateHb = 0;
    }

    [Given(@"длина source равна (\d+)")]
    public void GivenSourceLen(int len)
    {
        Assert.That(_currentCase, Is.Not.Null);
        _currentCase = _currentCase! with { SourceLen = len };
    }

    [Given(@"длина target равна (\d+)")]
    public void GivenTargetLen(int len)
    {
        Assert.That(_currentCase, Is.Not.Null);
        _currentCase = _currentCase! with { TargetLen = len };
    }

    [Given(@"доля изменений равна ([0-9]*[.,]?[0-9]+)")]
    public void GivenMutationRate(string rate)
    {
        Assert.That(_currentCase, Is.Not.Null);
        _currentCase = _currentCase! with { MutationRate = ParseDouble(rate) };
    }

    [When(@"набор данных обрабатывается алгоритмом ""(.*)""")]
    public void WhenDatasetProcessedByAlgorithm(string alg)
    {
        Assert.That(_currentCase, Is.Not.Null);

        if (_source.Length == 0 && _target.Length == 0)
        {
            LoadDatasetFromFileOrFail(_currentCase.Family);
            AssertLoadedDatasetLengthsMatchScenario();
        }

        AssertLoadedDatasetLengthsMatchScenario();

        if (alg == "dp")
        {
            long mem0 = GC.GetTotalMemory(true);
            _dp = _engine.Compute(_source, _target, AlgorithmKind.Dp);
            long mem1 = GC.GetTotalMemory(true);
            _memEstimateDp = Math.Max(0, mem1 - mem0);
        }
        else if (alg == "hirschberg")
        {
            long mem0 = GC.GetTotalMemory(true);
            _hb = _engine.Compute(_source, _target, AlgorithmKind.Hirschberg);
            long mem1 = GC.GetTotalMemory(true);
            _memEstimateHb = Math.Max(0, mem1 - mem0);
        }
        else
        {
            Assert.Fail($"Неизвестный алгоритм: {alg}");
        }
    }
    [When(@"тот же набор данных обрабатывается алгоритмом ""(.*)""")]
    public void WhenSameDatasetProcessedByAlgorithm(string alg)
    {
        // Данные уже загружены — делегируем
        WhenDatasetProcessedByAlgorithm(alg);
    }

    [Then(@"оба алгоритма возвращают одинаковое расстояние")]
    public void ThenBothAlgorithmsSameDistance()
    {
        Assert.That(_dp, Is.Not.Null);
        Assert.That(_hb, Is.Not.Null);
        Assert.That(_dp!.Distance, Is.EqualTo(_hb!.Distance));
    }

    [Then(@"оба списка операций корректно восстанавливают одну и ту же target строку")]
    public void ThenBothEditScriptsRebuildTarget()
    {
        Assert.That(_dp, Is.Not.Null);
        Assert.That(_hb, Is.Not.Null);

        AssertEditScriptCorrectness(_source, _target, _dp!);
        AssertEditScriptCorrectness(_source, _target, _hb!);
    }

    [Then(@"результат удовлетворяет тем же инвариантам корректности, что и unit-тесты")]
    public void ThenResultSatisfiesSameCorrectnessInvariants()
    {
        Assert.That(_dp, Is.Not.Null);
        Assert.That(_hb, Is.Not.Null);

        // Те же инварианты, что проверяются в SpecTests_KnownExamples и CrossAlgorithmConsistencyTests:
        // 1) dp.Distance == hb.Distance
        Assert.That(_dp!.Distance, Is.EqualTo(_hb!.Distance),
            "Инвариант CrossAlgorithmConsistencyTests: расстояния dp и hirschberg совпадают.");

        // 2) Количество операций == расстояние
        Assert.That(_dp.Operations.Count, Is.EqualTo(_dp.Distance),
            "Инвариант SpecTests: |operations| == distance (dp).");
        Assert.That(_hb.Operations.Count, Is.EqualTo(_hb.Distance),
            "Инвариант SpecTests: |operations| == distance (hirschberg).");

        // 3) Apply(source, operations) == target
        AssertEditScriptCorrectness(_source, _target, _dp);
        AssertEditScriptCorrectness(_source, _target, _hb);
    }

    [Then(@"для каждого алгоритма сохраняются время выполнения и оценка потребления памяти")]
    public void ThenTimesAndMemoryEstimateRecorded()
    {
        Assert.That(_dp, Is.Not.Null);
        Assert.That(_hb, Is.Not.Null);

        Assert.That(_dp!.ExecutionTimeMs, Is.GreaterThanOrEqualTo(0));
        Assert.That(_hb!.ExecutionTimeMs, Is.GreaterThanOrEqualTo(0));

        Assert.That(_memEstimateDp, Is.GreaterThanOrEqualTo(0));
        Assert.That(_memEstimateHb, Is.GreaterThanOrEqualTo(0));

        TestContext.Progress.WriteLine(
            $"MAIN | family={_currentCase?.Family} " +
            $"| requested={_currentCase?.SourceLen}x{_currentCase?.TargetLen} " +
            $"| effective={_source.Length}x{_target.Length} " +
            $"| distance={_dp.Distance} " +
            $"| dpMs={_dp.ExecutionTimeMs:F3} | hbMs={_hb.ExecutionTimeMs:F3} " +
            $"| memEstDp={_memEstimateDp} | memEstHb={_memEstimateHb}");
    }

    [Then(@"более быстрое выполнение не считается корректным результатом, если расстояния различаются")]
    public void ThenFasterIsNotCorrectIfDistancesDiffer()
    {
        Assert.That(_dp, Is.Not.Null);
        Assert.That(_hb, Is.Not.Null);

        if (_dp!.Distance != _hb!.Distance)
        {
            Assert.Fail(
                $"Расстояния различаются (dp={_dp.Distance}, hirschberg={_hb.Distance}). " +
                "Более быстрый результат не может считаться корректным.");
        }
    }

    internal static void AssertEditScriptCorrectness(string source, string target, MatchResult result)
    {
        Assert.That(result.Operations, Is.Not.Null,
            $"Operations для алгоритма '{result.Algorithm}' не должны быть null.");

        string rebuilt = EditScriptApplier.Apply(source, result.Operations);
        Assert.That(rebuilt, Is.EqualTo(target),
            $"Apply(source, operations) должен восстановить target (алгоритм '{result.Algorithm}').");
    }

    private void LoadDatasetFromFileOrFail(string family)
    {
        string? dir = FindDatasetsDir();
        Assert.That(dir, Is.Not.Null,
            $"Папка 'datasets' не найдена. Датасеты должны лежать в корне решения.");

        string path = Path.Combine(dir!, $"{family}.json");
        Assert.That(File.Exists(path), Is.True,
            $"Файл датасета '{path}' не найден. " +
            $"Основная серия экспериментов требует предварительно сгенерированные JSON-датасеты.");

        string json = File.ReadAllText(path);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        _source = root.GetProperty("source").GetString() ?? "";
        _target = root.GetProperty("target").GetString() ?? "";

        Assert.That(_source, Is.Not.Empty,
            $"Поле 'source' в датасете '{family}.json' пустое.");
    }

    private void AssertLoadedDatasetLengthsMatchScenario()
    {
        Assert.That(_currentCase, Is.Not.Null, "Текущий сценарий main series не инициализирован.");

        Assert.That(_source.Length, Is.EqualTo(_currentCase!.SourceLen),
            $"Длина source в JSON-датасете '{_currentCase.Family}' равна {_source.Length}, " +
            $"но в Examples ожидается {_currentCase.SourceLen}.");

        Assert.That(_target.Length, Is.EqualTo(_currentCase.TargetLen),
            $"Длина target в JSON-датасете '{_currentCase.Family}' равна {_target.Length}, " +
            $"но в Examples ожидается {_currentCase.TargetLen}.");
    }

    private static bool TryLoadDatasetFromFile(string family, out string source, out string target)
    {
        source = "";
        target = "";

        string? dir = FindDatasetsDir();
        if (dir == null) return false;

        string path = Path.Combine(dir, $"{family}.json");
        if (!File.Exists(path)) return false;

        string json = File.ReadAllText(path);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        source = root.GetProperty("source").GetString() ?? "";
        target = root.GetProperty("target").GetString() ?? "";
        return source.Length > 0;
    }

    private static string? FindDatasetsDir()
    {
        // Ищем папку datasets, поднимаясь от каталога сборки до корня решения
        string? dir = Path.GetDirectoryName(typeof(AlgorithmComparisonLoadSteps).Assembly.Location);
        while (dir != null)
        {
            string candidate = Path.Combine(dir, "datasets");
            if (Directory.Exists(candidate)) return candidate;
            dir = Path.GetDirectoryName(dir);
        }
        return null;
    }


    private static string GenerateSource(string family, string alphabet, int len)
    {
        alphabet = string.IsNullOrEmpty(alphabet) ? "ab" : alphabet;

        bool repetitive = family.Contains("repetitive", StringComparison.OrdinalIgnoreCase);
        if (repetitive)
        {
            var chars = new char[len];
            for (int i = 0; i < len; i++)
                chars[i] = alphabet[i % alphabet.Length];
            return new string(chars);
        }

        // heterogeneous / default: псевдослучайная строка с фиксированным seed
        var rnd = new Random(12345 + len * 17 + alphabet.Length);
        var arr = new char[len];
        for (int i = 0; i < len; i++)
            arr[i] = alphabet[rnd.Next(alphabet.Length)];
        return new string(arr);
    }

    private static string GenerateTargetFromSource(string source, string alphabet, int targetLen, double mutationRate)
    {
        alphabet = string.IsNullOrEmpty(alphabet) ? "ab" : alphabet;
        mutationRate = Math.Clamp(mutationRate, 0.0, 1.0);

        var rnd = new Random(999 + source.Length * 31 + targetLen * 13);
        var chars = source.ToCharArray();

        for (int i = 0; i < chars.Length; i++)
        {
            if (rnd.NextDouble() < mutationRate && alphabet.Length > 0)
            {
                char next = alphabet[rnd.Next(alphabet.Length)];
                chars[i] = next;
            }
        }

        string baseStr = new string(chars);

        if (baseStr.Length == targetLen) return baseStr;

        if (baseStr.Length > targetLen)
            return baseStr.Substring(0, targetLen);

        var sb = new System.Text.StringBuilder(baseStr, targetLen);
        while (sb.Length < targetLen)
            sb.Append(alphabet[rnd.Next(alphabet.Length)]);
        return sb.ToString();
    }


    private static long EstimateDpBytes(int sourceLen, int targetLen)
    {
        return 4L * (sourceLen + 1L) * (targetLen + 1L);
    }

    private static bool IsExcludedByMemoryGuard(int sourceLen, int targetLen)
    {
        return EstimateDpBytes(sourceLen, targetLen) > DpMemoryGuardBytes;
    }

    private static double ParseDouble(string s)
    {
        s = (s ?? "").Trim().Replace(',', '.');
        return double.Parse(s, CultureInfo.InvariantCulture);
    }

    private static void PrintJournalLine(string prefix, ExperimentLogEntry e)
    {
        TestContext.Progress.WriteLine(
            $"{prefix} | caseId={e.CaseId} " +
            $"| requested={e.RequestedSourceLen}x{e.RequestedTargetLen} " +
            $"| effective={e.EffectiveSourceLen}x{e.EffectiveTargetLen} " +
            $"| executed={e.Executed} " +
            $"| gen={e.GenMs:F3} | load={e.LoadMs:F3} " +
            $"| dpMs={e.DpMs?.ToString("F3") ?? "-"} " +
            $"| hbMs={e.HbMs?.ToString("F3") ?? "-"} " +
            $"| memEstDp={e.MemEstimateDp?.ToString() ?? "-"} " +
            $"| memEstHb={e.MemEstimateHb?.ToString() ?? "-"} " +
            $"| reason={e.ExcludedReason ?? "-"}");
    }
}