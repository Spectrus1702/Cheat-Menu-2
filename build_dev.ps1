param(
    [string]$GamePath = "D:\Games Util\The Planet Crafter"
)

$GameManagedPath = Join-Path $GamePath "Planet Crafter_Data\Managed"
$BepInExCorePath = Join-Path $GamePath "BepInEx\core"
$ModDir = Join-Path $GamePath "BepInEx\plugins\CheatMenu_dev"

Write-Host "Building CheatMenu (BuildTest)..."
Write-Host "  Game Managed: $GameManagedPath"
Write-Host "  BepInEx Core: $BepInExCorePath"
Write-Host "  Output:       $ModDir"

dotnet build "$PSScriptRoot\BuildTest.csproj" -c Release `
    -p:GameManagedPath="$GameManagedPath" `
    -p:BepInExCorePath="$BepInExCorePath"

if ($LASTEXITCODE -ne 0) {
    Write-Host "Build failed!" -ForegroundColor Red
    exit $LASTEXITCODE
}

# Create mod directory and copy DLL
New-Item -ItemType Directory -Path $ModDir -Force | Out-Null
$dll = Join-Path $PSScriptRoot "bin\Release\CheatMenu_dev.dll"
if (Test-Path $dll) {
    Copy-Item -Path $dll -Destination (Join-Path $ModDir "CheatMenu_dev.dll") -Force
    Write-Host "Copied CheatMenu_dev.dll" -ForegroundColor Green
} else {
    Write-Host "DLL not found: $dll" -ForegroundColor Red
    exit 1
}

# Copy themes
$ThemesDir = Join-Path $ModDir "Themes"
New-Item -ItemType Directory -Path $ThemesDir -Force | Out-Null
$themePath = Join-Path $PSScriptRoot "Themes\dark_blue_flat.theme"
if (Test-Path $themePath) {
    Copy-Item -Path $themePath -Destination (Join-Path $ThemesDir "dark_blue_flat.theme") -Force
    Write-Host "Copied dark_blue_flat.theme" -ForegroundColor Green
}
Read-Host "Press Enter to exit"
