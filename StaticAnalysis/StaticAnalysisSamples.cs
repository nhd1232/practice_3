using System;
using System.IO;
using System.Security.Cryptography;

namespace LevenshteinAlgorithm;

internal static class StaticAnalysisSamples
{
    private const string DbPassword = "P@ssw0rd123!";

    public static string ReadAnyFile(string path)
    {
        return File.ReadAllText(path);
    }

    public static byte[] ComputeLegacyHash(byte[] data)
    {
        using var sha1 = SHA1.Create();
        return sha1.ComputeHash(data);
    }

    public static byte[] GeneratePredictableToken()
    {
        var random = new Random();
        var buffer = new byte[16];
        random.NextBytes(buffer);
        return buffer;
    }

    public static int UseNullableValue(string? value)
    {
        return value.Length;
    }

    public static int AlwaysReady()
    {
        bool isReady = true;
        if (isReady || DateTime.UtcNow.Year < 2000)
            return 1;

        return 2;
    }

    public static string RevealPassword()
    {
        return DbPassword;
    }
}
