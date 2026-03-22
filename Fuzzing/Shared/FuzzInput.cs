using System;
using System.Text;

namespace LevenshteinAlgorithm.Fuzzing;

internal static class FuzzInput
{
    public static (string Source, string Target) ReadLinePair(ReadOnlySpan<byte> data, int maxChars)
    {
        string text = DecodeUtf8(data, maxChars * 2 + 16);
        int newline = text.IndexOf('\n');

        if (newline < 0)
            return (Clamp(text, maxChars), string.Empty);

        string source = text[..newline].TrimEnd('\r');
        string tail = text[(newline + 1)..];
        int nextNewline = tail.IndexOf('\n');
        string target = nextNewline >= 0 ? tail[..nextNewline].TrimEnd('\r') : tail.TrimEnd('\r');

        return (Clamp(source, maxChars), Clamp(target, maxChars));
    }

    public static string DecodeUtf8(ReadOnlySpan<byte> data, int maxChars)
    {
        if (data.Length > maxChars * 4)
            data = data[..(maxChars * 4)];

        return Clamp(Encoding.UTF8.GetString(data), maxChars);
    }

    private static string Clamp(string text, int maxChars)
    {
        if (text.Length <= maxChars)
            return text;

        return text[..maxChars];
    }
}
