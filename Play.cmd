@echo off
setlocal
cd /d "%~dp0"
if not defined GODOT if exist "_work\godot.txt" set /p GODOT=<"_work\godot.txt"
if not defined GODOT for %%G in (godot.exe) do set "GODOT=%%~$PATH:G"
if not defined GODOT goto engine
if not exist "%GODOT%" goto engine
if not exist "_work\world\nagrand\world.json" goto setup
if exist "_work\game\arena-items.json" if not exist "_work\arena.ready" goto setup
dotnet build godot\Legends.csproj -nologo -v q || (pause & exit /b 1)
if not exist "godot\.godot\global_script_class_cache.cfg" (
    "%GODOT%" --headless --path godot --import || (pause & exit /b 1)
)
start "" "%GODOT%" --path godot -- %*
exit /b %errorlevel%

:engine
echo Set GODOT to the full path of the Godot 4.6.3 .NET executable. See README.md.
pause
exit /b 1

:setup
echo Run python tools\setup.py "path to your TBC 2.4.3 client" first. See README.md.
pause
exit /b 1
