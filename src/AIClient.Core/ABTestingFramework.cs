using AIClient.Abstractions;
using System.Collections.Concurrent;

namespace AIClient.Core;

public class ABTestingFramework : IABTesting
{
    private readonly ConcurrentDictionary<string, Experiment> _experiments = new();
    private readonly ConcurrentDictionary<string, ConcurrentBag<(string Variant, Dictionary<string, object> Metrics)>> _results = new();
    private readonly Random _random = new();

    public void AddExperiment(string name, Experiment experiment)
    {
        _experiments[name] = experiment;
        _results[name] = new ConcurrentBag<(string, Dictionary<string, object>)>();
    }

    public Variant SelectVariant(string experimentName, string? userId = null)
    {
        if (!_experiments.TryGetValue(experimentName, out var experiment))
        {
            throw new KeyNotFoundException($"Experiment '{experimentName}' not found");
        }

        // Weighted random selection
        var totalWeight = experiment.Variants.Sum(v => v.Weight);
        var randomValue = _random.Next(totalWeight);
        
        var currentWeight = 0;
        foreach (var variant in experiment.Variants)
        {
            currentWeight += variant.Weight;
            if (randomValue < currentWeight)
            {
                return variant;
            }
        }

        return experiment.Variants.Last();
    }

    public void RecordResult(string experimentName, string variantName, Dictionary<string, object> metrics)
    {
        if (_results.TryGetValue(experimentName, out var results))
        {
            results.Add((variantName, metrics));
        }
    }

    public ExperimentResults GetResults(string experimentName)
    {
        if (!_results.TryGetValue(experimentName, out var results))
        {
            return new ExperimentResults { ExperimentName = experimentName };
        }

        var grouped = results.GroupBy(r => r.Variant);
        var variantResults = new Dictionary<string, VariantResults>();

        foreach (var group in grouped)
        {
            var metrics = new Dictionary<string, double>();
            var allMetrics = group.Select(g => g.Metrics).ToList();
            
            // Calculate averages for numeric metrics
            var firstMetrics = allMetrics.FirstOrDefault();
            if (firstMetrics != null)
            {
                foreach (var key in firstMetrics.Keys)
                {
                    var numericValues = allMetrics
                        .Select(m => m.GetValueOrDefault(key))
                        .OfType<IConvertible>()
                        .Select(v => Convert.ToDouble(v))
                        .ToList();
                    
                    if (numericValues.Any())
                    {
                        metrics[key] = numericValues.Average();
                    }
                }
            }

            variantResults[group.Key] = new VariantResults
            {
                VariantName = group.Key,
                SampleSize = group.Count(),
                Metrics = metrics
            };
        }

        return new ExperimentResults
        {
            ExperimentName = experimentName,
            VariantResults = variantResults
        };
    }
}
