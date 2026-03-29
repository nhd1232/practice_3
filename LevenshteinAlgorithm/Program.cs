using System;
using System.Collections.Generic;
using System.IO;

namespace LevenshteinAlgorithm;

internal static class Program
{
    private static readonly Settings Settings = new();
    private static readonly LevenshteinEngine Engine = new();

    static void Main(string[] args)
    {
        try
        {
            RunMenu();
        }
        catch (Exception ex)
        {
            Console.WriteLine("Ошибка: " + ex.Message);
        }
    }

    private static void RunMenu()
    {
        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("LevenshteinAlgorithm");
            Console.WriteLine($"Текущий алгоритм: {Settings.Algorithm.ToJsonName()}");
            Console.WriteLine("1) Посчитать для двух строк");
            Console.WriteLine("2) Посчитать из JSON-файла (объект или массив)");
            Console.WriteLine("3) Сменить алгоритм (dp/hirschberg)");
            Console.WriteLine("4) Справка (форматы JSON, подсказки)");
            Console.WriteLine("0) Выход");
            Console.Write("Выбор: ");

            string? choice = Console.ReadLine()?.Trim();
            Console.WriteLine();

            switch (choice)
            {
                case "1":
                    RunTwoStrings();
                    break;

                case "2":
                    RunFromJsonFile();
                    break;

                case "3":
                    ChangeAlgorithm();
                    break;

                case "4":
                    PrintHelp();
                    break;

                case "0":
                    return;

                default:
                    Console.WriteLine("Неизвестный пункт меню.");
                    break;
            }
        }
    }

    private static void RunTwoStrings()
    {
        Console.Write("Source: ");
        string source = Console.ReadLine() ?? "";

        Console.Write("Target: ");
        string target = Console.ReadLine() ?? "";

        var result = Engine.Compute(source, target, Settings.Algorithm);
        PrintHuman(result);

        Console.Write("Сохранить результат в JSON? (y/n): ");
        string? ans = Console.ReadLine()?.Trim().ToLowerInvariant();
        if (ans == "y" || ans == "yes" || ans == "д" || ans == "да")
        {
            Console.Write("Путь к файлу: ");
            string path = Console.ReadLine() ?? "";
            JsonStore.WriteResultToFile(path, result, Settings.PrettyJson);
            Console.WriteLine("Сохранено.");
        }
    }

    private static void RunFromJsonFile()
    {
        Console.Write("Путь к JSON файлу: ");
        string path = Console.ReadLine() ?? "";

        if (!File.Exists(path))
        {
            Console.WriteLine("Файл не найден.");
            return;
        }

        List<DistanceRequest> requests = JsonStore.ReadRequestsFromFile(path);
        var results = new List<MatchResult>(requests.Count);

        foreach (var r in requests)
            results.Add(Engine.Compute(r, Settings));

        for (int i = 0; i < results.Count; i++)
        {
            Console.WriteLine($"--- [{i}] ---");
            PrintHuman(results[i]);
        }

        Console.Write("Сохранить ВСЕ результаты в JSON? (y/n): ");
        string? ans = Console.ReadLine()?.Trim().ToLowerInvariant();
        if (ans == "y" || ans == "yes" || ans == "д" || ans == "да")
        {
            Console.Write("Путь к выходному файлу: ");
            string outPath = Console.ReadLine() ?? "";
            if (results.Count == 1) JsonStore.WriteResultToFile(outPath, results[0], Settings.PrettyJson);
            else JsonStore.WriteResultsToFile(outPath, results, Settings.PrettyJson);
            Console.WriteLine("Сохранено.");
        }
    }

    private static void ChangeAlgorithm()
    {
        Console.Write("Введите dp или hirschberg: ");
        string? s = Console.ReadLine();
        Settings.Algorithm = AlgorithmKindParser.ParseOrDefault(s, Settings.Algorithm);
        Console.WriteLine($"Алгоритм теперь: {Settings.Algorithm.ToJsonName()}");
    }

    private static void PrintHuman(MatchResult r)
    {
        Console.WriteLine($"Input: \"{r.Input.Source}\" -> \"{r.Input.Target}\"");
        Console.WriteLine($"Distance: {r.Distance}");
        Console.WriteLine($"Algorithm: {r.Algorithm}");
        Console.WriteLine($"Execution time (ms): {r.ExecutionTimeMs:F3}");
        Console.WriteLine($"Timestamp: {r.Timestamp}");

        Console.WriteLine("Operations:");
        if (r.Operations.Count == 0)
        {
            Console.WriteLine("  (none)");
        }
        else
        {
            foreach (var op in r.Operations)
            {
                if (op.Op == "replace")
                    Console.WriteLine($"  replace pos={op.Pos} from='{op.From}' to='{op.To}'");
                else if (op.Op == "delete")
                    Console.WriteLine($"  delete  pos={op.Pos} from='{op.From}'");
                else if (op.Op == "insert")
                    Console.WriteLine($"  insert  pos={op.Pos} to='{op.To}'");
                else
                    Console.WriteLine($"  {op.Op} pos={op.Pos}");
            }
        }

        try
        {
            string rebuilt = EditScriptApplier.Apply(r.Input.Source, r.Operations);
            Console.WriteLine($"Rebuild check: \"{rebuilt}\"");
        }
        catch
        {
        }

        PrintRecommendations(r.Input.Source, r.Input.Target);
    }

    private static void PrintRecommendations(string source, string target)
    {
        source ??= "";
        target ??= "";

        int n = source.Length;
        int m = target.Length;

        long n1 = (long)n + 1;
        long m1 = (long)m + 1;

        long dpBytes = 4L * n1 * m1;
        double dpKiB = dpBytes / 1024.0;
        double dpMiB = dpBytes / (1024.0 * 1024.0);

        long cells = (long)n * (long)m;

        Console.WriteLine();
        Console.WriteLine("Рекомендации:");
        Console.WriteLine($"  - Длины строк: n={n}, m={m}. Оценка времени ~ O(n*m) для обоих алгоритмов.");

        Console.WriteLine(
            $"  - Оценка памяти для dp (полная матрица int[{n + 1},{m + 1}]): " +
            $"~ {dpBytes:N0} B / {dpKiB:N2} KiB / {dpMiB:N2} MiB.");

        Console.WriteLine("  - Hirschberg снижает память до ~ O(min(n,m)) при том же порядке времени O(n*m).");

        if (n == 0 || m == 0)
        {
            Console.WriteLine("  - Крайний случай: одна строка пустая — ответ это серия insert/delete.");
            return;
        }

        if (dpBytes >= 128L * 1024 * 1024)
            Console.WriteLine("  - Подсказка: при такой оценке памяти лучше выбрать hirschberg, чтобы не упереться в RAM.");
        else
            Console.WriteLine("  - Подсказка: на небольших строках dp обычно проще и часто быстрее (за счёт меньшей константы).");

        if (cells >= 50_000_000)
            Console.WriteLine("  - Внимание: n*m очень большое — расчёт может занять заметное время независимо от алгоритма.");
    }


    private static void PrintHelp()
    {
        Console.WriteLine("Справка");
        Console.WriteLine();
        Console.WriteLine("Назначение:");
        Console.WriteLine("  Вычисление расстояния Левенштейна между двумя строками и списка операций (insert/delete/replace).");
        Console.WriteLine();
        Console.WriteLine("Алгоритмы:");
        Console.WriteLine("  dp         — динамическое программирование (полная матрица), память O(n*m)");
        Console.WriteLine("  hirschberg — алгоритм Хиршберга, память O(min(n,m)), время ~ O(n*m)");
        Console.WriteLine();
        Console.WriteLine("Форматы входного JSON (поддерживаются JsonStore.ReadRequestsFromFile):");
        Console.WriteLine("  1) Плоский объект:");
        Console.WriteLine("     { \"source\": \"kitten\", \"target\": \"sitting\", \"algorithm\": \"dp\" }");
        Console.WriteLine();
        Console.WriteLine("  2) Через поле input:");
        Console.WriteLine("     { \"algorithm\": \"hirschberg\", \"input\": { \"source\": \"abc\", \"target\": \"yabd\" } }");
        Console.WriteLine();
        Console.WriteLine("  Также можно передавать массив объектов:");
        Console.WriteLine("     [ { ... }, { ... }, ... ]");
        Console.WriteLine();
        Console.WriteLine("Пояснения:");
        Console.WriteLine("  - Если поле algorithm отсутствует/пустое — используется текущий алгоритм из меню.");
        Console.WriteLine("  - pos в операции — индекс в текущей строке на момент выполнения операции.");
        Console.WriteLine("  - PrettyJson задаёт красивое форматирование при сохранении результатов.");
    }

}
