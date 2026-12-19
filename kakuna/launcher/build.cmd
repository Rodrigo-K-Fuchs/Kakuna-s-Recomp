@echo off
rem Builds KakunaLauncher.exe with the C# compiler that comes with Windows (.NET Framework 4.5 or later).
set "FW=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319"
"%FW%\csc.exe" -nologo -target:winexe -optimize+ -out:"%~dp0KakunaLauncher.exe" -r:System.Windows.Forms.dll -r:System.Drawing.dll -r:"%FW%\System.IO.Compression.dll" -r:"%FW%\System.IO.Compression.FileSystem.dll" "%~dp0KakunaLauncher.cs" "%~dp0Bench.cs"
