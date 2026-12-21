$ErrorActionPreference = "Continue"
[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12

$rootDir = $PSScriptRoot
$itemsOutDir = Join-Path $rootDir "assets\items"
$survivorsOutDir = Join-Path $rootDir "assets\survivors"
New-Item -ItemType Directory -Force -Path $itemsOutDir | Out-Null
New-Item -ItemType Directory -Force -Path $survivorsOutDir | Out-Null

$headers = @{
    "User-Agent" = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) RoR2Companion/1.4"
    "Accept"     = "application/json,image/png,*/*"
}
$apiBase = "https://riskofrain2.wiki.gg/api.php"

function Sync-WikiFiles {
    param(
        [hashtable]$FileTitleToId,
        [string]$OutDir,
        [string]$CategoryLabel
    )

    $pending = @{}
    foreach ($fileTitle in $FileTitleToId.Keys) {
        $id = $FileTitleToId[$fileTitle]
        $target = Join-Path $OutDir ($id + ".png")
        if (-not (Test-Path $target) -or ((Get-Item $target).Length -lt 200)) {
            $pending[$fileTitle] = $id
        }
    }

    if ($pending.Count -eq 0) {
        Write-Host "[$CategoryLabel] Todos os icones ja estao baixados em $OutDir." -ForegroundColor Green
        return
    }

    Write-Host "[$CategoryLabel] Baixando $($pending.Count) icones da wiki oficial (riskofrain2.wiki.gg)..." -ForegroundColor Cyan
    $keys = @($pending.Keys)
    $batchSize = 25
    $downloaded = 0

    for ($offset = 0; $offset -lt $keys.Count; $offset += $batchSize) {
        $end = [Math]::Min($offset + $batchSize - 1, $keys.Count - 1)
        $slice = $keys[$offset..$end]
        $fileTitles = $slice | ForEach-Object { "File:" + $_ + ".png" }
        $joined = ($fileTitles | ForEach-Object { [Uri]::EscapeDataString($_) }) -join "|"
        $url = "$($apiBase)?action=query&redirects=1&titles=$joined&prop=imageinfo&iiprop=url&iiurlwidth=128&format=json"

        try {
            $resp = Invoke-RestMethod -Uri $url -Headers $headers -TimeoutSec 25
            if (-not $resp -or -not $resp.query -or -not $resp.query.pages) { continue }

            $normMap = @{}
            if ($resp.query.normalized) {
                foreach ($n in $resp.query.normalized) { $normMap[$n.to] = $n.from }
            }
            $redirMap = @{}
            if ($resp.query.redirects) {
                foreach ($r in $resp.query.redirects) { $redirMap[$r.to] = $r.from }
            }

            foreach ($prop in $resp.query.pages.PSObject.Properties) {
                $page = $prop.Value
                if (-not $page -or -not $page.imageinfo -or $page.imageinfo.Count -eq 0) { continue }

                $ii = $page.imageinfo[0]
                $imgUrl = $ii.thumburl
                if (-not $imgUrl) { $imgUrl = $ii.url }
                if (-not $imgUrl) { continue }

                $pageTitle = $page.title
                $origTitle = $pageTitle
                if ($redirMap.ContainsKey($origTitle)) { $origTitle = $redirMap[$origTitle] }
                if ($normMap.ContainsKey($origTitle)) { $origTitle = $normMap[$origTitle] }

                $cleanOrig = $origTitle -replace '^File:', '' -replace '\.png$', ''
                $cleanPage = $pageTitle -replace '^File:', '' -replace '\.png$', ''

                $targetId = $null
                if ($pending.ContainsKey($cleanOrig)) { $targetId = $pending[$cleanOrig] }
                elseif ($pending.ContainsKey($cleanPage)) { $targetId = $pending[$cleanPage] }
                if (-not $targetId) { continue }

                $outFile = Join-Path $OutDir ($targetId + ".png")
                try {
                    Invoke-WebRequest -Uri $imgUrl -OutFile $outFile -Headers $headers -UseBasicParsing -TimeoutSec 15
                    if ((Test-Path $outFile) -and ((Get-Item $outFile).Length -gt 200)) {
                        $downloaded++
                    } else {
                        Remove-Item -Force $outFile -ErrorAction SilentlyContinue
                    }
                } catch {}
            }
        } catch {
            Write-Host "[$CategoryLabel] Aviso no lote: $($_.Exception.Message)" -ForegroundColor Yellow
        }
    }

    Write-Host "[$CategoryLabel] Baixados $downloaded icones novos (os restantes tambem sao exportados direto do jogo ao abrir o RoR2!)." -ForegroundColor Green
}

# 1. All 21 Survivors (exact File:<Name>.png titles on riskofrain2.wiki.gg)
$survivorMap = @{
    "Commando"   = "commando"
    "Huntress"   = "huntress"
    "Bandit"     = "bandit"
    "MUL-T"      = "mult"
    "Engineer"   = "engineer"
    "Artificer"  = "artificer"
    "Mercenary"  = "mercenary"
    "REX"        = "rex"
    "Loader"     = "loader"
    "Acrid"      = "acrid"
    "Captain"    = "captain"
    "Heretic"    = "heretic"
    "Railgunner" = "railgunner"
    "Void Fiend" = "voidfiend"
    "Seeker"     = "seeker"
    "False Son"  = "falseson"
    "CHEF"       = "chef"
    "Operator"   = "operator"
    "Drifter"    = "drifter"
    "Acolyte"    = "acolyte"
    "Enforcer"   = "enforcer"
}

Sync-WikiFiles -FileTitleToId $survivorMap -OutDir $survivorsOutDir -CategoryLabel "Sobreviventes"

# 2. All 162 Items parsed directly from src\Data\ItemsCatalog.cs
$catalogFile = Join-Path $rootDir "src\Data\ItemsCatalog.cs"
$itemMap = @{}
if (Test-Path $catalogFile) {
    $content = Get-Content -Path $catalogFile -Raw
    $matches = [regex]::Matches($content, 'Add\("([^"]+)",\s*"([^"]+)"')
    foreach ($m in $matches) {
        $id = $m.Groups[1].Value
        $name = $m.Groups[2].Value
        if ($name -eq "Spinel Tonic (Ativo)") { $name = "Spinel Tonic" }
        if (-not $itemMap.ContainsKey($name)) {
            $itemMap[$name] = $id
        }
    }
}

Sync-WikiFiles -FileTitleToId $itemMap -OutDir $itemsOutDir -CategoryLabel "Itens"
