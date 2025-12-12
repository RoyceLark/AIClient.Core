using AIClient.Abstractions;
using System.Collections.Concurrent;

namespace AIClient.Core;

public class ApiKeyManager : IApiKeyManager
{
    private readonly ConcurrentDictionary<string, ProviderKeyPool> _keyPools = new();

    public string GetNextKey(string provider)
    {
        if (!_keyPools.TryGetValue(provider, out var pool))
        {
            throw new InvalidOperationException($"No keys registered for provider {provider}");
        }

        return pool.GetNextKey();
    }

    public void MarkKeyAsRateLimited(string provider, string apiKey, TimeSpan cooldown)
    {
        if (_keyPools.TryGetValue(provider, out var pool))
        {
            pool.MarkAsRateLimited(apiKey, cooldown);
        }
    }

    public void RegisterKeys(string provider, string[] apiKeys, RotationStrategy strategy = RotationStrategy.RoundRobin)
    {
        _keyPools[provider] = new ProviderKeyPool(apiKeys, strategy);
    }

    public ApiKeyStatistics GetStatistics(string provider)
    {
        if (!_keyPools.TryGetValue(provider, out var pool))
        {
            return new ApiKeyStatistics();
        }

        return pool.GetStatistics();
    }

    private class ProviderKeyPool
    {
        private readonly string[] _keys;
        private readonly RotationStrategy _strategy;
        private readonly ConcurrentDictionary<string, DateTime> _rateLimitedKeys = new();
        private readonly ConcurrentDictionary<string, int> _keyUsage = new();
        private int _currentIndex;
        private readonly Random _random = new();

        public ProviderKeyPool(string[] keys, RotationStrategy strategy)
        {
            _keys = keys ?? throw new ArgumentNullException(nameof(keys));
            _strategy = strategy;
            
            foreach (var key in keys)
            {
                _keyUsage[key] = 0;
            }
        }

        public string GetNextKey()
        {
            // Remove expired rate limited keys
            var now = DateTime.UtcNow;
            var expiredKeys = _rateLimitedKeys.Where(kvp => kvp.Value < now).Select(kvp => kvp.Key).ToList();
            foreach (var key in expiredKeys)
            {
                _rateLimitedKeys.TryRemove(key, out _);
            }

            // Get available keys
            var availableKeys = _keys.Where(k => !_rateLimitedKeys.ContainsKey(k)).ToArray();
            
            if (availableKeys.Length == 0)
            {
                throw new InvalidOperationException("All API keys are rate limited");
            }

            string selectedKey = _strategy switch
            {
                RotationStrategy.RoundRobin => RoundRobinSelect(availableKeys),
                RotationStrategy.LeastUsed => LeastUsedSelect(availableKeys),
                RotationStrategy.Random => RandomSelect(availableKeys),
                _ => availableKeys[0]
            };

            _keyUsage.AddOrUpdate(selectedKey, 1, (_, count) => count + 1);
            return selectedKey;
        }

        public void MarkAsRateLimited(string apiKey, TimeSpan cooldown)
        {
            _rateLimitedKeys[apiKey] = DateTime.UtcNow.Add(cooldown);
        }

        public ApiKeyStatistics GetStatistics()
        {
            return new ApiKeyStatistics
            {
                TotalKeys = _keys.Length,
                AvailableKeys = _keys.Count(k => !_rateLimitedKeys.ContainsKey(k)),
                RateLimitedKeys = _rateLimitedKeys.Count,
                UsageByKey = new Dictionary<string, int>(_keyUsage)
            };
        }

        private string RoundRobinSelect(string[] keys)
        {
            var index = Interlocked.Increment(ref _currentIndex) % keys.Length;
            return keys[index];
        }

        private string LeastUsedSelect(string[] keys)
        {
            return keys.OrderBy(k => _keyUsage.GetValueOrDefault(k, 0)).First();
        }

        private string RandomSelect(string[] keys)
        {
            return keys[_random.Next(keys.Length)];
        }
    }
}
