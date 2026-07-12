@echo off
echo Publikowanie Virtual Casino...
dotnet publish VirtualCasino.WinForms\VirtualCasino.WinForms.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o single
if %ERRORLEVEL% neq 0 ( echo BLAD! && pause && exit /b 1 )
echo.
echo GOTOWE! Plik: single\VirtualCasino.WinForms.exe
echo Mozesz go skopiowac gdziekolwiek i uruchomic bez instalacji.
echo.
pause
