param(
    [string]$RepoUrl = "https://github.com/4090mike-ux/new-name.git",
    [string]$InstallDir = "$env:USERPROFILE\StarHillDemo"
)

$ErrorActionPreference = "Stop"

function Test-CommandExists {
    param([string]$Name)
    return $null -ne (Get-Command $Name -ErrorAction SilentlyContinue)
}

if (-not (Test-Path $InstallDir)) {
    if (-not (Test-CommandExists "git")) {
        if (-not (Test-CommandExists "winget")) {
            throw "git is not installed and winget is unavailable. Install Git, then run this script again."
        }

        winget install --id Git.Git --exact --accept-package-agreements --accept-source-agreements --silent
        $env:Path = [System.Environment]::GetEnvironmentVariable("Path", "Machine") + ";" + [System.Environment]::GetEnvironmentVariable("Path", "User")
    }

    git clone $RepoUrl $InstallDir
} else {
    Push-Location $InstallDir
    try {
        if (Test-Path ".git") {
            git pull --ff-only
        }
    } finally {
        Pop-Location
    }
}

$starter = Join-Path $InstallDir "Start-Game.bat"
if (-not (Test-Path $starter)) {
    throw "Start-Game.bat was not found in $InstallDir"
}

Start-Process -FilePath $starter
