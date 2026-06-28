@echo off
REM ============================================================
REM  BAE - Boite a eaux - suite TolTem
REM  Build EXE autonome (self-contained single-file, win-x64)
REM ============================================================
echo Compilation BAE (self-contained win-x64)...
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
echo.
echo EXE : bin\Release\net8.0-windows\win-x64\publish\BAE.exe
echo.
pause
