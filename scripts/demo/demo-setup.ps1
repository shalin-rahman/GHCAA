# Starts a throwaway copy of the API for recording scripts/demo/demo.tape.
# Everything lives under a temp folder: a Release publish, a copy of profiles/default and a new SQLite file.
# The repo's .env is never read, because the exe runs from the temp folder.
# Stop it with scripts/demo/demo-teardown.ps1.
param(
    [int]$Port = 5199,
    [string]$DemoRoot = (Join-Path $env:TEMP "ghcaa-demo")
)

$ErrorActionPreference = "Stop"
$repo = Resolve-Path (Join-Path $PSScriptRoot "..\..")

if (Test-Path $DemoRoot) { Remove-Item -Recurse -Force $DemoRoot }
$app = Join-Path $DemoRoot "app"
New-Item -ItemType Directory -Force $app | Out-Null

Write-Host "Publishing the API to $app"
dotnet publish (Join-Path $repo "GHCAA.API\GHCAA.API.csproj") -c Release -o $app --nologo -v quiet
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed" }

Copy-Item -Recurse (Join-Path $repo "profiles\default") (Join-Path $app "profiles\default")

$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:ASPNETCORE_URLS = "http://127.0.0.1:$Port"
$env:ORG_PROFILE = "default"
$env:DatabaseProvider = "Sqlite"
# SQLite has no migrations; the Visual profile builds the schema with EnsureCreated and loads the sample data.
# It also turns on the Playwright test-token middleware, so the API listens on 127.0.0.1 only.
$env:ASP_SEED_PROFILE = "Visual"
$env:ConnectionStrings__SqliteConnection = "Data Source=$(Join-Path $DemoRoot 'demo.db')"

$log = Join-Path $DemoRoot "api.log"
$proc = Start-Process -FilePath (Join-Path $app "GHCAA.API.exe") -ArgumentList "--contentRoot", $app `
    -WorkingDirectory $app -RedirectStandardOutput $log -RedirectStandardError "$log.err" -PassThru -WindowStyle Hidden
$proc.Id | Set-Content (Join-Path $DemoRoot "api.pid")

$health = "http://127.0.0.1:$Port/health/live"
for ($i = 0; $i -lt 60; $i++) {
    Start-Sleep -Seconds 2
    try {
        if ((Invoke-WebRequest $health -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200) {
            Write-Host "API is up on http://127.0.0.1:$Port (pid $($proc.Id)). Record with: vhs scripts/demo/demo.tape"
            exit 0
        }
    } catch { }
    if ($proc.HasExited) { break }
}
throw "API did not answer $health. See $log and $log.err"
