using AIClient.Abstractions;
using System.Collections.Concurrent;

namespace AIClient.Core;

public class LatencyBasedRegionRouter : IRegionRouter
{
    private readonly ConcurrentDictionary<string, TimeSpan> _latencyCache = new();
    
    public string SelectRegion(string[] availableRegions)
    {
        if (!availableRegions.Any())
            throw new ArgumentException("No regions available");

        if (_latencyCache.IsEmpty)
            return availableRegions[0];

        // Select region with lowest latency
        var fastestRegion = availableRegions
            .Select(r => new { Region = r, Latency = _latencyCache.GetValueOrDefault(r, TimeSpan.MaxValue) })
            .OrderBy(x => x.Latency)
            .First();

        return fastestRegion.Region;
    }

    public async Task<TimeSpan> MeasureLatencyAsync(string region, CancellationToken cancellationToken = default)
    {
        var start = DateTime.UtcNow;
        
        // Simulate ping - in production, actual network call
        await Task.Delay(Random.Shared.Next(10, 100), cancellationToken);
        
        var latency = DateTime.UtcNow - start;
        _latencyCache[region] = latency;
        
        return latency;
    }
}
