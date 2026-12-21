# Records assets/demo.gif against a throwaway API on a temp SQLite file.
# Run from the repo root: vhs scripts/demo/demo.tape
Output assets/demo.gif

Set Shell "powershell"
Set FontSize 18
Set Width 1200
Set Height 640
Set TypingSpeed 40ms

Hide
Type "./scripts/demo/demo-setup.ps1 | Out-Null; $api = 'http://127.0.0.1:5199'; Clear-Host"
Enter
Sleep 90s
Show

Type "# GHCAA API, sample profile, fresh SQLite database"
Enter
Sleep 1s

Type "irm $api/health/live"
Enter
Sleep 2s

Type "(irm $api/api/config).branding.fullName"
Enter
Sleep 2s

Type "irm $api/api/lookups/stats"
Enter
Sleep 3s

Type "irm $api/api/events | Select-Object -First 3 title, startDate | Format-Table"
Enter
Sleep 4s

Hide
Type "./scripts/demo/demo-teardown.ps1"
Enter
Sleep 3s
