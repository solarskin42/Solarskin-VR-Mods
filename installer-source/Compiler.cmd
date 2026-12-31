@echo off
rem Compile l'installateur commun (compilateur C# livre avec Windows), l'essaie, puis fabrique les paquets avec les mods prets a jouer.
rem Resultat : pret\ (a donner aux testeurs) et pret\publication\ (a mettre en ligne). Details : build\compilation.log
setlocal
cd /d "%~dp0"
if not exist build mkdir build
if not exist pret mkdir pret
del /q pret\*.exe build\ancien-*.exe 2>nul
rem Lanceur ouvert pendant la compilation : Windows refuse de l'effacer, mais accepte de le deplacer.
if exist pret\Solarskin_VR.exe move /y pret\Solarskin_VR.exe build\ancien-%RANDOM%.exe >nul
call :tout > build\compilation.log 2>&1
echo code %errorlevel% >> build\compilation.log
exit /b
:tout
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "REF=/r:System.Web.Extensions.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll"
set "SRC=src\Base.cs src\Jeu.cs src\Boutiques.cs src\Installation.cs src\MisesAJour.cs src\Machine.cs src\Fenetre.cs"
"%CSC%" /nologo /codepage:65001 /optimize+ /warn:4 /platform:x64 /out:build\Atelier.exe %REF% %SRC% outils\Atelier.cs || exit /b 1
if exist build\jeux rmdir /s /q build\jeux
xcopy /e /i /q /y jeux build\jeux >nul
build\Atelier.exe essais || exit /b 2
if exist build\integres rmdir /s /q build\integres
if exist pret\packages rmdir /s /q pret\packages
build\Atelier.exe paquets "%~dp0.." "%~dp0pret" || exit /b 3
setlocal enabledelayedexpansion
set "RES="
for %%J in (build\integres\*.json) do set "RES=!RES! /resource:%%J,%%~nxJ"
"%CSC%" /nologo /codepage:65001 /optimize+ /warn:4 /platform:x64 /target:winexe /win32icon:src\Mods-VR.ico /win32manifest:src\app.manifest /out:pret\Solarskin_VR.exe !RES! %REF% %SRC% src\Programme.cs || exit /b 4
endlocal
start /wait "" pret\Solarskin_VR.exe --check
if not %errorlevel%==42 (echo Solarskin_VR.exe ne demarre pas : %errorlevel%& exit /b 5)
copy /y README.md pret\ >nul
build\Atelier.exe publication "%~dp0pret" "%~dp0nouveautes" https://raw.githubusercontent.com/solarskin42/Solarskin-VR-Mods/HEAD/downloads/ || exit /b 6
copy /y depot\README.md pret\publication\ >nul
rem Sources de Steep (LGPL) : a mettre dans la meme release que le mod
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\SteepVR-Mod\MonModVR\package.ps1" || exit /b 9
copy /y "%~dp0..\SteepVR-Mod\MonModVR\dist\steep-source-*.zip" pret\publication\ >nul || exit /b 9
rem Sources de MudRunner (LGPL) : pareil
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\MudrunnerVR-Mod\MudRunnerVR\package.ps1" || exit /b 10
copy /y "%~dp0..\MudrunnerVR-Mod\MudRunnerVR\dist\mudrunner-source-*.zip" pret\publication\ >nul || exit /b 10
rem Sources de Sonic (LGPL) : pareil
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0..\SonicVR-Mod\SonicVR\package.ps1" || exit /b 11
copy /y "%~dp0..\SonicVR-Mod\SonicVR\dist\sonic-source-*.zip" pret\publication\ >nul || exit /b 11
build\Atelier.exe remplacement "%~dp0pret" || exit /b 8
build\Atelier.exe detection "%~dp0pret" || exit /b 7
build\Atelier.exe image "%~dp0pret" "%~dp0build\fenetre.png"
echo TERMINE
exit /b 0
