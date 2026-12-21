# Stops the demo API started by demo-setup.ps1 and deletes its temp folder.
param([string]$DemoRoot = (Join-Path $env:TEMP "ghcaa-demo"))

$pidFile = Join-Path $DemoRoot "api.pid"
if (Test-Path $pidFile) {
    $id = [int](Get-Content $pidFile)
    Stop-Process -Id $id -Force -ErrorAction SilentlyContinue
    Wait-Process -Id $id -Timeout 10 -ErrorAction SilentlyContinue
}
if (Test-Path $DemoRoot) { Remove-Item -Recurse -Force $DemoRoot }
Write-Host "Demo API stopped and $DemoRoot removed."
