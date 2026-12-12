namespace Ailot.Infrastructure.DemoData;

/// <summary>
/// Settings of the demo data (<c>Demo</c> configuration section). The demo password is never
/// committed: a local run supplies it through user-secrets or the environment
/// (<c>Demo:Password</c>). When the password is empty the account seed is skipped with a warning —
/// the content seed still runs, so a fresh database stays showable without a shared password.
/// </summary>
public sealed class DemoOptions
{
    /// <summary>
    /// Whether demo Identity accounts (developers, buyers, console employees) are created. Off by
    /// default: a shared demo password must not appear in a deployment unless it is asked for.
    /// </summary>
    public bool SeedAccounts { get; set; }

    /// <summary>
    /// Password of every demo account — one value for all of them, so a demo run needs no per-account
    /// secrets. Empty by default on purpose: the default is not a password, the value is a local
    /// setting (<c>Demo:Password</c>, user-secrets), never a repository constant.
    /// </summary>
    public string Password { get; set; } = string.Empty;
}
