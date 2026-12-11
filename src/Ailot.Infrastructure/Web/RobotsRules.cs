using System.Text.RegularExpressions;

namespace Ailot.Infrastructure.Web;

/// <summary>
/// Minimal robots.txt rule set for the collector's user agent: the "user-agent" groups that match our
/// agent or the wildcard, their "allow" and "disallow" patterns with <c>*</c> and a trailing <c>$</c>.
/// The longest matching pattern wins; on equal length an "allow" wins, as the standard prescribes.
/// </summary>
internal sealed class RobotsRules
{
    /// <summary>Rules that forbid nothing; used when robots.txt is missing or unreadable.</summary>
    public static RobotsRules AllowAll { get; } = new([]);

    private readonly IReadOnlyList<Rule> _rules;

    private RobotsRules(IReadOnlyList<Rule> rules)
    {
        _rules = rules;
    }

    /// <summary>Whether the path may be fetched according to the rules.</summary>
    /// <param name="path">Absolute path of the page.</param>
    public bool Allows(string path)
    {
        Rule? winner = null;
        foreach (var rule in _rules)
        {
            if (!Matches(path, rule.Pattern))
            {
                continue;
            }

            if (winner is null || rule.Pattern.Length > winner.Pattern.Length ||
                (rule.Pattern.Length == winner.Pattern.Length && rule.Allow && !winner.Allow))
            {
                winner = rule;
            }
        }

        return winner is null || winner.Allow;
    }

    /// <summary>Parses the robots.txt body; invalid lines are ignored.</summary>
    /// <param name="content">robots.txt body.</param>
    /// <param name="userAgent">User agent sent with requests; a group matches it by substring.</param>
    public static RobotsRules Parse(string content, string userAgent)
    {
        var rules = new List<Rule>();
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

            if (field.Equals("disallow", StringComparison.OrdinalIgnoreCase) ||
                field.Equals("allow", StringComparison.OrdinalIgnoreCase))
            {
                rulesInGroup++;
                if (groupApplies && value.Length > 0)
                {
                    rules.Add(new Rule(value, field.Equals("allow", StringComparison.OrdinalIgnoreCase)));
                }
            }
        }

        return rules.Count == 0 ? AllowAll : new RobotsRules(rules);
    }

    private static bool Matches(string path, string pattern)
    {
        if (!pattern.Contains('*') && !pattern.EndsWith('$'))
        {
            return path.StartsWith(pattern, StringComparison.Ordinal);
        }

        var regex = new System.Text.StringBuilder("^");
        foreach (var symbol in pattern)
        {
            switch (symbol)
            {
                case '*':
                    regex.Append(".*");
                    break;
                case '$':
                    regex.Append('$');
                    break;
                default:
                    regex.Append(Regex.Escape(symbol.ToString()));
                    break;
            }
        }

        return Regex.IsMatch(path, regex.ToString(), RegexOptions.CultureInvariant);
    }

    private sealed record Rule(string Pattern, bool Allow);
}
