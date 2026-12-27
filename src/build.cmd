@echo off
setlocal
pushd "%~dp0"
set "FX=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319"
set "MD=%SystemRoot%\System32\WinMetadata"
set "CFLAGS=/nologo /optimize+ /platform:x64 /codepage:65001 /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Xml.dll /r:System.Core.dll /r:%FX%\System.Runtime.dll /r:%FX%\System.Runtime.InteropServices.WindowsRuntime.dll /r:%MD%\Windows.Foundation.winmd /r:%MD%\Windows.Media.winmd /r:%MD%\Windows.Globalization.winmd /r:%MD%\Windows.Storage.winmd /r:%MD%\Windows.Graphics.winmd"
if /i "%~1"=="test" goto checks
if /i "%~1"=="editor-test" goto editorchecks
"%FX%\csc.exe" %CFLAGS% /target:winexe /win32icon:QingFrame.ico /win32manifest:app.manifest /out:..\QingFrame.exe *.cs
if errorlevel 1 exit /b 1
popd
exit /b 0
:checks
"%FX%\csc.exe" %CFLAGS% /target:exe /main:QingFrame.TestRun /win32icon:QingFrame.ico /win32manifest:app.manifest /out:..\checks\TestRun.exe *.cs ..\checks\TestRun.cs
if errorlevel 1 exit /b 1
popd
exit /b 0
:editorchecks
"%FX%\csc.exe" %CFLAGS% /target:exe /main:QingFrame.EditorTest /win32icon:QingFrame.ico /win32manifest:app.manifest /out:..\checks\EditorTest.exe *.cs ..\checks\EditorTest.cs
if errorlevel 1 exit /b 1
popd
exit /b 0
