@echo off
echo Testing Metro UI...
echo.

echo Building Metro UI version...
dotnet build -c Release

echo.
echo If build succeeded, you can run:
echo   build-and-run.bat
echo.
echo This will launch FreeLLM with the new Metro interface.

pause