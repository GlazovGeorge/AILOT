# deploy/deploy.ps1 -- publish Ailot.Web, apply EF migrations, deploy atomically to the web node.
#
# The node hosts several applications; the instance is a parameter, not a constant:
# -App names the node application (its unit, database, /srv directory and log names).
# Defaults to "ailot".
#
# -App must name an instance that is set up and enabled on the node. Names are lowercase,
# exactly as the node's units are; anything else is refused before the build.
#
# Target node: the "web" pair from GLAZOV.INFRASTRUCTURE/nodes/web. Applications (services)
# live on 5.35.86.145; sites on 193.168.48.63. This app is a service, so the default is the
# services node; GLAZOV_VPS_HOST overrides it (fixtures, a future node move).
#
# Order, all-or-nothing where it matters:
#   1. publish locally as self-contained linux-x64 (the node has no .NET SDK);
#   2. generate an idempotent EF migration script and apply it on the node BEFORE the
#      swap -- a release that expects columns the database does not have fails its
#      health check and rolls back; migrations are idempotent, so a re-run is safe;
#   3. upload the release under /srv/<app>/releases/<stamp>;
#   4. call the node's /root/deploy/deploy.sh (generic atomic swap shared by every
#      app: symlink swap, service restart, /health check with the app Host header,
#      automatic rollback to the previous release on failure).
#
# The database password is read from /srv/secrets/<app>.env on the node and never
# printed or passed through the local machine.
#
# ASCII only in this file on purpose: Windows PowerShell 5.1 reads a UTF-8 file
# without BOM as ANSI, which corrupts non-ASCII characters and breaks the parser.
#
#   powershell -File deploy/deploy.ps1
#   powershell -File deploy/deploy.ps1 -App ailot -Domain ailot.glazov.tech
param(
    # (?-i) and \z on purpose: ValidatePattern ignores case by default, and $
    # also matches before a trailing newline.
    [ValidatePattern('^(?-i)[a-z][a-z0-9_]*\z')]
    [string]$App = "ailot",

    # The node is a setting, not a constant: the old one was lost with Beget in
    # November 2026. $env:GLAZOV_VPS_HOST wins over the default.
    [ValidatePattern('^[0-9A-Za-z][0-9A-Za-z.\-]*$')]
    [string]$NodeHost = $(if ($env:GLAZOV_VPS_HOST) { $env:GLAZOV_VPS_HOST } else { "5.35.86.145" }),

    # Public host name of the instance; used for the health-check Host header.
    # Empty -- deploy.sh takes it from the app's nginx site on the node.
    [ValidatePattern('^$|^[A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?(\.[A-Za-z0-9]([A-Za-z0-9-]{0,61}[A-Za-z0-9])?)*$')]
    [string]$Domain = "ailot.glazov.tech"
)
$ErrorActionPreference = "Stop"

$RepoRoot = Split-Path -Parent $PSScriptRoot
$WebProject = Join-Path $RepoRoot "src\Ailot.Web\Ailot.Web.csproj"
$InfraProject = Join-Path $RepoRoot "src\Ailot.Infrastructure\Ailot.Infrastructure.csproj"
$Release = Get-Date -Format "yyyyMMddHHmmss"
$PublishDir = Join-Path $env:TEMP "ailot-publish-$Release"
$SchemaFile = Join-Path $env:TEMP "ailot-schema-$Release.sql"

$VpsUser = "root"
$KeyPath = "$HOME\.ssh\glazov_vps_ed25519"
$RemoteReleasesDir = "/srv/$App/releases"
$RemoteReleaseDir = "$RemoteReleasesDir/$Release"
$RemoteSchema = "/tmp/ailot-schema-$Release.sql"

if (-not (Test-Path $KeyPath)) { throw "SSH key not found: $KeyPath" }

# An offline build must not fail on the NuGet audit warning: NU1900 ("vulnerability
# data could not be downloaded") is promoted to an error by TreatWarningsAsErrors in
# Directory.Build.props. Only that restore warning is suppressed; the audit itself
# still runs whenever the feed is reachable (the artifact does not depend on it).
# The offline restore on this machine dies silently without single-node, serial
# MSBuild (see the project journal): -m:1 and BuildInParallel=false are required.
$buildProps = @("-p:NoWarn=NU1900", "-m:1", "-p:BuildInParallel=false")

Write-Host "== instance: $App, node: $NodeHost =="
& ssh -i $KeyPath -o StrictHostKeyChecking=accept-new "$VpsUser@$NodeHost" "test -d /srv/$App && systemctl is-enabled --quiet $App.service && test -f /srv/secrets/$App.env"
if ($LASTEXITCODE -ne 0) { throw "instance '$App' is not set up or is disabled on the node (/srv/$App, $App.service, /srv/secrets/$App.env) -- nothing built, nothing uploaded" }

Write-Host "== dotnet publish ($Release) =="
& dotnet publish $WebProject -c Release -r linux-x64 --self-contained true -o $PublishDir @buildProps
if ($LASTEXITCODE -ne 0) { throw "dotnet publish exited with code $LASTEXITCODE" }

Write-Host "== EF migration script ($Release) =="
# Build the startup project once for the design-time host, then generate the script
# without rebuilding: dotnet-ef must see the same configuration the app uses.
& dotnet build $WebProject -c Debug @buildProps -v quiet
if ($LASTEXITCODE -ne 0) { throw "dotnet build for the design-time context exited with code $LASTEXITCODE" }
& dotnet ef migrations script --idempotent --no-build --project $InfraProject --startup-project $WebProject --output $SchemaFile
if ($LASTEXITCODE -ne 0) { throw "dotnet ef migrations script exited with code $LASTEXITCODE -- check that the dotnet-ef tool is installed (dotnet tool install --global dotnet-ef)" }

Write-Host "== uploading release and schema to the node =="
& ssh -i $KeyPath -o StrictHostKeyChecking=accept-new "$VpsUser@$NodeHost" "install -d -m 0755 $RemoteReleasesDir"
if ($LASTEXITCODE -ne 0) { throw "could not prepare $RemoteReleasesDir on the node" }
& scp -i $KeyPath -r "$PublishDir" "${VpsUser}@${NodeHost}:$RemoteReleaseDir"
if ($LASTEXITCODE -ne 0) { throw "scp exited with code $LASTEXITCODE -- release not uploaded, node untouched" }
& scp -i $KeyPath "$SchemaFile" "${VpsUser}@${NodeHost}:$RemoteSchema"
if ($LASTEXITCODE -ne 0) { throw "scp of the migration script exited with code $LASTEXITCODE -- release not activated, node untouched" }

Write-Host "== applying migrations (idempotent) =="
# The password is read on the node; it never crosses to this machine and is not printed.
$apply = "set -e; PW=`$(grep -m1 '^DB_PASSWORD=' /srv/secrets/$App.env | cut -d= -f2-); PGPASSWORD=`"`$PW`" psql -h 127.0.0.1 -U $App -d $App -v ON_ERROR_STOP=1 -q -f $RemoteSchema; rm -f $RemoteSchema"
& ssh -i $KeyPath "$VpsUser@$NodeHost" $apply
if ($LASTEXITCODE -ne 0) { throw "migrations failed on the node -- the running release is untouched, nothing was swapped" }

Write-Host "== atomic swap + health-check (rollback on failure happens on the node) =="
$deployArgs = "$App $Release /health"
if ($Domain) { $deployArgs = "$deployArgs $Domain" }
& ssh -i $KeyPath "$VpsUser@$NodeHost" "cd /root/deploy && ./deploy.sh $deployArgs"
$deployExit = $LASTEXITCODE

Remove-Item -Recurse -Force $PublishDir -ErrorAction SilentlyContinue
Remove-Item -Force $SchemaFile -ErrorAction SilentlyContinue

if ($deployExit -ne 0) {
    throw "deploy.sh on the node exited with code $deployExit -- review the output above; on rollback the site stays live on the previous release"
}
Write-Host "Done: release $Release is live on instance '$App' at $Domain"
