@echo off
echo Building FreeLLM...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true

echo.
echo Running FreeLLM...
cd bin\Release\net8.0-windows\win-x64\publish
FreeLLM.exe

pause
