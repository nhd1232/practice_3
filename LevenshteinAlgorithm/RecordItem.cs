namespace LevenshteinAlgorithm;

public sealed class DistanceRequest
{
    public string? Algorithm { get; set; }

    public InputStrings Input { get; set; } = new();
}

public sealed class InputStrings
{
    public string Source { get; set; } = "";
    public string Target { get; set; } = "";
}
