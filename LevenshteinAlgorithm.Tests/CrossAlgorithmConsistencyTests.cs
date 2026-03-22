using NUnit.Framework;
using System;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests;

[TestFixture]
public class CrossAlgorithmConsistencyTests
{
    [Test]
    public void DpAndHirschberg_GiveSameDistance_AndValidEdits_OnRandomSmallInputs()
    {
        const string alphabet = "abcd";
        const int maxLen = 10;
        const int iterations = 30;

        Assume.That(alphabet.Length, Is.GreaterThan(0), "Алфавит должен быть непустым.");

        Assume.That(maxLen, Is.InRange(0, 50), "maxLen должен быть небольшим, иначе тест может стать слишком тяжёлым.");

        Assume.That(iterations, Is.GreaterThan(0), "Должна быть хотя бы одна итерация генерации.");

        var engine = new LevenshteinEngine();
        var rnd = new Random(12345);

        for (int i = 0; i < iterations; i++)
        {
            string s = RandomString(rnd, alphabet, maxLen);
            string t = RandomString(rnd, alphabet, maxLen);

            var dp = engine.Compute(s, t, AlgorithmKind.Dp);
            var hb = engine.Compute(s, t, AlgorithmKind.Hirschberg);

            Assert.AreEqual(dp.Distance, hb.Distance);

            Assert.AreEqual(t, EditScriptApplier.Apply(s, dp.Operations));
            Assert.AreEqual(t, EditScriptApplier.Apply(s, hb.Operations));
        }
    }

    private static string RandomString(Random rnd, string alphabet, int maxLen)
    {
        int len = rnd.Next(0, maxLen + 1);
        var chars = new char[len];
        for (int i = 0; i < len; i++)
            chars[i] = alphabet[rnd.Next(alphabet.Length)];
        return new string(chars);
    }
}