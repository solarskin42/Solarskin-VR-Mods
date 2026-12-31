@echo off
rem Builds Solarskin_VR.exe with the C# compiler that comes with Windows. Nothing to install. Result: build\Solarskin_VR.exe
setlocal
cd /d "%~dp0"
if not exist build mkdir build
if exist build\Solarskin_VR.exe del /q build\Solarskin_VR.exe
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "REF=/r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll"
set "SRC=src\Base.cs src\Jeu.cs src\Boutiques.cs src\Installation.cs src\MisesAJour.cs src\Machine.cs src\Fenetre.cs src\Programme.cs"
"%CSC%" /nologo /codepage:65001 /optimize+ /warn:4 /platform:x64 /target:winexe /win32icon:src\Mods-VR.ico /win32manifest:src\app.manifest /resource:jeux\mudrunner.json,mudrunner.json /resource:jeux\sonic.json,sonic.json /resource:jeux\steep.json,steep.json /out:build\Solarskin_VR.exe %REF% %SRC% > build\build.log 2>&1
if errorlevel 1 (type build\build.log & echo FAILED >> build\build.log & exit /b 1)
start /wait "" build\Solarskin_VR.exe --check
if not %errorlevel%==42 (echo The program does not start: %errorlevel% >> build\build.log & exit /b 2)
echo OK >> build\build.log
echo Done: build\Solarskin_VR.exe
