namespace AIClient.Abstractions;

public interface IABTesting
{
    void AddExperiment(string name, Experiment experiment);
    Variant SelectVariant(string experimentName, string? userId = null);
    void RecordResult(string experimentName, string variantName, Dictionary<string, object> metrics);
    ExperimentResults GetResults(string experimentName);
}

public class Experiment
{
    public string Name { get; init; } = string.Empty;
    public Variant[] Variants { get; init; } = Array.Empty<Variant>();
    public string[] Metrics { get; init; } = Array.Empty<string>();
}

public class Variant
{
    public string Name { get; init; } = string.Empty;
    public string Model { get; init; } = string.Empty;
    public int Weight { get; init; } = 50;
    public Dictionary<string, object> Parameters { get; init; } = new();
}

public class ExperimentResults
{
    public string ExperimentName { get; init; } = string.Empty;
    public Dictionary<string, VariantResults> VariantResults { get; init; } = new();
}

public class VariantResults
{
    public string VariantName { get; init; } = string.Empty;
    public int SampleSize { get; init; }
    public Dictionary<string, double> Metrics { get; init; } = new();
}
