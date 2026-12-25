@echo off
setlocal
cd /d "%~dp0"
set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /optimize+ /r:System.Numerics.dll /out:chups.exe Program.cs Microphone.cs Detector.cs
exit /b %errorlevel%
