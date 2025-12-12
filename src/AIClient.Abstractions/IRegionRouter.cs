namespace AIClient.Abstractions;

public interface IRegionRouter
{
    string SelectRegion(string[] availableRegions);
    Task<TimeSpan> MeasureLatencyAsync(string region, CancellationToken cancellationToken = default);
}

public class RegionConfig
{
    public string PrimaryRegion { get; init; } = "us-east-1";
    public string[] FallbackRegions { get; init; } = Array.Empty<string>();
    public bool LatencyBasedRouting { get; init; } = true;
}
public class Region
{
    public string Name { get; init; } = string.Empty;
    public string BaseUrl { get; init; } = string.Empty;
    public int Priority { get; init; }
}

public enum RegionSelectionStrategy
{
    RoundRobin,
    LatencyBased,
    Priority
}

/// <summary>
/// Region options
/// </summary>
public class RegionOptions
{
    public List<Region> Regions { get; init; } = new();
    public RegionSelectionStrategy SelectionStrategy { get; init; } = RegionSelectionStrategy.LatencyBased;
}














