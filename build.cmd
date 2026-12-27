@echo off
setlocal
set "ROOT=%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [ERROR] .NET Framework 4.x C# compiler ^(csc.exe^) was not found.
  exit /b 1
)
if not exist "%ROOT%dist" mkdir "%ROOT%dist"
if not exist "%ROOT%.tmp" mkdir "%ROOT%.tmp"
set "REFS=-r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:System.Web.Extensions.dll"

if not exist "%ROOT%assets\app.ico" (
  echo Generating application icon ...
  "%CSC%" -nologo -target:winexe -codepage:65001 -optimize+ -platform:anycpu %REFS% -out:"%ROOT%.tmp\bootstrap.exe" "%ROOT%src\*.cs"
  if errorlevel 1 exit /b 1
  "%ROOT%.tmp\bootstrap.exe" --make-assets "%ROOT%assets"
  if errorlevel 1 exit /b 1
)

echo Building ShortcutBox ...
"%CSC%" -nologo -target:winexe -codepage:65001 -optimize+ -platform:anycpu -win32icon:"%ROOT%assets\app.ico" %REFS% -out:"%ROOT%dist\ShortcutBox.exe" "%ROOT%src\*.cs"
if errorlevel 1 exit /b 1

powershell -NoProfile -Command "$d = Join-Path '%ROOT%dist' ([string][char]0x5FEB + [char]0x6377 + [char]0x76D2 + [char]0x5B50 + '.exe'); Copy-Item -LiteralPath '%ROOT%dist\ShortcutBox.exe' -Destination $d -Force"
if errorlevel 1 exit /b 1

echo.
echo Build OK. Output files:
echo   dist\ShortcutBox.exe
echo   dist\  (Chinese-named copy, identical binary)
exit /b 0
