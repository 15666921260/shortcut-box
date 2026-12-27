@echo off
setlocal
set "ROOT=%~dp0"
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo [ERROR] .NET Framework 4.x C# compiler ^(csc.exe^) was not found.
  exit /b 1
)
set "STAGE=%ROOT%.tmp\testbuild"
if not exist "%STAGE%" mkdir "%STAGE%"
for %%F in (NativeMethods.cs Models.cs Storage.cs Localization.cs ShortcutResolver.cs ShellActions.cs IconService.cs DesktopEntryService.cs) do copy /Y "%ROOT%src\%%F" "%STAGE%\%%F" >nul
copy /Y "%ROOT%tests\SelfTest.cs" "%STAGE%\SelfTest.cs" >nul
if exist "%ROOT%.tmp\selftest-sandbox" rmdir /S /Q "%ROOT%.tmp\selftest-sandbox"
pushd "%STAGE%"
"%CSC%" -nologo -target:exe -codepage:65001 -optimize+ -platform:anycpu -r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:System.Web.Extensions.dll -out:SelfTest.exe *.cs
if errorlevel 1 (
  popd
  exit /b 1
)
popd
"%STAGE%\SelfTest.exe" "%ROOT%.tmp\selftest-sandbox"
exit /b %errorlevel%
