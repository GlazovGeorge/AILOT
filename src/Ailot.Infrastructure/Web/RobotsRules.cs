namespace Ailot.Infrastructure.Web;

/// <summary>
/// Minimal robots.txt rule set for the collector's user agent: the "user-agent" groups that match our
/// agent or the wildcard, and their "disallow" prefixes. Deliberately small: the collector needs a
/// refusal for a page, not a full robots implementation.
/// </summary>
internal sealed class RobotsRules
{
    /// <summary>Rules that forbid nothing; used when robots.txt is missing or unreadable.</summary>
    public static RobotsRules AllowAll { get; } = new([]);

    private readonly IReadOnlyList<string> _disallowedPrefixes;

    private RobotsRules(IReadOnlyList<string> disallowedPrefixes)
    {
        _disallowedPrefixes = disallowedPrefixes;
    }

    /// <summary>Whether the path may be fetched according to the rules.</summary>
    /// <param name="path">Absolute path of the page.</param>
    public bool Allows(string path) =>
        !_disallowedPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal));

    /// <summary>Parses the robots.txt body; invalid lines are ignored.</summary>
    /// <param name="content">robots.txt body.</param>
    /// <param name="userAgent">User agent sent with requests; a group matches it by substring.</param>
    public static RobotsRules Parse(string content, string userAgent)
    {
        var disallowed = new List<string>();
        var groupApplies = false;
        var rulesInGroup = 0;

        foreach (var rawLine in content.Split('\n'))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var separator = line.IndexOf(':');
            if (separator < 0)
            {
                continue;
            }

            var field = line[..separator].Trim();
            var value = line[(separator + 1)..].Trim();

            if (field.Equals("user-agent", StringComparison.OrdinalIgnoreCase))
            {
                // A user-agent line after the rules of the previous group starts a new group; several
                // user-agent lines in a row are one group, and any match makes the group apply.
                if (rulesInGroup > 0)
                {
                    groupApplies = false;
                    rulesInGroup = 0;
                }

                if (value == "*" || userAgent.Contains(value, StringComparison.OrdinalIgnoreCase))
                {
                    groupApplies = true;
                }

                continue;
            }

            if (field.Equals("disallow", StringComparison.OrdinalIgnoreCase))
            {
                rulesInGroup++;
                if (groupApplies && value.Length > 0)
                {
                    disallowed.Add(value);
                }
            }
        }

        return disallowed.Count == 0 ? AllowAll : new RobotsRules(disallowed);
    }
}
