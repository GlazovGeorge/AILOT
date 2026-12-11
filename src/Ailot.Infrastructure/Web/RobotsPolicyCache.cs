using System.Collections.Concurrent;
using Microsoft.Extensions.Options;

namespace Ailot.Infrastructure.Web;

/// <summary>
/// Per-host cache of parsed robots.txt rules, so one analysis does not ask the same host for the same
/// file for every page. The entry count is bounded by a setting: a public scenario must not grow without
/// limit.
/// </summary>
internal sealed class RobotsPolicyCache(IOptions<PageCollectorOptions> options)
{
    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Returns the cached rules of the host, or <c>null</c> when absent or expired.</summary>
    /// <param name="hostKey">Scheme, host and port, e.g. <c>https://example.com</c>.</param>
    public RobotsRules? TryGet(string hostKey) =>
        _entries.TryGetValue(hostKey, out var entry) && entry.ExpiresAtUtc > DateTime.UtcNow
            ? entry.Rules
            : null;

    /// <summary>Stores the rules of the host for the given lifetime.</summary>
    /// <param name="hostKey">Scheme, host and port.</param>
    /// <param name="rules">Parsed rules.</param>
    /// <param name="lifetime">How long the entry stays valid.</param>
    public void Set(string hostKey, RobotsRules rules, TimeSpan lifetime)
    {
        if (_entries.Count >= options.Value.RobotsCacheMaxEntries)
        {
            _entries.Clear();
        }

        _entries[hostKey] = new Entry(rules, DateTime.UtcNow + lifetime);
    }

    private sealed record Entry(RobotsRules Rules, DateTime ExpiresAtUtc);
}
