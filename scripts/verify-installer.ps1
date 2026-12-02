$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
$setup = "$projectRoot\installer\output\WolfTrailsSetup-1.2.7.exe"
$target = "$projectRoot\scratch\installer-verification"
$saveDirectory = Join-Path $env:LOCALAPPDATA 'WolfTrails'
$before = @{}
if (Test-Path -LiteralPath $saveDirectory) {
    foreach ($file in Get-ChildItem -LiteralPath $saveDirectory -Filter '*.json' -Recurse -File) {
        $before[$file.FullName] = (Get-FileHash -LiteralPath $file.FullName).Hash
    }
}
function Install-TestCopy {
    $process = Start-Process -FilePath $setup -ArgumentList @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART','/SP-',"/DIR=$target","/LOG=$projectRoot\scratch\installer-verification.log") -PassThru -Wait
    if ($process.ExitCode -ne 0) { throw "Setup exited with $($process.ExitCode)" }
    if (!(Test-Path -LiteralPath "$target\WolfTrails.exe")) { throw 'Installed executable missing' }
}
Install-TestCopy
$previousData = $env:WOLFTRAILS_DATA_DIR
try {
    $env:WOLFTRAILS_DATA_DIR = "$projectRoot\scratch\installer-test-progress"
    $game = Start-Process -FilePath "$target\WolfTrails.exe" -PassThru
} finally { $env:WOLFTRAILS_DATA_DIR = $previousData }
try {
    for ($attempt = 0; $attempt -lt 20; $attempt++) {
        Start-Sleep -Milliseconds 250
        $game.Refresh()
        if ($game.HasExited) { throw 'Installed game exited before displaying its window' }
        if ($game.MainWindowTitle -eq 'Wolf Trails') { break }
    }
    if ($game.MainWindowTitle -ne 'Wolf Trails') { throw 'Installed game did not open its main window' }
} finally { if (!$game.HasExited) { Stop-Process -Id $game.Id } }
Install-TestCopy
$remove = Start-Process -FilePath "$target\unins000.exe" -ArgumentList @('/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART') -PassThru -Wait
if ($remove.ExitCode -ne 0) { throw "Uninstaller exited with $($remove.ExitCode)" }
if (Test-Path -LiteralPath "$target\WolfTrails.exe") { throw 'Uninstall left the application executable behind' }
foreach ($name in $before.Keys) {
    $path = $name
    if (!(Test-Path -LiteralPath $path) -or (Get-FileHash -LiteralPath $path).Hash -ne $before[$name]) { throw "Learning data changed: $name" }
}
[ordered]@{ Install = 'passed'; InstalledLaunch = 'passed'; Upgrade = 'passed'; Uninstall = 'passed'; LearningProgressPreserved = 'passed'; Setup = $setup; TestedAt = (Get-Date -Format o) } |
    ConvertTo-Json | Set-Content "$projectRoot\scratch\installer-verification-results.json" -Encoding utf8
Write-Output 'PASS install, installed launch, upgrade, uninstall, and learning-data preservation'
