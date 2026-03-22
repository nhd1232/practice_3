using System;
using System.Text.Json;
using LevenshteinAlgorithm.Fuzzing;
using WinSharpFuzz;

namespace LevenshteinAlgorithm.Fuzzing.JsonStore;

internal static class Program
{
    private static void Main()
    {
        Fuzzer.LibFuzzer.Run(data =>
        {
            string json = BuildJson(data);

            try
            {
                _ = global::LevenshteinAlgorithm.JsonStore.ReadRequestsFromJson(json);
            }
            catch (JsonException)
            {
            }
            catch (FormatException)
            {
            }
        });
    }

    private static string BuildJson(ReadOnlySpan<byte> data)
    {
        if (data.Length == 0)
            return "{}";

        byte flags = data[0];
        bool nested = (flags & 0x1) != 0;
        bool asArray = (flags & 0x2) != 0;
        bool useDp = (flags & 0x4) == 0;

        int sourceKind = data.Length > 1 ? data[1] % 4 : 0;
        int targetKind = data.Length > 2 ? data[2] % 4 : 0;

        ReadOnlySpan<byte> payload = data.Length > 3 ? data[3..] : ReadOnlySpan<byte>.Empty;
        int midpoint = payload.Length / 2;

        string sourceText = FuzzInput.DecodeUtf8(payload[..midpoint], maxChars: 32);
        string targetText = FuzzInput.DecodeUtf8(payload[midpoint..], maxChars: 32);
        string algorithm = useDp ? "dp" : "hirschberg";

        string sourceValue = RenderValue(sourceKind, sourceText);
        string targetValue = RenderValue(targetKind, targetText);

        string body = nested
            ? $$"""{"input":{"source":{{sourceValue}},"target":{{targetValue}}},"algorithm":"{{algorithm}}"}"""
            : $$"""{"source":{{sourceValue}},"target":{{targetValue}},"algorithm":"{{algorithm}}"}""";

        return asArray ? "[" + body + "]" : body;
    }

    private static string RenderValue(int kind, string text) =>
        kind switch
        {
            0 => JsonSerializer.Serialize(text),
            1 => Math.Abs(text.GetHashCode()).ToString(),
            2 => "null",
            _ => (text.Length & 1) == 0 ? "true" : "false"
        };
}
