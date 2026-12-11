# deploy/deploy.ps1 -- publish Market.Web and deploy it atomically to GLAZOV.VPS.
#
# The node can run more than one instance of the same code, so the instance is
# a parameter, not a constant: -App names the node application (its unit,
# database, /srv directory and log names). Defaults to "market".
#
# -App must name an instance that is set up and enabled on the node. Names are
# lowercase, exactly as the node's units are; anything else is refused before
# the build, so a typo never creates a stray /srv directory or uploads a
# release, and a stopped (disabled) instance is never restarted by a deploy.
#
# Publishes locally as self-contained linux-x64 (matches how prod is already
# built -- no .NET runtime on the node), uploads it over SFTP as a new release
# under /srv/<app>/releases/<stamp>, then calls the node's deploy/deploy.sh
# (repo GLAZOV.VPS -- generic atomic-swap mechanism shared by every app on the
# node, not market-specific): symlink app -> new release, restart the service,
# check /health, automatic rollback on failure.
#
# ASCII only in this file on purpose: Windows PowerShell 5.1 reads a UTF-8
# file without BOM as ANSI, which corrupts non-ASCII characters and breaks
# the parser.
#
#   powershell -File deploy/deploy.ps1
#   powershell -File deploy/deploy.ps1 -App <instance>
param(
    # (?-i) and \z on purpose: ValidatePattern ignores case by default, and $
    # also matches before a trailing newline.
    [ValidatePattern('^(?-i)[a-z][a-z0-9_]*\z')]
    [string]$App = "market"
)
$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent $PSScriptRoot
$Project = Join-Path $RepoRoot "src\Market.Web\Market.Web.csproj"
$Release = Get-Date -Format "yyyyMMddHHmmss"
$PublishDir = Join-Path $env:TEMP "market-publish-$Release"

$VpsHost = "159.194.208.187"
$VpsUser = "root"
$KeyPath = "$HOME\.ssh\glazov_vps_ed25519"
$RemoteReleasesDir = "/srv/$App/releases"
$RemoteReleaseDir = "$RemoteReleasesDir/$Release"

if (-not (Test-Path $KeyPath)) { throw "SSH key not found: $KeyPath" }

Write-Host "== instance: $App =="
& ssh -i $KeyPath -o StrictHostKeyChecking=accept-new "$VpsUser@$VpsHost" "test -d /srv/$App && systemctl is-enabled --quiet $App.service"
if ($LASTEXITCODE -ne 0) { throw "instance '$App' is not set up or is disabled on the node (/srv/$App, $App.service) -- nothing built, nothing uploaded" }

Write-Host "== dotnet publish ($Release) =="
& dotnet publish $Project -c Release -r linux-x64 --self-contained true -o $PublishDir
if ($LASTEXITCODE -ne 0) { throw "dotnet publish exited with code $LASTEXITCODE" }

Write-Host "== uploading release to the node =="
& ssh -i $KeyPath -o StrictHostKeyChecking=accept-new "$VpsUser@$VpsHost" "install -d -m 0755 $RemoteReleasesDir"
if ($LASTEXITCODE -ne 0) { throw "could not prepare $RemoteReleasesDir on the node" }
& scp -i $KeyPath -r "$PublishDir" "${VpsUser}@${VpsHost}:$RemoteReleaseDir"
if ($LASTEXITCODE -ne 0) { throw "scp exited with code $LASTEXITCODE -- release not uploaded, node untouched" }

Write-Host "== atomic swap + health-check (rollback on failure happens on the node) =="
& ssh -i $KeyPath "$VpsUser@$VpsHost" "cd /root/deploy && ./deploy.sh $App $Release /health"
$deployExit = $LASTEXITCODE

Remove-Item -Recurse -Force $PublishDir -ErrorAction SilentlyContinue

if ($deployExit -ne 0) {
    throw "deploy.sh on the node exited with code $deployExit -- see output above; on rollback the site stays live on the previous release"
}
Write-Host "Done: release $Release is live on instance '$App' (see docs/DEPLOYMENT.md for which host name it serves)"
