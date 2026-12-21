param(
    [string]$OutExe = ""
)

$ErrorActionPreference = "Stop"

$netDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$csc = Join-Path $netDir "csc.exe"
$wpfDir = Join-Path $netDir "WPF"
$winMdDir = "C:\Windows\System32\WinMetadata"

if (-not (Test-Path $csc)) {
    throw "Compilador C# (.NET Framework 4.x) nao encontrado em $csc"
}

if ([string]::IsNullOrWhiteSpace($OutExe)) {
    $OutExe = Join-Path $PSScriptRoot "RoR2Companion.exe"
}
$outExe = $OutExe
$sources = Get-ChildItem -Path (Join-Path $PSScriptRoot "src") -Recurse -Filter "*.cs" | ForEach-Object { $_.FullName }

$refs = @(
    "System.dll",
    "System.Core.dll",
    "System.Drawing.dll",
    "System.Windows.Forms.dll",
    "System.Runtime.dll",
    "System.Runtime.Serialization.dll",
    "System.Runtime.WindowsRuntime.dll",
    "System.Runtime.InteropServices.WindowsRuntime.dll",
    "System.Xaml.dll",
    (Join-Path $wpfDir "WindowsBase.dll"),
    (Join-Path $wpfDir "PresentationCore.dll"),
    (Join-Path $wpfDir "PresentationFramework.dll"),
    (Join-Path $winMdDir "Windows.Foundation.winmd"),
    (Join-Path $winMdDir "Windows.Graphics.winmd"),
    (Join-Path $winMdDir "Windows.Media.winmd"),
    (Join-Path $winMdDir "Windows.Storage.winmd")
)

$argsList = @(
    "/nologo",
    "/target:winexe",
    "/optimize+",
    "/platform:anycpu",
    "/out:$outExe"
)

$icoPath = Join-Path $PSScriptRoot "assets\ror2-companion.ico"
if (Test-Path $icoPath) {
    $argsList += "/win32icon:$icoPath"
}

foreach ($r in $refs) {
    $argsList += "/reference:$r"
}
foreach ($s in $sources) {
    $argsList += $s
}

Write-Host "Compilando RoR2Companion.exe com $($sources.Count) arquivos C# (BepInEx Bridge + Windows OCR)..."
& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Falha na compilacao (exit code $LASTEXITCODE)"
}

Write-Host "Build concluido com sucesso: $outExe"
