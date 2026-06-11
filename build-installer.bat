@echo off
setlocal EnableExtensions

set "ROOT=%~dp0"
set "PROJECT=%ROOT%src\DesktopCanvas.App\DesktopCanvas.App.csproj"
set "ISS=%ROOT%installer\DesktopCanvas.iss"
set "PUBLISH_DIR=%ROOT%src\DesktopCanvas.App\bin\Release\net9.0-windows\win-x64\publish"
set "OUTPUT_EXE=%ROOT%output\installer\DesktopCanvasSetup.exe"

echo.
echo === Desktop Canvas installer build ===
echo.

pushd "%ROOT%" >nul

call :require_dotnet_sdk
if errorlevel 1 goto fail

call :find_iscc
if errorlevel 1 goto fail

if not exist "%PROJECT%" (
    echo [ERROR] Project file not found:
    echo         %PROJECT%
    goto fail
)

if not exist "%ISS%" (
    echo [ERROR] Inno Setup script not found:
    echo         %ISS%
    goto fail
)

echo [1/2] Publishing self-contained win-x64 app...
dotnet publish "%PROJECT%" -c Release -r win-x64 --self-contained true
if errorlevel 1 goto fail

if not exist "%PUBLISH_DIR%\DesktopCanvas.App.exe" (
    echo [ERROR] Publish output executable was not created:
    echo         %PUBLISH_DIR%\DesktopCanvas.App.exe
    goto fail
)

echo.
echo [2/2] Building installer with Inno Setup...
"%ISCC%" "%ISS%"
if errorlevel 1 goto fail

if not exist "%OUTPUT_EXE%" (
    echo [ERROR] Installer was not created:
    echo         %OUTPUT_EXE%
    goto fail
)

echo.
echo [OK] Installer created:
echo      %OUTPUT_EXE%
echo.
popd >nul
pause
exit /b 0

:require_dotnet_sdk
where dotnet >nul 2>nul
if errorlevel 1 (
    echo [ERROR] dotnet was not found in PATH.
    echo         Install the .NET 9 SDK, then run this file again.
    exit /b 1
)

dotnet --list-sdks | findstr /r "^[0-9]" >nul 2>nul
if errorlevel 1 (
    echo [ERROR] No .NET SDK was found.
    echo         Install the .NET 9 SDK, then run this file again.
    echo.
    dotnet --info
    exit /b 1
)

exit /b 0

:find_iscc
set "ISCC="

for %%I in (ISCC.exe) do (
    if not "%%~$PATH:I"=="" set "ISCC=%%~$PATH:I"
)

if not defined ISCC if exist "%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles(x86)%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%ProgramFiles%\Inno Setup 6\ISCC.exe" set "ISCC=%ProgramFiles%\Inno Setup 6\ISCC.exe"
if not defined ISCC if exist "%LocalAppData%\Programs\Inno Setup 6\ISCC.exe" set "ISCC=%LocalAppData%\Programs\Inno Setup 6\ISCC.exe"

if not defined ISCC (
    echo [ERROR] Inno Setup compiler was not found.
    echo         Install Inno Setup 6 from https://jrsoftware.org/isinfo.php
    echo         or add ISCC.exe to PATH, then run this file again.
    exit /b 1
)

echo [OK] Inno Setup compiler:
echo      %ISCC%
exit /b 0

:fail
echo.
echo [FAILED] Installer build stopped.
echo.
popd >nul
pause
exit /b 1
