param(
    [string]$GameDir = "",
    [string]$BepInExDir = "",
    [switch]$Uninstall
)

$ErrorActionPreference = "Stop"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

Write-Host "=== Compilador e Instalador Automatico - RoR2 Companion Bridge (BepInEx) ===" -ForegroundColor Cyan

# 1. Localizar pasta do Risk of Rain 2 (Managed DLLs)
$candidateGames = @(
    $GameDir,
    "C:\Program Files (x86)\Steam\steamapps\common\Risk of Rain 2",
    "C:\Program Files\Steam\steamapps\common\Risk of Rain 2",
    "D:\SteamLibrary\steamapps\common\Risk of Rain 2",
    "E:\SteamLibrary\steamapps\common\Risk of Rain 2",
    "F:\SteamLibrary\steamapps\common\Risk of Rain 2"
)

$managedDir = $null
foreach ($g in $candidateGames) {
    if (-not [string]::IsNullOrWhiteSpace($g)) {
        $m = Join-Path $g "Risk of Rain 2_Data\Managed"
        if (Test-Path (Join-Path $m "RoR2.dll")) {
            $GameDir = $g
            $managedDir = $m
            break
        }
    }
}

if (-not $managedDir) {
    Write-Host "Nao encontrei a pasta do Risk of Rain 2 automaticamente." -ForegroundColor Yellow
    Write-Host "Rode passando o caminho do jogo, exemplo:" -ForegroundColor Yellow
    Write-Host '  powershell -ExecutionPolicy Bypass -File .\bepinex-bridge\build-and-install-mod.ps1 -GameDir "D:\Games\Risk of Rain 2"'
    exit 1
}
Write-Host "Jogo encontrado: $GameDir" -ForegroundColor Green

# Modo desinstalacao limpa
if ($Uninstall) {
    $pluginDir = Join-Path $GameDir "BepInEx\plugins\RoR2CompanionBridge"
    if (Test-Path $pluginDir) {
        Remove-Item -Recurse -Force $pluginDir
        Write-Host "Plugin removido: $pluginDir" -ForegroundColor Yellow
    }
    Write-Host "Se quiser remover tambem o BepInEx da pasta do jogo, apague: winhttp.dll, doorstop_config.ini e a pasta BepInEx." -ForegroundColor Cyan
    exit 0
}

# 2. Localizar BepInEx (pasta do jogo, r2modman ou Gale)
$candidateBep = @()
if (-not [string]::IsNullOrWhiteSpace($BepInExDir)) { $candidateBep += $BepInExDir }
$candidateBep += (Join-Path $GameDir "BepInEx")

$roaming = [Environment]::GetFolderPath("ApplicationData")
$r2Profiles = Join-Path $roaming "r2modmanPlus-local\RiskOfRain2\profiles"
if (Test-Path $r2Profiles) {
    Get-ChildItem -Path $r2Profiles -Directory | ForEach-Object {
        $candidateBep += (Join-Path $_.FullName "BepInEx")
    }
}
$galeProfiles = Join-Path $roaming "com.kesomannen.gale\ror2\profiles"
if (Test-Path $galeProfiles) {
    Get-ChildItem -Path $galeProfiles -Directory | ForEach-Object {
        $candidateBep += (Join-Path $_.FullName "BepInEx")
    }
}

$bepCoreDll = $null
$resolvedBepDir = $null
foreach ($b in $candidateBep) {
    $dll = Join-Path $b "core\BepInEx.dll"
    if (Test-Path $dll) {
        $bepCoreDll = $dll
        $resolvedBepDir = $b
        break
    }
}

# 2B. Se nao encontrou BepInEx, baixar e instalar o BepInExPack oficial do RoR2 automaticamente!
if (-not $bepCoreDll) {
    Write-Host "BepInEx ainda nao instalado. Baixando BepInExPack oficial do Risk of Rain 2 automaticamente..." -ForegroundColor Yellow
    $tempBase = Join-Path $env:TEMP ("ror2_bepinex_install_" + [Guid]::NewGuid().ToString("N"))
    $zipPath = Join-Path $tempBase "bepinex.zip"
    $extractDir = Join-Path $tempBase "extracted"
    New-Item -ItemType Directory -Force -Path $extractDir | Out-Null

    $downloadUrl = $null
    try {
        $tsPkg = Invoke-RestMethod -Uri "https://thunderstore.io/api/experimental/package/bbepis/BepInExPack/" -TimeoutSec 20
        if ($tsPkg -and $tsPkg.latest -and $tsPkg.latest.download_url) {
            $downloadUrl = $tsPkg.latest.download_url
            Write-Host "Fonte oficial Thunderstore (bbepis/BepInExPack): $downloadUrl" -ForegroundColor Cyan
        }
    } catch {
        Write-Host "Thunderstore indisponivel no momento, tentando GitHub oficial do BepInEx..." -ForegroundColor Yellow
    }

    if (-not $downloadUrl) {
        try {
            $ghRel = Invoke-RestMethod -Uri "https://api.github.com/repos/BepInEx/BepInEx/releases/latest" -Headers @{ "User-Agent" = "RoR2CompanionInstaller" } -TimeoutSec 20
            $asset = $ghRel.assets | Where-Object { $_.name -like "BepInEx_win_x64_*.zip" } | Select-Object -First 1
            if ($asset) {
                $downloadUrl = $asset.browser_download_url
                Write-Host "Fonte oficial GitHub (BepInEx x64): $downloadUrl" -ForegroundColor Cyan
            }
        } catch {
            Write-Host "Erro ao consultar GitHub: $($_.Exception.Message)" -ForegroundColor Red
        }
    }

    if (-not $downloadUrl) {
        throw "Nao foi possivel baixar o BepInEx automaticamente. Verifique sua conexao com a internet ou instale via r2modman."
    }

    Write-Host "Baixando arquivo..." -ForegroundColor Cyan
    Invoke-WebRequest -Uri $downloadUrl -OutFile $zipPath -UseBasicParsing -TimeoutSec 60

    Write-Host "Extraindo para a pasta do jogo ($GameDir)..." -ForegroundColor Cyan
    Expand-Archive -Path $zipPath -DestinationPath $extractDir -Force

    # Thunderstore BepInExPack coloca os arquivos dentro da subpasta BepInExPack/
    $sourceRoot = $extractDir
    $subPack = Join-Path $extractDir "BepInExPack"
    if (Test-Path (Join-Path $subPack "BepInEx\core\BepInEx.dll")) {
        $sourceRoot = $subPack
    }

    Get-ChildItem -Path $sourceRoot -Force | ForEach-Object {
        $dest = Join-Path $GameDir $_.Name
        Copy-Item -Path $_.FullName -Destination $dest -Recurse -Force
    }

    # Limpar temporarios
    try { Remove-Item -Recurse -Force $tempBase } catch {}

    $resolvedBepDir = Join-Path $GameDir "BepInEx"
    $bepCoreDll = Join-Path $resolvedBepDir "core\BepInEx.dll"
    if (-not (Test-Path $bepCoreDll)) {
        throw "Extracao concluida, mas BepInEx.dll nao foi encontrado em $bepCoreDll."
    }
    Write-Host "BepInEx instalado com sucesso em: $resolvedBepDir" -ForegroundColor Green
} else {
    Write-Host "BepInEx encontrado: $resolvedBepDir" -ForegroundColor Green
}

# 2C. Garantir Newtonsoft.Json 12.0.0.0 em BepInEx\core\ (necessario no RoR2 v1.5+ com BepInEx 5.4.21)
$newtonTarget = Join-Path $resolvedBepDir "core\Newtonsoft.Json.dll"
if (-not (Test-Path $newtonTarget)) {
    Write-Host "Instalando dependencia oficial Newtonsoft.Json 12.0.3 (AssemblyVersion 12.0.0.0) em BepInEx\core\..." -ForegroundColor Yellow
    $nTmp = Join-Path $env:TEMP ("ror2_newtonsoft_" + [Guid]::NewGuid().ToString("N"))
    $nZip = Join-Path $nTmp "newtonsoft.zip"
    New-Item -ItemType Directory -Force -Path $nTmp | Out-Null
    try {
        Invoke-WebRequest -Uri "https://www.nuget.org/api/v2/package/Newtonsoft.Json/12.0.3" -OutFile $nZip -UseBasicParsing -TimeoutSec 40
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [System.IO.Compression.ZipFile]::OpenRead($nZip)
        try {
            $entry = $zip.Entries | Where-Object { $_.FullName -eq "lib/netstandard2.0/Newtonsoft.Json.dll" } | Select-Object -First 1
            if (-not $entry) {
                $entry = $zip.Entries | Where-Object { $_.FullName -eq "lib/net45/Newtonsoft.Json.dll" } | Select-Object -First 1
            }
            if ($entry) {
                [System.IO.Compression.ZipFileExtensions]::ExtractToFile($entry, $newtonTarget, $true)
                Write-Host "Newtonsoft.Json 12.0.0.0 instalado com sucesso em: $newtonTarget" -ForegroundColor Green
            } else {
                Write-Host "Aviso: nao encontrei Newtonsoft.Json.dll dentro do pacote NuGet." -ForegroundColor Yellow
            }
        } finally {
            $zip.Dispose()
        }
    } catch {
        Write-Host "Aviso ao baixar Newtonsoft.Json 12.0.3: $($_.Exception.Message)" -ForegroundColor Yellow
    } finally {
        try { Remove-Item -Recurse -Force $nTmp } catch {}
    }
}

# 3. Compilar RoR2CompanionBridge.dll usando csc.exe nativo do Windows
$csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$srcFile = Join-Path $PSScriptRoot "RoR2CompanionBridge.cs"
$outDll = Join-Path $PSScriptRoot "RoR2CompanionBridge.dll"

# v2.0 compiles ONLY against BepInEx + UnityEngine.CoreModule (ZERO RoR2.dll compile-time reference -> immune to Newtonsoft.Json version mismatches!)
$refs = @(
    $bepCoreDll,
    (Join-Path $managedDir "UnityEngine.dll"),
    (Join-Path $managedDir "UnityEngine.CoreModule.dll"),
    (Join-Path $managedDir "netstandard.dll")
)

$argsList = @(
    "/nologo",
    "/target:library",
    "/optimize+",
    "/out:$outDll"
)
foreach ($r in $refs) {
    if (Test-Path $r) { $argsList += "/reference:$r" }
}
$argsList += $srcFile

Write-Host "Compilando RoR2CompanionBridge.dll..." -ForegroundColor Cyan
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Falha ao compilar RoR2CompanionBridge.dll (exit code $LASTEXITCODE)"
}

# 4. Instalar automaticamente em BepInEx\plugins\RoR2CompanionBridge\
$pluginTargetDir = Join-Path $resolvedBepDir "plugins\RoR2CompanionBridge"
New-Item -ItemType Directory -Force -Path $pluginTargetDir | Out-Null
Copy-Item -Force $outDll (Join-Path $pluginTargetDir "RoR2CompanionBridge.dll")

# 5. Garantir HideManagerGameObject = true no BepInEx.cfg (essencial no Unity 2021+ / RoR2!)
$cfgDir = Join-Path $resolvedBepDir "config"
$cfgFile = Join-Path $cfgDir "BepInEx.cfg"
if (Test-Path $cfgFile) {
    $cfgText = Get-Content -Path $cfgFile -Raw
    if ($cfgText -match "HideManagerGameObject\s*=\s*false") {
        $cfgText = $cfgText -replace "HideManagerGameObject\s*=\s*false", "HideManagerGameObject = true"
        Set-Content -Path $cfgFile -Value $cfgText -Encoding UTF8
        Write-Host "Ajustado HideManagerGameObject = true em BepInEx.cfg (evita Unity destruir plugins)." -ForegroundColor Yellow
    }
}

Write-Host ""
Write-Host "SUCESSO TOTAL! Tudo instalado em: $pluginTargetDir\RoR2CompanionBridge.dll" -ForegroundColor Green
Write-Host "Agora basta abrir o RoR2Companion.exe e iniciar o Risk of Rain 2 normalmente pela Steam!" -ForegroundColor Cyan
