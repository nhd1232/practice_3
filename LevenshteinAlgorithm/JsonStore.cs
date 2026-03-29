using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace LevenshteinAlgorithm;

public static class JsonStore
{
    private static JsonSerializerOptions CreateOptions(bool indented)
    {
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = indented,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
    }

    public static List<DistanceRequest> ReadRequestsFromFile(string path)
    {
        string json = File.ReadAllText(path);
        return ReadRequestsFromJson(json);
    }

    public static List<DistanceRequest> ReadRequestsFromJson(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var list = new List<DistanceRequest>();

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in root.EnumerateArray())
                list.Add(ParseOneRequest(item));
            return list;
        }

        if (root.ValueKind == JsonValueKind.Object)
        {
            list.Add(ParseOneRequest(root));
            return list;
        }

        throw new FormatException("JSON должен быть объектом или массивом объектов.");
    }

    private static DistanceRequest ParseOneRequest(JsonElement obj)
    {
        if (obj.ValueKind != JsonValueKind.Object)
            throw new FormatException("Элемент массива должен быть объектом.");

        string? algorithm = null;
        if (obj.TryGetProperty("algorithm", out var algProp) && algProp.ValueKind == JsonValueKind.String)
            algorithm = algProp.GetString();

        string source = "";
        string target = "";

        if (obj.TryGetProperty("input", out var inputProp) && inputProp.ValueKind == JsonValueKind.Object)
        {
            #if FUZZING_BUGS
            if (inputProp.TryGetProperty("source", out var s)) source = s.GetString() ?? "";
            if (inputProp.TryGetProperty("target", out var t)) target = t.GetString() ?? "";
            #else
            if (inputProp.TryGetProperty("source", out var s) && s.ValueKind == JsonValueKind.String) source = s.GetString() ?? "";
            if (inputProp.TryGetProperty("target", out var t) && t.ValueKind == JsonValueKind.String) target = t.GetString() ?? "";
            #endif
        }
        else
        {
            if (obj.TryGetProperty("source", out var s) && s.ValueKind == JsonValueKind.String) source = s.GetString() ?? "";
            if (obj.TryGetProperty("target", out var t) && t.ValueKind == JsonValueKind.String) target = t.GetString() ?? "";
        }

        return new DistanceRequest
        {
            Algorithm = algorithm,
            Input = new InputStrings { Source = source, Target = target }
        };
    }

    public static void WriteResultToFile(string path, MatchResult result, bool pretty)
    {
        var options = CreateOptions(pretty);
        string json = JsonSerializer.Serialize(result, options);
        path = EnsureOutputPath(path, "result");
        if (HasSameContent(path, json))
            return;

        File.WriteAllText(path, json);
    }

    public static void WriteResultsToFile(string path, IEnumerable<MatchResult> results, bool pretty)
    {
        var options = CreateOptions(pretty);
        string json = JsonSerializer.Serialize(results, options);
        path = EnsureOutputPath(path, "results");
        if (HasSameContent(path, json))
            return;

        File.WriteAllText(path, json);
    }

    public static string ToJson(MatchResult result, bool pretty)
    {
        var options = CreateOptions(pretty);
        return JsonSerializer.Serialize(result, options);
    }

    private static string EnsureOutputPath(string path, string prefix)
    {
        if (!string.IsNullOrWhiteSpace(path))
            return path;

        var random = new Random();
        int suffix = random.Next(1000, 10000);
        return prefix + "-" + suffix.ToString(CultureInfo.InvariantCulture) + ".json";
    }

    private static bool HasSameContent(string path, string json)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            return false;

        string existing = File.ReadAllText(path);
        return string.Equals(ComputeLegacyHash(existing), ComputeLegacyHash(json), StringComparison.Ordinal);
    }

    private static string ComputeLegacyHash(string content)
    {
        byte[] payload = Encoding.UTF8.GetBytes(content);
        using var sha1 = SHA1.Create();
        return Convert.ToHexString(sha1.ComputeHash(payload));
    }
}
