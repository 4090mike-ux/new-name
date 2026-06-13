@echo off
setlocal

set "REPO_URL=https://github.com/4090mike-ux/new-name.git"
set "INSTALL_DIR=%USERPROFILE%\StarHillDemo"

powershell -NoProfile -ExecutionPolicy Bypass -Command ^
  "$ErrorActionPreference='Stop';" ^
  "$repo=$env:REPO_URL; $dir=$env:INSTALL_DIR;" ^
  "function Has($name){ $null -ne (Get-Command $name -ErrorAction SilentlyContinue) }" ^
  "if(!(Test-Path $dir)){" ^
  "  if(!(Has 'git')){" ^
  "    if(!(Has 'winget')){ throw 'Git is not installed and winget is unavailable.' }" ^
  "    winget install --id Git.Git --exact --accept-package-agreements --accept-source-agreements --silent" ^
  "    $env:Path=[System.Environment]::GetEnvironmentVariable('Path','Machine')+';'+[System.Environment]::GetEnvironmentVariable('Path','User')" ^
  "  }" ^
  "  git clone $repo $dir" ^
  "} else {" ^
  "  Push-Location $dir; try { if(Test-Path '.git'){ git pull --ff-only } } finally { Pop-Location }" ^
  "}" ^
  "$starter=Join-Path $dir 'Start-Game.bat';" ^
  "if(!(Test-Path $starter)){ throw \"Start-Game.bat was not found in $dir\" }" ^
  "Start-Process -FilePath $starter"

set "EXIT_CODE=%ERRORLEVEL%"
if not "%EXIT_CODE%"=="0" (
    echo.
    echo Install/start failed. Press any key to close.
    pause >nul
)

exit /b %EXIT_CODE%
