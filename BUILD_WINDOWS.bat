@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul || (
  echo .NET SDK not found. Install .NET 10 SDK first.
  pause
  exit /b 1
)

dotnet --version
dotnet restore RedZLauncher.build.csproj
if errorlevel 1 goto failed

dotnet build RedZLauncher.build.csproj -c Release --no-restore
if errorlevel 1 goto failed

if not exist dist mkdir dist
set "BUILT="
for /r "bin\Release" %%F in (RedZLauncher.build.exe) do set "BUILT=%%F"
if not defined BUILT (
  echo Build completed, but RedZLauncher.build.exe was not found.
  goto failed
)
copy /y "%BUILT%" "dist\RedZLauncher.exe" >nul
if errorlevel 1 goto failed

echo.
echo Success: dist\RedZLauncher.exe
pause
exit /b 0
:failed
echo.
echo Build failed. Send the error text or screenshot.
pause
exit /b 1
