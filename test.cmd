@echo off
setlocal
cd /d "%~dp0"
"%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe" /nologo /optimize+ /r:System.Numerics.dll /main:Tests /out:Tests.exe Tests.cs Program.cs Microphone.cs Detector.cs || exit /b 1
Tests.exe
exit /b %errorlevel%
