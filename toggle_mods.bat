@echo off
chcp 65001 >nul
title Probably Stolen - Mod 模式切换
set "TOGGLE_MODS_ARG=%~1"
powershell -NoProfile -ExecutionPolicy Bypass -Command "Invoke-Expression (([System.IO.File]::ReadAllText('%~f0', [System.Text.UTF8Encoding]::new($false))) -replace ('(?s)^.*?#__PS_' + 'START__'), '')"
set "EXITCODE=%errorlevel%"
if /i not "%~1"=="-Check" pause
exit /b %EXITCODE%

#__PS_START__
$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)

$saveDir = Join-Path $env:USERPROFILE 'AppData\LocalLow\Questing Goose Studio\Probably Stolen'
$saveFile = Join-Path $saveDir 'SaveFile.es3'
$backupFile = Join-Path $saveDir 'modOrder.full_backup.json'
$snapshotFile = Join-Path $saveDir 'modOrder.last_snapshot.json'
$keepMods = @('F5ForceSave', 'voc.modifier', 'relic_archive')
$modsDir = 'C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen\Mods'
$localModDir = Join-Path $modsDir 'relic_archive'
$disabledModsDir = 'C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen\Mods_Disabled'
$localModBakDir = Join-Path $disabledModsDir 'relic_archive'
$workshopModDir = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\4348910\3863382855'
$defaultTypeStr = 'System.Collections.Generic.List`1[[System.String, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089]],mscorlib'

if (-not (Test-Path $saveFile)) {
    Write-Host "[错误] 未找到存档配置文件: $saveFile" -ForegroundColor Red
    exit 1
}

function Build-ModOrderJson([string]$typeVal, [string[]]$mods) {
    $escapedType = $typeVal.Replace('\', '\\').Replace('"', '\"')
    if ($mods.Count -eq 0) {
        return '"modOrder":{"__type":"' + $escapedType + '","value":[]}'
    }
    $items = ($mods | ForEach-Object { '"' + $_.Replace('\', '\\').Replace('"', '\"') + '"' }) -join ','
    return '"modOrder":{"__type":"' + $escapedType + '","value":[' + $items + ']}'
}

function Write-ModOrder([string]$rawText, [System.Text.RegularExpressions.Match]$matchObj, [string]$typeVal, [string[]]$mods) {
    $replacement = Build-ModOrderJson $typeVal $mods
    if ($matchObj.Success) {
        $newRaw = $rawText.Substring(0, $matchObj.Index) + $replacement + $rawText.Substring($matchObj.Index + $matchObj.Length)
    }
    else {
        $trimmed = $rawText.TrimEnd()
        if (-not ($trimmed.StartsWith('{') -and $trimmed.EndsWith('}'))) {
            throw 'SaveFile.es3 格式异常，无法插入 modOrder。'
        }
        $inner = $trimmed.Substring(1, $trimmed.Length - 2).Trim()
        $newRaw = if ($inner.Length -gt 0) { '{' + $replacement + ',' + $inner + '}' } else { '{' + $replacement + '}' }
    }
    [System.IO.File]::WriteAllText($saveFile, $newRaw, $utf8NoBom)
}

$raw = [System.IO.File]::ReadAllText($saveFile, $utf8NoBom)
$pattern = '"modOrder":\{[^\}]*\}'
$match = [regex]::Match($raw, $pattern)

$typeStr = $defaultTypeStr
$currentMods = @()
if ($match.Success) {
    $typeMatch = [regex]::Match($match.Value, '"__type":"([^"]*)"')
    if ($typeMatch.Success -and -not [string]::IsNullOrEmpty($typeMatch.Groups[1].Value)) {
        $typeStr = $typeMatch.Groups[1].Value
    }
    $modOrderObj = ("{" + $match.Value + "}" | ConvertFrom-Json).modOrder
    if ($null -ne $modOrderObj.value) {
        if ($modOrderObj.value -is [System.Array]) {
            $currentMods = [string[]]$modOrderObj.value
        } else {
            $currentMods = @([string]$modOrderObj.value)
        }
    }
}

$isVanilla = ($currentMods.Count -eq 0)
$isMinimal = (-not $isVanilla) -and ($currentMods.Count -le $keepMods.Count) -and (($currentMods | Where-Object { $_ -notin $keepMods }).Count -eq 0)
$isFull = (-not $isVanilla) -and (-not $isMinimal)

$modeLabel = if ($isVanilla) { '纯原版模式（0 个 Mod）' } elseif ($isMinimal) { "精简模式（$($currentMods.Count) 个 Mod）" } else { "完整模式（$($currentMods.Count) 个 Mod）" }

function Read-ModBackupList([string]$path) {
    if (-not (Test-Path $path)) { return ,@() }
    $parsed = [System.IO.File]::ReadAllText($path, $utf8NoBom) | ConvertFrom-Json
    if ($parsed -is [System.Array]) { return ,[string[]]$parsed }
    if ($null -ne $parsed) { return ,@([string]$parsed) }
    return ,@()
}

$backupModsList = Read-ModBackupList $backupFile
$backupCount = $backupModsList.Count
$snapshotModsList = Read-ModBackupList $snapshotFile
$snapshotCount = $snapshotModsList.Count

$hasLocalMod = Test-Path $localModDir
$hasLocalBak = Test-Path $localModBakDir
$hasWorkshopMod = Test-Path $workshopModDir
$sourceLabel = if ($hasLocalMod) {
    '本地开发版（Mods\relic_archive，优先覆盖工坊版）'
} elseif ($hasWorkshopMod) {
    '工坊线上版（Steam 创意工坊 3863382855）'
} else {
    '未检测到（本地与工坊均不存在）'
}
$toggleSourceText = if ($hasLocalMod) {
    '[5] 切换为工坊线上版（将本地 relic_archive 移至 Mods_Disabled）'
} elseif ($hasLocalBak) {
    '[5] 切换为本地开发版（将 Mods_Disabled\relic_archive 移回 Mods）'
} else {
    '[5] 切换为本地开发版（未找到备份，需先执行 Release 编译）'
}

Write-Host '==========================================' -ForegroundColor Cyan
Write-Host '   Probably Stolen - Mod 一键切换工具' -ForegroundColor Cyan
Write-Host '==========================================' -ForegroundColor Cyan
Write-Host "当前状态: $modeLabel" -ForegroundColor White
Write-Host "遗物来源: $sourceLabel" -ForegroundColor White
if ($backupCount -gt 0) {
    Write-Host "完整备份: $backupCount 个 Mod" -ForegroundColor Gray
}
if ($snapshotCount -gt 0) {
    Write-Host "读档记录: $snapshotCount 个 Mod" -ForegroundColor Gray
}
Write-Host ''
Write-Host '  [1] 精简模式（仅保留 F5ForceSave、voc.modifier、relic_archive）' -ForegroundColor Green
Write-Host "  [2] 完整模式（恢复完整备份的 $backupCount 个 Mod）" -ForegroundColor Yellow
Write-Host '  [3] 纯原版模式（关闭全部 Mod）' -ForegroundColor Magenta
Write-Host "  [4] 读档模式（恢复上次切换前记录的 $snapshotCount 个 Mod）" -ForegroundColor Blue
Write-Host "  $toggleSourceText" -ForegroundColor Cyan
Write-Host '  [0] 退出' -ForegroundColor Gray
Write-Host ''

if ($env:TOGGLE_MODS_ARG -ieq '-Check') {
    exit 0
}

$choice = (Read-Host '请输入数字选择 (1 / 2 / 3 / 4 / 5 / 0)').Trim()
if ($choice -eq '0' -or [string]::IsNullOrEmpty($choice)) {
    Write-Host '已退出。'
    exit 0
}
if ($choice -notin @('1', '2', '3', '4', '5')) {
    Write-Host '[错误] 无效选项，请输入 1、2、3、4、5 或 0。' -ForegroundColor Red
    exit 1
}

$running = Get-Process -Name 'Probably Stolen' -ErrorAction SilentlyContinue
if ($running) {
    Write-Host ''
    Write-Host '[警告] 检测到《Probably Stolen》正在运行！' -ForegroundColor Yellow
    Write-Host '建议先关闭游戏再切换；若继续写入，需要重启游戏才会生效。' -ForegroundColor Yellow
    $ans = Read-Host '是否继续写入? (Y/N)'
    if ($ans -notin @('Y', 'y', 'yes', 'YES')) {
        Write-Host '已取消操作。'
        exit 0
    }
}

if ($choice -in @('1', '3')) {
    $alreadyTarget = ($choice -eq '1' -and $isMinimal) -or ($choice -eq '3' -and $isVanilla)
    if (-not $alreadyTarget) {
        $snapshotJson = ConvertTo-Json -InputObject $currentMods -Compress
        [System.IO.File]::WriteAllText($snapshotFile, $snapshotJson, $utf8NoBom)
        Write-Host "已记录当前 $($currentMods.Count) 个 Mod 到读档记录。" -ForegroundColor Cyan
    }
    if ($isFull -and $currentMods.Count -gt $keepMods.Count -and $currentMods.Count -ge $backupCount -and -not ($currentMods | Where-Object { $_ -match '\s' })) {
        $backupJson = ConvertTo-Json -InputObject $currentMods -Compress
        [System.IO.File]::WriteAllText($backupFile, $backupJson, $utf8NoBom)
        Write-Host "已更新完整备份（$($currentMods.Count) 个 Mod）。" -ForegroundColor Cyan
    }
}

switch ($choice) {
    '1' {
        Write-ModOrder $raw $match $typeStr $keepMods
        Write-Host "已切换为【精简模式】：仅保留 $($keepMods -join '、')（共 $($keepMods.Count) 个）。" -ForegroundColor Green
    }
    '2' {
        if ($backupModsList.Count -eq 0) {
            Write-Host "[错误] 未找到有效的完整备份文件: $backupFile" -ForegroundColor Red
            exit 1
        }
        Write-ModOrder $raw $match $typeStr $backupModsList
        Write-Host "已切换为【完整模式】：已恢复 $($backupModsList.Count) 个 Mod。" -ForegroundColor Green
    }
    '3' {
        Write-ModOrder $raw $match $typeStr @()
        Write-Host '已切换为【纯原版模式】：已关闭全部 Mod（0 个）。' -ForegroundColor Green
    }
    '4' {
        if (-not (Test-Path $snapshotFile)) {
            Write-Host "[错误] 未找到读档记录文件: $snapshotFile" -ForegroundColor Red
            exit 1
        }
        Write-ModOrder $raw $match $typeStr $snapshotModsList
        Write-Host "已切换为【读档模式】：已恢复上次记录的 $($snapshotModsList.Count) 个 Mod。" -ForegroundColor Green
    }
    '5' {
        if ($hasLocalMod) {
            if (-not (Test-Path $disabledModsDir)) {
                New-Item -ItemType Directory -Path $disabledModsDir -Force | Out-Null
            }
            if (Test-Path $localModBakDir) {
                Remove-Item -Path $localModBakDir -Recurse -Force
            }
            Move-Item -Path $localModDir -Destination $localModBakDir -Force
            Write-Host '已切换为【工坊线上版】：已将本地 relic_archive 移至 Mods_Disabled。' -ForegroundColor Green
            if (-not $hasWorkshopMod) {
                Write-Host '[提示] 未检测到工坊目录 3863382855，请确认已在 Steam 订阅该模组。' -ForegroundColor Yellow
            }
            Write-Host '注意：如需重新发布工坊，请先切回本地开发版或重新执行 Release 编译。' -ForegroundColor Yellow
        } elseif ($hasLocalBak) {
            if (-not (Test-Path $modsDir)) {
                New-Item -ItemType Directory -Path $modsDir -Force | Out-Null
            }
            Move-Item -Path $localModBakDir -Destination $localModDir -Force
            Write-Host '已切换为【本地开发版】：已将 relic_archive 移回 Mods\。' -ForegroundColor Green
        } else {
            Write-Host '[错误] 未找到本地版备份 Mods_Disabled\relic_archive，请先运行 dotnet build RelicArchive.csproj -c Release。' -ForegroundColor Red
            exit 1
        }
    }
}

if ($running) {
    Write-Host '提示：游戏当前正在运行，请重启游戏使新列表生效。' -ForegroundColor Yellow
} else {
    Write-Host '提示：下次启动游戏即可生效。' -ForegroundColor Gray
}
