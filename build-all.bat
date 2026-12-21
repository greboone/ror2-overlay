@echo off
chcp 65001 >nul
cd /d "%~dp0"

echo ========================================================
echo   RoR2 Companion - Build Automatica Completa
echo ========================================================
echo.

echo [0/3] Fechando instancia anterior do RoR2Companion (se aberta)...
taskkill /F /IM RoR2Companion.exe >nul 2>&1

echo [1/3] Compilando RoR2Companion.exe...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0build.ps1"
if errorlevel 1 (
    echo.
    echo [ERRO] Falha ao compilar RoR2Companion.exe!
    pause
    exit /b 1
)

echo.
echo [2/3] Executando testes automaticos (--self-test)...
"%~dp0RoR2Companion.exe" --self-test
if errorlevel 1 (
    echo.
    echo [ERRO] Os testes automaticos falharam!
    pause
    exit /b 1
)

echo.
echo [3/3] Compilando e instalando mini-mod BepInEx v2.0 (zero-dependency + extrator de icones)...
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0bepinex-bridge\build-and-install-mod.ps1"
if errorlevel 1 (
    echo.
    echo [AVISO] RoR2Companion.exe foi compilado com sucesso, mas houve erro ao instalar o mini-mod BepInEx.
    pause
    exit /b 1
)

echo.
echo ========================================================
echo   BUILD COMPLETA COM 0 ERROS!
echo   Abra RoR2Companion.exe e inicie o Risk of Rain 2.
echo   Os icones oficiais de itens, personagens e skills
echo   serao exportados automaticamente ao abrir o jogo!
echo ========================================================
pause
