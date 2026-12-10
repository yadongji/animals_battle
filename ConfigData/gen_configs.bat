@echo off
setlocal
pushd "%~dp0"
if /I "%~1"=="--luban" goto luban
rem The checked-in schema exporter works with Windows PowerShell 5.1 and PowerShell 7.
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\Tools\GenerateConfigs.ps1"
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%

:luban
if not exist "%LUBAN_HOME%\Luban.dll" (
    echo Luban CLI not installed. Set LUBAN_HOME or run without --luban for the bundled schema exporter.
    popd
    exit /b 1
)
rem Native Luban outputs are isolated until the runtime adapter is switched from the bootstrap tables.
dotnet "%LUBAN_HOME%\Luban.dll" -t client -c cs-simple-json -d json --conf "%~dp0luban.conf" -x outputCodeDir="%~dp0..\Artifacts\Luban\CSharp" -x outputDataDir="%~dp0..\Artifacts\Luban\Json"
if errorlevel 1 goto failure
dotnet "%LUBAN_HOME%\Luban.dll" -t client -c lua-lua -d lua --conf "%~dp0luban.conf" -x outputCodeDir="%~dp0..\Artifacts\Luban\Lua" -x outputDataDir="%~dp0..\Artifacts\Luban\Lua"
if errorlevel 1 goto failure
popd
exit /b 0
:failure
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
