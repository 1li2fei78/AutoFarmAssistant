param(
    # Stardew Valley game directory. Defaults to the STARDEW_VALLEY_GAME_PATH environment variable.
    [string]$GamePath = $env:STARDEW_VALLEY_GAME_PATH,

    # Directory containing StardewModdingAPI.dll. Defaults to the game directory (SMAPI installs its DLL there).
    [string]$SmapiPath = $env:STARDEW_SMAPI_PATH,

    [ValidateSet('Release', 'Debug')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'

$projectDir = $PSScriptRoot

# Try common install locations when no explicit path was provided.
if (-not $GamePath) {
    $candidates = @(
        'C:\Program Files (x86)\Steam\steamapps\common\Stardew Valley',
        'C:\Program Files\Steam\steamapps\common\Stardew Valley',
        'D:\SteamLibrary\steamapps\common\Stardew Valley',
        'C:\GOG Games\Stardew Valley'
    )
    foreach ($candidate in $candidates) {
        if (Test-Path -LiteralPath (Join-Path $candidate 'Stardew Valley.dll')) {
            $GamePath = $candidate
            break
        }
    }
}

if (-not $GamePath) {
    throw 'Could not find Stardew Valley. Pass -GamePath or set STARDEW_VALLEY_GAME_PATH.'
}
if (-not (Test-Path -LiteralPath (Join-Path $GamePath 'Stardew Valley.dll'))) {
    throw "Stardew Valley.dll not found under '$GamePath'."
}

if (-not $SmapiPath) {
    $SmapiPath = $GamePath
}
if (-not (Test-Path -LiteralPath (Join-Path $SmapiPath 'StardewModdingAPI.dll'))) {
    throw "StardewModdingAPI.dll not found under '$SmapiPath'. Install SMAPI or pass -SmapiPath."
}

$dotnet = (Get-Command dotnet -ErrorAction SilentlyContinue)
if (-not $dotnet) {
    throw 'dotnet SDK not found. Install the .NET 6 SDK (https://dotnet.microsoft.com/download).'
}

& $dotnet.Source build (Join-Path $projectDir 'AutoFarmAssistant.csproj') `
    -c $Configuration `
    -p:GamePath="$GamePath" `
    -p:SmapiPath="$SmapiPath" `
    -nologo

if ($LASTEXITCODE -ne 0) {
    throw "Build failed with exit code $LASTEXITCODE."
}

Write-Host "Build succeeded."
