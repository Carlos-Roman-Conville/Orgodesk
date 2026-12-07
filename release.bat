@echo off
setlocal
cd /d "%~dp0"
rem Needs the .NET 10 SDK. Uses a copy in ..\..\..\dotnet10\sdk if there is one, else the dotnet on PATH.
set "DOTNET=dotnet"
if exist "%~dp0..\..\..\dotnet10\sdk\dotnet.exe" set "DOTNET=%~dp0..\..\..\dotnet10\sdk\dotnet.exe"
rem Builds the release exe. Orgodesk is free; the Release build itself stops (CS0020 in Sales.cs) until the
rem suite bundle's product id is set in crc-appshell, so the AI connection is never shipped free.
echo Running tests...
"%DOTNET%" test tests\Orgodesk.Core.Tests -nologo -v q
if errorlevel 1 (
    echo Tests failed; not building.
    pause
    goto :eof
)
echo Building the release exe into release\ ...
"%DOTNET%" publish src\Orgodesk.App\Orgodesk.App.csproj -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:DebugType=none -o release -nologo -v q
if errorlevel 1 (
    echo Publish failed. If the error is CS0020 in Sales.cs, the suite bundle's product id is not set yet ^(crc-appshell^).
    pause
    goto :eof
)
copy /y THIRD-PARTY-NOTICES.txt release\ >nul
copy /y CHANGELOG.md release\ >nul
copy /y README-buyers.txt release\ >nul
copy /y legal\EULA.md release\EULA.txt >nul
echo Done: %~dp0release\Orgodesk.exe (with README-buyers.txt, EULA.txt, THIRD-PARTY-NOTICES.txt, CHANGELOG.md; zip all five)
pause
