param(
    [switch]$SkipInstall,
    [switch]$SkipNativeBuild,
    [switch]$OpenEditor,
    [switch]$ForceBuild
)

$ErrorActionPreference = "Stop"

function Write-Step {
    param([string]$Message)
    Write-Host "[StarHill] $Message"
}

function Get-ProjectRoot {
    return (Resolve-Path (Join-Path $PSScriptRoot "..")).Path
}

function Get-RequiredUnityVersion {
    param([string]$ProjectRoot)

    $versionFile = Join-Path $ProjectRoot "ProjectSettings\ProjectVersion.txt"
    if (-not (Test-Path $versionFile)) {
        return ""
    }

    $line = Get-Content $versionFile | Where-Object { $_ -like "m_EditorVersion:*" } | Select-Object -First 1
    if (-not $line) {
        return ""
    }

    return ($line -replace "m_EditorVersion:\s*", "").Trim()
}

function Find-UnityEditor {
    param(
        [string]$Version,
        [string]$ProjectRoot
    )

    $candidates = New-Object System.Collections.Generic.List[string]

    if ($env:UNITY_EDITOR_PATH -and (Test-Path $env:UNITY_EDITOR_PATH)) {
        $candidates.Add($env:UNITY_EDITOR_PATH)
    }

    if ($Version) {
        $candidates.Add((Join-Path $env:ProgramFiles "Unity\Hub\Editor\$Version\Editor\Unity.exe"))
        $candidates.Add((Join-Path ${env:ProgramFiles(x86)} "Unity\Hub\Editor\$Version\Editor\Unity.exe"))
    }

    $hubEditorRoot = Join-Path $env:ProgramFiles "Unity\Hub\Editor"
    if (Test-Path $hubEditorRoot) {
        Get-ChildItem $hubEditorRoot -Directory |
            Sort-Object Name -Descending |
            ForEach-Object {
                $candidates.Add((Join-Path $_.FullName "Editor\Unity.exe"))
            }
    }

    $legacyEditor = Join-Path $env:ProgramFiles "Unity\Editor\Unity.exe"
    $candidates.Add($legacyEditor)

    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path $candidate)) {
            return (Resolve-Path $candidate).Path
        }
    }

    return $null
}

function Find-UnityHub {
    $candidates = @(
        (Join-Path $env:ProgramFiles "Unity Hub\Unity Hub.exe"),
        (Join-Path ${env:ProgramFiles(x86)} "Unity Hub\Unity Hub.exe"),
        (Join-Path $env:LOCALAPPDATA "Programs\Unity Hub\Unity Hub.exe")
    )

    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path $candidate)) {
            return (Resolve-Path $candidate).Path
        }
    }

    return $null
}

function Test-CommandExists {
    param([string]$Name)
    return $null -ne (Get-Command $Name -ErrorAction SilentlyContinue)
}

function Install-WingetPackage {
    param(
        [string]$Id,
        [string]$DisplayName
    )

    if (-not (Test-CommandExists "winget")) {
        throw "winget is not installed. Install App Installer from Microsoft Store, then run Start-Game.bat again."
    }

    Write-Step "$DisplayName installation check"
    winget list --id $Id --exact --accept-source-agreements *> $null
    if ($LASTEXITCODE -eq 0) {
        Write-Step "$DisplayName is already installed"
        return
    }

    winget install --id $Id --exact --accept-package-agreements --accept-source-agreements --silent
}

function Build-NativeCoreIfPossible {
    param([string]$ProjectRoot)

    if ($SkipNativeBuild) {
        Write-Step "native C++ build skipped"
        return
    }

    if (-not (Test-CommandExists "cmake")) {
        Write-Step "cmake not found; Unity will use the built-in C# fallback for route tracking"
        return
    }

    $sourceDir = Join-Path $ProjectRoot "Assets\Plugins\NativeCore"
    $buildDir = Join-Path $ProjectRoot "Library\NativeCoreBuild"
    $pluginDir = Join-Path $ProjectRoot "Assets\Plugins\x86_64"

    if (-not (Test-Path $sourceDir)) {
        return
    }

    New-Item -ItemType Directory -Force -Path $buildDir, $pluginDir | Out-Null

    Write-Step "building native C++ route tracker"
    cmake -S $sourceDir -B $buildDir
    cmake --build $buildDir --config Release

    $dll = Get-ChildItem $buildDir -Recurse -Filter "StarHillCore.dll" | Select-Object -First 1
    if ($dll) {
        Copy-Item -Force $dll.FullName (Join-Path $pluginDir "StarHillCore.dll")
        Write-Step "native plugin copied to Assets\Plugins\x86_64"
    } else {
        Write-Step "native DLL was not produced; C# fallback remains active"
    }
}

function Get-SourceNewestWriteTime {
    param([string]$ProjectRoot)

    $paths = @(
        (Join-Path $ProjectRoot "Assets"),
        (Join-Path $ProjectRoot "Packages"),
        (Join-Path $ProjectRoot "ProjectSettings")
    )

    $newest = [datetime]::MinValue
    foreach ($path in $paths) {
        if (-not (Test-Path $path)) {
            continue
        }

        Get-ChildItem $path -Recurse -File |
            ForEach-Object {
                if ($_.LastWriteTime -gt $newest) {
                    $newest = $_.LastWriteTime
                }
            }
    }

    return $newest
}

function Test-BuildNeeded {
    param(
        [string]$ProjectRoot,
        [string]$ExecutablePath
    )

    if ($ForceBuild) {
        return $true
    }

    if (-not (Test-Path $ExecutablePath)) {
        return $true
    }

    $sourceNewest = Get-SourceNewestWriteTime $ProjectRoot
    $exeTime = (Get-Item $ExecutablePath).LastWriteTime
    return $sourceNewest -gt $exeTime
}

function Join-ProcessArguments {
    param([string[]]$Arguments)

    $quoted = foreach ($argument in $Arguments) {
        if ($null -eq $argument) {
            '""'
        } elseif ($argument -match '[\s"]') {
            $escaped = $argument -replace '"', '\"'
            '"' + $escaped + '"'
        } else {
            $argument
        }
    }

    return ($quoted -join " ")
}

function Build-UnityPlayer {
    param(
        [string]$Unity,
        [string]$ProjectRoot,
        [string]$ExecutablePath
    )

    if (-not (Test-BuildNeeded -ProjectRoot $ProjectRoot -ExecutablePath $ExecutablePath)) {
        Write-Step "existing build is current"
        return
    }

    $logPath = Join-Path $ProjectRoot "Builds\unity-build.log"
    New-Item -ItemType Directory -Force -Path (Split-Path $logPath -Parent) | Out-Null

    Write-Step "building Windows player"
    $arguments = @(
        "-batchmode",
        "-quit",
        "-nographics",
        "-projectPath",
        $ProjectRoot,
        "-executeMethod",
        "StarHillBuild.BuildWindows",
        "-logFile",
        $logPath
    )

    $argumentLine = Join-ProcessArguments $arguments
    $process = Start-Process -FilePath $Unity -ArgumentList $argumentLine -Wait -PassThru
    if ($process.ExitCode -ne 0) {
        Write-Host ""
        Write-Host "Unity build failed. Last log lines:"
        if (Test-Path $logPath) {
            Get-Content $logPath -Tail 80
        }
        throw "Unity build failed with exit code $($process.ExitCode). See $logPath"
    }

    if (-not (Test-Path $ExecutablePath)) {
        throw "Build finished but executable was not found: $ExecutablePath"
    }
}

$projectRoot = Get-ProjectRoot
$unityVersion = Get-RequiredUnityVersion $projectRoot

Write-Step "project root: $projectRoot"
if ($unityVersion) {
    Write-Step "target Unity version: $unityVersion"
}

Build-NativeCoreIfPossible $projectRoot

$unity = Find-UnityEditor -Version $unityVersion -ProjectRoot $projectRoot
if (-not $unity -and -not $SkipInstall) {
    Write-Step "Unity Editor not found; installing Unity Hub and Unity 2022 LTS through winget"
    Install-WingetPackage -Id "Unity.UnityHub" -DisplayName "Unity Hub"
    Install-WingetPackage -Id "Unity.Unity.2022" -DisplayName "Unity 2022 LTS"
    $unity = Find-UnityEditor -Version $unityVersion -ProjectRoot $projectRoot
}

if ($unity) {
    if ($OpenEditor) {
        Write-Step "starting Unity Editor"
        Start-Process -FilePath $unity -ArgumentList @("-projectPath", $projectRoot)
        exit 0
    }

    $gameExe = Join-Path $projectRoot "Builds\StarHillDemo\StarHillDemo.exe"
    Build-UnityPlayer -Unity $unity -ProjectRoot $projectRoot -ExecutablePath $gameExe
    Write-Step "starting game"
    Start-Process -FilePath $gameExe -WorkingDirectory (Split-Path $gameExe -Parent)
    exit 0
}

$hub = Find-UnityHub
if ($hub) {
    Write-Step "Unity Editor was not found, opening Unity Hub so the project can be added manually"
    Start-Process -FilePath $hub
    exit 2
}

throw "Unity could not be found or installed. Install Unity Hub and Unity 2022 LTS, then run Start-Game.bat again."
