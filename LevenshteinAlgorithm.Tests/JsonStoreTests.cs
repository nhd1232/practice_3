using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using LevenshteinAlgorithm;

namespace LevenshteinAlgorithm.Tests;

[TestFixture]
public class JsonStoreTests
{
    [Test]
    public void ReadRequestsFromJson_SupportsSingleObject_FlatFormat()
    {
        string json = """
        {
          "source": "kitten",
          "target": "sitting",
          "algorithm": "dp"
        }
        """;

        var list = JsonStore.ReadRequestsFromJson(json);

        Assert.That(list, Has.Count.EqualTo(1));
        Assert.That(list[0].Algorithm, Is.EqualTo("dp"));
        Assert.That(list[0].Input.Source, Is.EqualTo("kitten"));
        Assert.That(list[0].Input.Target, Is.EqualTo("sitting"));
    }

    [Test]
    public void ReadRequestsFromJson_SupportsSingleObject_NestedInputFormat()
    {
        string json = """
        {
          "input": { "source": "ab", "target": "acb" },
          "algorithm": "hirschberg"
        }
        """;

        var list = JsonStore.ReadRequestsFromJson(json);

        Assert.That(list, Has.Count.EqualTo(1));
        Assert.That(list[0].Algorithm, Is.EqualTo("hirschberg"));
        Assert.That(list[0].Input.Source, Is.EqualTo("ab"));
        Assert.That(list[0].Input.Target, Is.EqualTo("acb"));
    }

    [Test]
    public void ReadRequestsFromJson_SupportsArray_MixedFormats()
    {
        string json = """
        [
          { "source": "", "target": "a", "algorithm": "dp" },
          { "input": { "source": "кот", "target": "код" }, "algorithm": "hirschberg" }
        ]
        """;

        var list = JsonStore.ReadRequestsFromJson(json);

        Assert.That(list, Has.Count.EqualTo(2));

        Assert.Multiple(() =>
        {
            Assert.That(list[0].Algorithm, Is.EqualTo("dp"));
            Assert.That(list[0].Input.Source, Is.EqualTo(""));
            Assert.That(list[0].Input.Target, Is.EqualTo("a"));

            Assert.That(list[1].Algorithm, Is.EqualTo("hirschberg"));
            Assert.That(list[1].Input.Source, Is.EqualTo("кот"));
            Assert.That(list[1].Input.Target, Is.EqualTo("код"));
        });
    }

    [Test]
    public void ReadRequestsFromJson_MissingFields_DefaultsToEmptyStrings_AndNullAlgorithm()
    {
        string json = """
        { "input": { } }
        """;

        var list = JsonStore.ReadRequestsFromJson(json);

        Assert.That(list, Has.Count.EqualTo(1));
        Assert.That(list[0].Algorithm, Is.Null);
        Assert.That(list[0].Input.Source, Is.EqualTo(""));
        Assert.That(list[0].Input.Target, Is.EqualTo(""));
    }

    [Test]
    public void ReadRequestsFromJson_Throws_WhenRootIsNotObjectOrArray()
    {
        string json = "123";

        Assert.Throws<FormatException>(() => JsonStore.ReadRequestsFromJson(json));
    }

    [Test]
    public void ReadRequestsFromJson_Throws_WhenArrayContainsNonObject()
    {
        string json = "[ 1 ]";

        Assert.Throws<FormatException>(() => JsonStore.ReadRequestsFromJson(json));
    }

    [Test]
    public void ReadRequestsFromFile_ReadsSameAsReadRequestsFromJson()
    {
        string json = """
        [
          { "source": "a", "target": "", "algorithm": "dp" },
          { "source": "ab", "target": "ac", "algorithm": "hirschberg" }
        ]
        """;

        string path = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, json);

            var list = JsonStore.ReadRequestsFromFile(path);

            Assert.That(list, Has.Count.EqualTo(2));
            Assert.That(list[0].Input.Source, Is.EqualTo("a"));
            Assert.That(list[0].Input.Target, Is.EqualTo(""));
            Assert.That(list[0].Algorithm, Is.EqualTo("dp"));

            Assert.That(list[1].Input.Source, Is.EqualTo("ab"));
            Assert.That(list[1].Input.Target, Is.EqualTo("ac"));
            Assert.That(list[1].Algorithm, Is.EqualTo("hirschberg"));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Test]
    public void ToJson_WritesCamelCase_AndOmitsNullProperties()
    {
        var result = new MatchResult
        {
            Input = new InputStrings { Source = "ab", Target = "a" },
            Distance = 1,
            Algorithm = "dp",
            ExecutionTimeMs = 1.23,
            Timestamp = "2026-02-19T20:00:00",
            Operations = new List<EditOperation>
            {
                new EditOperation { Op = "delete", Pos = 1, From = "b", To = null },
                new EditOperation { Op = "insert", Pos = 1, From = null, To = "c" }
            }
        };

        string json = JsonStore.ToJson(result, pretty: false);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        Assert.That(root.TryGetProperty("executionTimeMs", out _), Is.True);
        Assert.That(root.TryGetProperty("timestamp", out _), Is.True);
        Assert.That(root.TryGetProperty("distance", out _), Is.True);
        Assert.That(root.TryGetProperty("input", out var input), Is.True);
        Assert.That(input.GetProperty("source").GetString(), Is.EqualTo("ab"));

        var ops = root.GetProperty("operations");
        Assert.That(ops.GetArrayLength(), Is.EqualTo(2));

        var op0 = ops[0];
        Assert.That(op0.GetProperty("op").GetString(), Is.EqualTo("delete"));
        Assert.That(op0.TryGetProperty("to", out _), Is.False, "Свойство 'to' необходимо опустить, если оно равно null.");

        var op1 = ops[1];
        Assert.That(op1.GetProperty("op").GetString(), Is.EqualTo("insert"));
        Assert.That(op1.TryGetProperty("from", out _), Is.False, "Свойство 'to' необходимо опустить, если оно равно null.");
    }

    [Test]
    public void WriteResultToFile_WritesValidJsonFile()
    {
        var result = new MatchResult
        {
            Input = new InputStrings { Source = "a", Target = "a" },
            Distance = 0,
            Algorithm = "dp",
            ExecutionTimeMs = 0.01,
            Timestamp = "2026-02-19T20:00:00",
            Operations = new List<EditOperation>()
        };

        string path = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"{Guid.NewGuid():N}-out.json");
        try
        {
            JsonStore.WriteResultToFile(path, result, pretty: true);

            Assert.That(File.Exists(path), Is.True);
            string text = File.ReadAllText(path);

            using var doc = JsonDocument.Parse(text);
            Assert.That(doc.RootElement.GetProperty("distance").GetInt32(), Is.EqualTo(0));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
