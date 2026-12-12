namespace Ailot.Infrastructure.Web;

/// <summary>
/// Settings of the open-page collector, configuration section <c>PageCollector</c>. Every value is a
/// setting, not a constant: the limits and the user agent depend on the installation and on the site
/// being read, and the defaults below are only starting points. Values are validated at startup.
/// </summary>
public sealed class PageCollectorOptions
{
    /// <summary>Largest accepted page, in bytes; a bigger answer is refused, not truncated.</summary>
    public int MaxPageBytes { get; set; } = 1_500_000;

    /// <summary>Time budget of one fetch, including redirects and the robots.txt request.</summary>
    public int TimeoutSeconds { get; set; } = 10;

    /// <summary>How many redirects one fetch may follow before it is refused.</summary>
    public int MaxRedirects { get; set; } = 5;

    /// <summary>User agent sent to the site; the owner may change it without a rebuild.</summary>
    public string UserAgent { get; set; } = "AILOT/1.0";

    /// <summary>Media types accepted as a page; anything else is refused.</summary>
    public string[] AllowedContentTypes { get; set; } = ["text/html", "text/plain"];

    /// <summary>How long the parsed robots.txt of one host is kept in memory.</summary>
    public int RobotsCacheMinutes { get; set; } = 60;

    /// <summary>Upper bound of hosts in the robots cache; a public scenario must not grow without limit.</summary>
    public int RobotsCacheMaxEntries { get; set; } = 1024;
}
