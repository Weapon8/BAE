@echo off
REM ============================================================
REM  BAE - Boite a eaux - suite TolTem
REM  Build EXE autonome (single-file, self-contained, win-x64)
REM  Sortie : .\exe\BAE.exe  (convention TolTem)
REM ============================================================
echo Nettoyage du dossier exe...
if exist exe rmdir /s /q exe

echo Compilation BAE (self-contained win-x64) -^> .\exe\
dotnet publish BAE.csproj -c Release -r win-x64 --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:IncludeNativeLibrariesForSelfExtract=true ^
  -p:DebugType=None -p:DebugSymbols=false ^
  -o exe

echo.
if exist exe\BAE.exe (
  echo OK : exe\BAE.exe
) else (
  echo ECHEC : voir les erreurs ci-dessus.
)
echo.
pause
