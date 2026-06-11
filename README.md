# Desktop Canvas

Desktop Canvas provides Windows 11 desktop canvas panels embedded into the WorkerW/Progman desktop layer.

## Build

```powershell
dotnet build DesktopCanvas.sln
```

## Run

```powershell
dotnet run --project src/DesktopCanvas.App/DesktopCanvas.App.csproj
```

## Publish

```powershell
dotnet publish src/DesktopCanvas.App/DesktopCanvas.App.csproj -c Release -r win-x64 --self-contained false
```

Publish output:

```text
src/DesktopCanvas.App/bin/Release/net9.0-windows/win-x64/publish/
```

## Installer

Requires:

- .NET 9 SDK
- Inno Setup 6

Build a self-contained installer:

```bat
build-installer.bat
```

Installer output:

```text
output\installer\DesktopCanvasSetup.exe
```

## Data

Canvas data is stored at:

```text
%LOCALAPPDATA%\DesktopCanvas\canvases.json
```

## Version 1 Limits

- Primary monitor only.
- WorkerW/Progman integration is best effort and uses a non-official desktop layer.
- Rich text, images, and multi-monitor support are not included.
# DesktopCanvas
