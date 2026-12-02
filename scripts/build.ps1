$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path $PSScriptRoot -Parent
dotnet build "$projectRoot\WolfTrails.sln" -c Release
if ($LASTEXITCODE -ne 0) { throw 'Build failed' }
$previousData = $env:WOLFTRAILS_DATA_DIR
try {
    $env:WOLFTRAILS_DATA_DIR = "$projectRoot\scratch\build-test-progress"
    dotnet test "$projectRoot\tests\WolfTrails.Core.Tests" -c Release --no-build
    if ($LASTEXITCODE -ne 0) { throw 'Core tests failed' }
    dotnet run --project "$projectRoot\tests\WolfTrails.App.Smoke" -c Release
    if ($LASTEXITCODE -ne 0) { throw 'WPF smoke tests failed' }
} finally { $env:WOLFTRAILS_DATA_DIR = $previousData }
dotnet publish "$projectRoot\src\WolfTrails.App" -c Release -r win-x64 --self-contained true /p:PublishSingleFile=false -o "$projectRoot\Release"
if ($LASTEXITCODE -ne 0) { throw 'Publish failed; close the game before building' }
& "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe" "$projectRoot\installer\WolfTrails.iss"
if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed' }
