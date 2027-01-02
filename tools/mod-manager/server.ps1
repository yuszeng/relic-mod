$ErrorActionPreference = 'Stop'
$utf8NoBom = [System.Text.UTF8Encoding]::new($false)

$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoRoot = (Resolve-Path (Join-Path $scriptDir '..\..')).Path
$htmlPath = Join-Path $scriptDir 'index.html'
$workshopVdfPath = Join-Path $repoRoot 'workshop.vdf'
$uploadBatPath = Join-Path $repoRoot 'upload_workshop.bat'
$csprojPath = Join-Path $repoRoot 'RelicArchive.csproj'
$relicManifestPath = Join-Path $repoRoot 'manifest.xml'
$workshopIntroPath = Join-Path $repoRoot 'WorkshopBanners\WORKSHOP_INTRO.md'
$uploadHistoryPath = Join-Path $scriptDir 'upload_history.json'
$uploadLogPath = Join-Path $scriptDir 'steamcmd_last.log'
$workshopCoversPath = Join-Path $scriptDir 'workshop_covers.json'
$steamcmdPath = 'C:\Users\yus\Downloads\steamcmd.exe'

$script:uploadJob = [ordered]@{
    proc = $null
    status = 'idle'
    step = 0
    progress = 0
    stepText = '等待开始上传'
    startedAt = ''
    finishedAt = ''
    exitCode = $null
    needInteractive = $false
    error = ''
}
$script:modImageMap = @{}

$saveDir = Join-Path $env:USERPROFILE 'AppData\LocalLow\Questing Goose Studio\Probably Stolen'
$saveFile = Join-Path $saveDir 'SaveFile.es3'
$backupFile = Join-Path $saveDir 'modOrder.full_backup.json'
$snapshotFile = Join-Path $saveDir 'modOrder.last_snapshot.json'
$presetsFile = Join-Path $saveDir 'modOrder.presets.json'
$auditLogFile = Join-Path $saveDir 'mod-audit.log'

$modsDir = 'C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen\Mods'
$localModDir = Join-Path $modsDir 'relic_archive'
$disabledModsDir = 'C:\Program Files (x86)\Steam\steamapps\common\Probably Stolen\Mods_Disabled'
$localModBakDir = Join-Path $disabledModsDir 'relic_archive'
$workshopRoot = 'C:\Program Files (x86)\Steam\steamapps\workshop\content\4348910'
$workshopRelicDir = Join-Path $workshopRoot '3863382855'

$keepMods = @('F5ForceSave', 'voc.modifier', 'relic_archive')
$defaultTypeStr = 'System.Collections.Generic.List`1[[System.String, mscorlib, Version=4.0.0.0, Culture=neutral, PublicKeyToken=b77a5c561934e089]],mscorlib'

function Read-JsonStringArray([string]$path) {
    if (-not (Test-Path $path)) { return ,@() }
    try {
        $text = [System.IO.File]::ReadAllText($path, $utf8NoBom)
        if ([string]::IsNullOrWhiteSpace($text)) { return ,@() }
        $parsed = $text | ConvertFrom-Json
        if ($parsed -is [System.Array]) { return ,[string[]]$parsed }
        if ($null -ne $parsed) { return ,@([string]$parsed) }
    } catch {}
    return ,@()
}

function Write-JsonStringArray([string]$path, [string[]]$items) {
    $arr = if ($null -eq $items) { @() } else { @($items) }
    $json = ConvertTo-Json -InputObject $arr -Compress
    if ($arr.Count -eq 0) { $json = '[]' }
    [System.IO.File]::WriteAllText($path, $json, $utf8NoBom)
}

function Read-Presets() {
    if (-not (Test-Path $presetsFile)) { return ,@() }
    try {
        $text = [System.IO.File]::ReadAllText($presetsFile, $utf8NoBom)
        if ([string]::IsNullOrWhiteSpace($text)) { return ,@() }
        $parsed = $text | ConvertFrom-Json
        if ($parsed -is [System.Array]) { return ,@($parsed) }
        if ($null -ne $parsed) { return ,@($parsed) }
    } catch {}
    return ,@()
}

function Write-Presets($presets) {
    $arr = if ($null -eq $presets) { @() } else { @($presets) }
    $json = if ($arr.Count -eq 0) { '[]' } else { ConvertTo-Json -InputObject $arr -Depth 5 -Compress }
    [System.IO.File]::WriteAllText($presetsFile, $json, $utf8NoBom)
}

function Get-CurrentModOrder() {
    if (-not (Test-Path $saveFile)) {
        return @{ typeStr = $defaultTypeStr; mods = @(); exists = $false }
    }
    $raw = [System.IO.File]::ReadAllText($saveFile, $utf8NoBom)
    $pattern = '"modOrder":\{[^\}]*\}'
    $match = [regex]::Match($raw, $pattern)
    $typeStr = $defaultTypeStr
    $mods = @()
    if ($match.Success) {
        $typeMatch = [regex]::Match($match.Value, '"__type":"([^"]*)"')
        if ($typeMatch.Success -and -not [string]::IsNullOrEmpty($typeMatch.Groups[1].Value)) {
            $typeStr = $typeMatch.Groups[1].Value
        }
        $obj = ("{" + $match.Value + "}" | ConvertFrom-Json).modOrder
        if ($null -ne $obj.value) {
            if ($obj.value -is [System.Array]) {
                $mods = [string[]]$obj.value
            } else {
                $mods = @([string]$obj.value)
            }
        }
    }
    return @{ typeStr = $typeStr; mods = $mods; exists = $true }
}

function Set-CurrentModOrder([string[]]$mods) {
    if (-not (Test-Path $saveFile)) {
        throw "未找到存档配置文件: $saveFile"
    }
    $raw = [System.IO.File]::ReadAllText($saveFile, $utf8NoBom)
    $pattern = '"modOrder":\{[^\}]*\}'
    $match = [regex]::Match($raw, $pattern)
    $typeStr = $defaultTypeStr
    if ($match.Success) {
        $typeMatch = [regex]::Match($match.Value, '"__type":"([^"]*)"')
        if ($typeMatch.Success -and -not [string]::IsNullOrEmpty($typeMatch.Groups[1].Value)) {
            $typeStr = $typeMatch.Groups[1].Value
        }
    }
    $cleanMods = @($mods | Where-Object { -not [string]::IsNullOrWhiteSpace($_) } | Select-Object -Unique)
    $escapedType = $typeStr.Replace('\', '\\').Replace('"', '\"')
    if ($cleanMods.Count -eq 0) {
        $replacement = '"modOrder":{"__type":"' + $escapedType + '","value":[]}'
    } else {
        $items = ($cleanMods | ForEach-Object { '"' + $_.Replace('\', '\\').Replace('"', '\"') + '"' }) -join ','
        $replacement = '"modOrder":{"__type":"' + $escapedType + '","value":[' + $items + ']}'
    }
    if ($match.Success) {
        $newRaw = $raw.Substring(0, $match.Index) + $replacement + $raw.Substring($match.Index + $match.Length)
    } else {
        $trimmed = $raw.TrimEnd()
        if (-not ($trimmed.StartsWith('{') -and $trimmed.EndsWith('}'))) {
            throw 'SaveFile.es3 格式异常，无法插入 modOrder。'
        }
        $inner = $trimmed.Substring(1, $trimmed.Length - 2).Trim()
        $newRaw = if ($inner.Length -gt 0) { '{' + $replacement + ',' + $inner + '}' } else { '{' + $replacement + '}' }
    }
    [System.IO.File]::WriteAllText($saveFile, $newRaw, $utf8NoBom)
}

function Find-ModPreviewImage([string]$modDir) {
    if ([string]::IsNullOrWhiteSpace($modDir) -or -not (Test-Path $modDir)) { return '' }
    $exts = @('.png', '.jpg', '.jpeg', '.webp', '.gif')
    $names = @('preview', 'icon', 'thumbnail', 'thumb', 'cover')
    $files = @(Get-ChildItem -Path $modDir -File -ErrorAction SilentlyContinue)
    foreach ($base in $names) {
        foreach ($ext in $exts) {
            $target = $base + $ext
            $hit = $files | Where-Object { $_.Name.Equals($target, [System.StringComparison]::OrdinalIgnoreCase) } | Select-Object -First 1
            if ($null -ne $hit) { return $hit.FullName }
        }
    }
    foreach ($sub in @('Textures\Items', 'Textures', 'Assets')) {
        $subDir = Join-Path $modDir $sub
        if (-not (Test-Path $subDir)) { continue }
        foreach ($ext in $exts) {
            $cand = Join-Path $subDir ('preview' + $ext)
            if (Test-Path $cand) { return $cand }
        }
    }
    return ''
}

function Parse-Manifest([string]$manifestPath, [string]$source, [string]$workshopId, [string]$fallbackDir = '') {
    try {
        $content = [System.IO.File]::ReadAllText($manifestPath, $utf8NoBom)
        [xml]$xml = $content
        $root = $xml.DocumentElement
        if ($null -eq $root) { return $null }
        $id = [string]$root.ID
        if ([string]::IsNullOrWhiteSpace($id)) { return $null }
        $name = [string]$root.Name
        if ([string]::IsNullOrWhiteSpace($name)) { $name = $id }
        $author = [string]$root.Author
        $version = [string]$root.ModVersion
        $desc = [string]$root.Description
        if ($desc.Length -gt 240) { $desc = $desc.Substring(0, 240) + '...' }
        $mfDir = Split-Path -Parent $manifestPath
        $imgPath = Find-ModPreviewImage $mfDir
        if ([string]::IsNullOrWhiteSpace($imgPath) -and -not [string]::IsNullOrWhiteSpace($fallbackDir) -and $fallbackDir -ne $mfDir) {
            $imgPath = Find-ModPreviewImage $fallbackDir
        }
        return [ordered]@{
            id = $id.Trim()
            name = $name.Trim()
            author = $author.Trim()
            version = $version.Trim()
            description = $desc.Trim()
            source = $source
            workshopId = $workshopId
            hasLocalOverride = $false
            hasImage = (-not [string]::IsNullOrWhiteSpace($imgPath))
            _imagePath = $imgPath
        }
    } catch {
        return $null
    }
}

function Read-WorkshopCoversCache() {
    $map = @{}
    if (-not (Test-Path $workshopCoversPath)) { return $map }
    try {
        $text = [System.IO.File]::ReadAllText($workshopCoversPath, $utf8NoBom)
        if ([string]::IsNullOrWhiteSpace($text)) { return $map }
        $parsed = $text | ConvertFrom-Json
        if ($null -ne $parsed) {
            foreach ($prop in $parsed.PSObject.Properties) {
                $val = [string]$prop.Value
                if (-not [string]::IsNullOrWhiteSpace($val)) {
                    $map[[string]$prop.Name] = $val
                }
            }
        }
    } catch {}
    return $map
}

function Write-WorkshopCoversCache($map) {
    $ordered = [ordered]@{}
    foreach ($k in ($map.Keys | Sort-Object)) {
        $ordered[$k] = [string]$map[$k]
    }
    $json = ConvertTo-Json -InputObject $ordered -Depth 2
    [System.IO.File]::WriteAllText($workshopCoversPath, $json, $utf8NoBom)
}

function Fetch-WorkshopCovers([bool]$force = $false) {
    $installed = Scan-InstalledMods
    $cache = Read-WorkshopCoversCache
    $targets = @()
    foreach ($m in $installed) {
        $wsId = [string]$m.workshopId
        if ([string]::IsNullOrWhiteSpace($wsId)) { continue }
        if ($force -or (-not [bool]$m.hasImage -and -not $cache.ContainsKey($wsId))) {
            $targets += $wsId
        }
    }
    $targets = @($targets | Select-Object -Unique)
    $fetched = 0
    $failed = 0
    if ($targets.Count -gt 0) {
        for ($i = 0; $i -lt $targets.Count; $i += 50) {
            $end = [Math]::Min($i + 49, $targets.Count - 1)
            $batch = $targets[$i..$end]
            $body = @{ itemcount = $batch.Count }
            for ($j = 0; $j -lt $batch.Count; $j++) {
                $body["publishedfileids[$j]"] = [string]$batch[$j]
            }
            try {
                $resp = Invoke-RestMethod -Uri 'https://api.steampowered.com/ISteamRemoteStorage/GetPublishedFileDetails/v1/' -Method Post -Body $body -TimeoutSec 15
                $details = $resp.response.publishedfiledetails
                if ($null -ne $details) {
                    foreach ($item in $details) {
                        $id = [string]$item.publishedfileid
                        $url = [string]$item.preview_url
                        if ($item.result -eq 1 -and -not [string]::IsNullOrWhiteSpace($url)) {
                            $cache[$id] = $url
                            $fetched++
                        } else {
                            $failed++
                        }
                    }
                }
            } catch {
                $failed += $batch.Count
            }
        }
        Write-WorkshopCoversCache $cache
    }
    return [ordered]@{
        requested = $targets.Count
        fetched = $fetched
        failed = $failed
        totalCached = $cache.Count
    }
}

function Scan-InstalledMods() {
    $map = [ordered]@{}
    $newImageMap = @{}
    $coversCache = Read-WorkshopCoversCache

    if (Test-Path $workshopRoot) {
        $wsDirs = Get-ChildItem -Path $workshopRoot -Directory -ErrorAction SilentlyContinue
        foreach ($d in $wsDirs) {
            $mf = Join-Path $d.FullName 'manifest.xml'
            if (-not (Test-Path $mf)) {
                $mfFound = Get-ChildItem -Path $d.FullName -Filter 'manifest.xml' -Recurse -Depth 2 -ErrorAction SilentlyContinue | Select-Object -First 1
                if ($mfFound) { $mf = $mfFound.FullName } else { continue }
            }
            $info = Parse-Manifest $mf 'workshop' $d.Name $d.FullName
            if ($null -ne $info -and -not $map.Contains($info.id)) {
                $imgPath = [string]$info._imagePath
                $info.Remove('_imagePath')
                if (-not [string]::IsNullOrWhiteSpace($imgPath)) { $newImageMap[$info.id] = $imgPath }
                $map[$info.id] = $info
            }
        }
    }

    if (Test-Path $modsDir) {
        $localDirs = Get-ChildItem -Path $modsDir -Directory -ErrorAction SilentlyContinue
        foreach ($d in $localDirs) {
            $mf = Join-Path $d.FullName 'manifest.xml'
            if (-not (Test-Path $mf)) { continue }
            $info = Parse-Manifest $mf 'local' '' $d.FullName
            if ($null -ne $info) {
                $imgPath = [string]$info._imagePath
                $info.Remove('_imagePath')
                if ($map.Contains($info.id)) {
                    $info.workshopId = $map[$info.id].workshopId
                    $info.hasLocalOverride = $true
                    if ([string]::IsNullOrWhiteSpace($imgPath) -and $newImageMap.ContainsKey($info.id)) {
                        $info.hasImage = $true
                    }
                }
                if (-not [string]::IsNullOrWhiteSpace($imgPath)) { $newImageMap[$info.id] = $imgPath }
                $map[$info.id] = $info
            }
        }
    }

    foreach ($entry in $map.Values) {
        $wsId = [string]$entry.workshopId
        $coverUrl = ''
        if (-not [string]::IsNullOrWhiteSpace($wsId) -and $coversCache.ContainsKey($wsId)) {
            $coverUrl = [string]$coversCache[$wsId]
        }
        $entry['coverUrl'] = $coverUrl
    }

    $script:modImageMap = $newImageMap
    return ,@($map.Values)
}

function Get-AuditHistory() {
    if (-not (Test-Path $auditLogFile)) { return ,@() }
    $lines = [System.IO.File]::ReadAllLines($auditLogFile, $utf8NoBom)
    $sessions = [System.Collections.Generic.List[object]]::new()
    $cur = $null
    foreach ($l in $lines) {
        if ($l -match '^(\S+) \[ModLoader\] audit: (end|start|begin)') {
            if ($matches[2] -eq 'end' -and $null -ne $cur) {
                $sessions.Add($cur)
                $cur = $null
            } else {
                $cur = @{ time = $matches[1]; running = [System.Collections.Generic.List[string]]::new(); total = 0 }
            }
        } elseif ($l -match '^(\S+) \[ModLoader\] audit: (\S+) v.* running=(True|False)') {
            if ($null -eq $cur) {
                $cur = @{ time = $matches[1]; running = [System.Collections.Generic.List[string]]::new(); total = 0 }
            }
            $cur.total++
            if ($matches[3] -eq 'True') { $cur.running.Add($matches[2]) }
        }
    }

    $seenSig = @{}
    $result = [System.Collections.Generic.List[object]]::new()
    $ordered = $sessions | Sort-Object { $_.time } -Descending
    foreach ($s in $ordered) {
        $modsArr = $s.running.ToArray()
        $sig = ($modsArr -join '|')
        if ($seenSig.ContainsKey($sig)) { continue }
        $seenSig[$sig] = $true
        $localTimeStr = $s.time
        try {
            $dt = [DateTimeOffset]::Parse($s.time).ToLocalTime()
            $localTimeStr = $dt.ToString('yyyy-MM-dd HH:mm:ss')
        } catch {}
        $result.Add([ordered]@{
            time = $localTimeStr
            count = $modsArr.Count
            total = $s.total
            mods = $modsArr
        })
        if ($result.Count -ge 12) { break }
    }
    return ,@($result.ToArray())
}

function Read-WorkshopVdf() {
    $res = [ordered]@{
        exists = (Test-Path $workshopVdfPath)
        appid = ''
        publishedfileid = ''
        contentfolder = ''
        previewfile = ''
        changenote = ''
    }
    if (-not $res.exists) { return $res }
    $raw = [System.IO.File]::ReadAllText($workshopVdfPath, $utf8NoBom)
    foreach ($k in @('appid', 'publishedfileid', 'contentfolder', 'previewfile', 'changenote')) {
        $m = [regex]::Match($raw, '(?s)"' + $k + '"\s+"([^"]*)"')
        if ($m.Success) { $res[$k] = $m.Groups[1].Value }
    }
    return $res
}

function Write-WorkshopChangenote([string]$note) {
    if (-not (Test-Path $workshopVdfPath)) {
        throw "未找到 workshop.vdf: $workshopVdfPath"
    }
    # Normalize real CRLF/CR to LF and prevent literal \n escapes in changenote
    $clean = $note -replace "`r`n", "`n" -replace "`r", "`n"
    $clean = $clean.Replace('"', "'")
    $clean = $clean.Replace('\n', "`n").TrimEnd()
    $raw = [System.IO.File]::ReadAllText($workshopVdfPath, $utf8NoBom)
    $m = [regex]::Match($raw, '(?s)("[cC]hangenote"\s+)"([^"]*)"')
    if (-not $m.Success) {
        throw 'workshop.vdf 中未找到 changenote 字段'
    }
    $newRaw = $raw.Substring(0, $m.Index) + $m.Groups[1].Value + '"' + $clean + '"' + $raw.Substring($m.Index + $m.Length)
    [System.IO.File]::WriteAllText($workshopVdfPath, $newRaw, $utf8NoBom)
    return $clean
}

function Read-WorkshopIntro() {
    if (-not (Test-Path $workshopIntroPath)) { return '' }
    $raw = [System.IO.File]::ReadAllText($workshopIntroPath, $utf8NoBom)
    $m = [regex]::Match($raw, '(?s)```bbcode\s*\r?\n(.*?)\r?\n```')
    if ($m.Success) { return $m.Groups[1].Value.Trim() }
    return $raw.Trim()
}

function Write-WorkshopIntro([string]$bbcode) {
    if (-not (Test-Path $workshopIntroPath)) {
        throw "未找到 WORKSHOP_INTRO.md: $workshopIntroPath"
    }
    $clean = ($bbcode -replace "`r`n", "`n" -replace "`r", "`n").TrimEnd()
    $raw = [System.IO.File]::ReadAllText($workshopIntroPath, $utf8NoBom)
    $m = [regex]::Match($raw, '(?s)(```bbcode\s*\r?\n)(.*?)(\r?\n```)')
    if (-not $m.Success) {
        throw 'WORKSHOP_INTRO.md 中未找到 ```bbcode 代码块'
    }
    $newRaw = $raw.Substring(0, $m.Index) + $m.Groups[1].Value + $clean + $m.Groups[3].Value + $raw.Substring($m.Index + $m.Length)
    [System.IO.File]::WriteAllText($workshopIntroPath, $newRaw, $utf8NoBom)
    return $clean
}

function Read-UploadHistory() {
    if (-not (Test-Path $uploadHistoryPath)) { return ,@() }
    try {
        $text = [System.IO.File]::ReadAllText($uploadHistoryPath, $utf8NoBom)
        if ([string]::IsNullOrWhiteSpace($text)) { return ,@() }
        $parsed = $text | ConvertFrom-Json
        if ($parsed -is [System.Array]) { return ,@($parsed) }
        if ($null -ne $parsed) { return ,@($parsed) }
    } catch {}
    return ,@()
}

function Add-UploadHistoryEntry($vdf, $manifest, [string]$introBbcode) {
    $commit = ''
    try {
        Push-Location $repoRoot
        $commit = (git rev-parse --short HEAD 2>$null | Out-String).Trim()
    } catch {} finally {
        Pop-Location
    }
    $entry = [ordered]@{
        time = (Get-Date).ToString('yyyy-MM-dd HH:mm:ss')
        version = [string]$manifest.version
        publishedfileid = [string]$vdf.publishedfileid
        commit = $commit
        changenote = [string]$vdf.changenote
        bbcodeBytes = [System.Text.Encoding]::UTF8.GetByteCount([string]$introBbcode)
    }
    $list = [System.Collections.Generic.List[object]]::new()
    $list.Add($entry)
    foreach ($item in (Read-UploadHistory)) {
        $list.Add($item)
        if ($list.Count -ge 30) { break }
    }
    $json = ConvertTo-Json -InputObject $list.ToArray() -Depth 5 -Compress
    [System.IO.File]::WriteAllText($uploadHistoryPath, $json, $utf8NoBom)
    return $entry
}

function Get-UploadJobStatus() {
    $j = $script:uploadJob
    $logText = ''
    if (Test-Path $uploadLogPath) {
        try {
            $fs = [System.IO.File]::Open($uploadLogPath, [System.IO.FileMode]::Open, [System.IO.FileAccess]::Read, [System.IO.FileShare]::ReadWrite)
            $sr = [System.IO.StreamReader]::new($fs, $utf8NoBom)
            try { $logText = $sr.ReadToEnd() } finally { $sr.Dispose(); $fs.Dispose() }
        } catch {}
    }

    if ($j.status -eq 'running' -and $null -ne $j.proc) {
        if ($logText -match 'Committing|Publishing|Finalize') {
            $j.step = 3; $j.progress = 85; $j.stepText = '正在提交更新到 Steam 创意工坊...'
        } elseif ($logText -match 'Uploading|Preparing content|Preparing update|Building item') {
            $j.step = 3; $j.progress = 68; $j.stepText = '正在打包并上传模组文件...'
        } elseif ($logText -match 'Logging in user|Waiting for user info|Logged in OK') {
            $j.step = 2; $j.progress = 48; $j.stepText = '正在登录 Steam 账号...'
        } elseif ($logText -match 'Checking for available updates|Loading Steam API|Connecting anonymously') {
            $j.step = 2; $j.progress = 28; $j.stepText = '正在连接 SteamCMD 服务...'
        } else {
            $j.step = 1; $j.progress = 18; $j.stepText = '正在启动 SteamCMD...'
        }

        if ($j.proc.HasExited) {
            $j.exitCode = $j.proc.ExitCode
            $j.finishedAt = (Get-Date).ToString('HH:mm:ss')
            $j.proc = $null
            $needsAuth = ($logText -match 'password:|Steam Guard|Two-factor|Cached credentials|Invalid Password|Logon Denied')
            $succeeded = ($logText -match 'Success\.\s*PublishedFileId|workshop_build_item.*Success|Success\.') -and -not ($logText -match 'ERROR!')
            if ($succeeded) {
                $j.status = 'success'
                $j.step = 4
                $j.progress = 100
                $j.stepText = '上传完成！创意工坊已更新。'
                $j.needInteractive = $false
                $j.error = ''
            } elseif ($needsAuth) {
                $j.status = 'error'
                $j.step = 2
                $j.progress = 48
                $j.stepText = '需要输入 Steam 密码或令牌，请点右侧「弹窗上传」完成登录。'
                $j.needInteractive = $true
                $j.error = 'SteamCMD 需要交互式密码/Steam Guard 验证'
            } elseif ($logText -match 'ERROR!.*|FAILED.*') {
                $j.status = 'error'
                $j.stepText = 'SteamCMD 上传失败，请查看下方日志。'
                $j.error = ($matches[0]).Trim()
            } else {
                $j.status = if ($j.exitCode -eq 0) { 'success' } else { 'error' }
                $j.progress = if ($j.exitCode -eq 0) { 100 } else { $j.progress }
                $j.step = if ($j.exitCode -eq 0) { 4 } else { $j.step }
                $j.stepText = if ($j.exitCode -eq 0) { 'SteamCMD 已退出（请核对下方日志确认结果）' } else { "上传进程异常退出（exit $($j.exitCode)）" }
            }
        }
    }

    if ($logText.Length -gt 6000) {
        $logText = $logText.Substring($logText.Length - 6000)
    }

    return [ordered]@{
        ok = $true
        status = $j.status
        step = $j.step
        progress = $j.progress
        stepText = $j.stepText
        startedAt = $j.startedAt
        finishedAt = $j.finishedAt
        exitCode = $j.exitCode
        needInteractive = $j.needInteractive
        error = $j.error
        log = $logText
    }
}

function Get-LocalSteamUsername() {
    $loginUsersPath = 'C:\Program Files (x86)\Steam\config\loginusers.vdf'
    if (Test-Path $loginUsersPath) {
        try {
            $raw = [System.IO.File]::ReadAllText($loginUsersPath, $utf8NoBom)
            $m = [regex]::Match($raw, '"AccountName"\s+"([^"]+)"')
            if ($m.Success) { return $m.Groups[1].Value }
        } catch {}
    }
    return ''
}

function Get-ReleaseState() {
    $vdf = Read-WorkshopVdf
    $workshopIntro = Read-WorkshopIntro
    $uploadHistory = Read-UploadHistory
    $detectedSteamUser = Get-LocalSteamUsername
    $manifest = [ordered]@{ version = ''; name = ''; gameVersion = '' }
    if (Test-Path $relicManifestPath) {
        try {
            [xml]$xml = [System.IO.File]::ReadAllText($relicManifestPath, $utf8NoBom)
            $root = $xml.DocumentElement
            $manifest.version = [string]$root.ModVersion
            $manifest.name = [string]$root.Name
            $manifest.gameVersion = [string]($root.GameVersions.Version | Select-Object -First 1)
        } catch {}
    }

    $gitStatus = @()
    $gitCommits = @()
    try {
        Push-Location $repoRoot
        $gitStatus = @(git status --short 2>$null | Select-Object -First 25)
        $gitCommits = @(git log --oneline -n 15 2>$null)
    } catch {} finally {
        Pop-Location
    }

    $playerLogPath = Join-Path $saveDir 'Player.log'
    $logIssues = @()
    if (Test-Path $playerLogPath) {
        try {
            $logLines = [System.IO.File]::ReadAllLines($playerLogPath, $utf8NoBom)
            $matched = $logLines | Where-Object { $_ -match 'Init failed|Not loaded|Harmony.*Exception|Parameter.*mismatch|unknownSprite' }
            $logIssues = @($matched | Select-Object -Last 10)
        } catch {}
    }

    $vdfLastWrite = ''
    if (Test-Path $workshopVdfPath) {
        try { $vdfLastWrite = (Get-Item $workshopVdfPath).LastWriteTime.ToString('yyyy-MM-dd HH:mm:ss') } catch {}
    }

    $packageSizeBytes = 0L
    $packageFileCount = 0
    $packageTargetDir = if (Test-Path $localModDir) { $localModDir } elseif (Test-Path $workshopRelicDir) { $workshopRelicDir } else { '' }
    if ($packageTargetDir) {
        try {
            $pkgFiles = @(Get-ChildItem -Path $packageTargetDir -Recurse -File -ErrorAction SilentlyContinue)
            $packageFileCount = $pkgFiles.Count
            $sum = ($pkgFiles | Measure-Object -Property Length -Sum).Sum
            if ($null -ne $sum) { $packageSizeBytes = [int64]$sum }
        } catch {}
    }

    return [ordered]@{
        ok = $true
        gameRunning = [bool](Get-Process -Name 'Probably Stolen' -ErrorAction SilentlyContinue)
        hasLocalRelic = (Test-Path $localModDir)
        hasWorkshopRelic = (Test-Path $workshopRelicDir)
        packageSizeBytes = $packageSizeBytes
        packageFileCount = $packageFileCount
        steamcmdExists = (Test-Path $steamcmdPath)
        detectedSteamUser = $detectedSteamUser
        manifest = $manifest
        workshop = $vdf
        workshopVdfLastWrite = $vdfLastWrite
        workshopIntro = $workshopIntro
        uploadHistory = $uploadHistory
        gitStatus = $gitStatus
        gitCommits = $gitCommits
        playerLogIssues = $logIssues
        workshopByteLimit = 8000
    }
}

function Get-FullState() {
    $cur = Get-CurrentModOrder
    $currentMods = @($cur.mods)
    $backupMods = Read-JsonStringArray $backupFile
    $snapshotMods = Read-JsonStringArray $snapshotFile
    $presets = Read-Presets
    $installed = Scan-InstalledMods
    $history = Get-AuditHistory

    $isVanilla = ($currentMods.Count -eq 0)
    $isMinimal = (-not $isVanilla) -and ($currentMods.Count -le $keepMods.Count) -and (($currentMods | Where-Object { $_ -notin $keepMods }).Count -eq 0)
    $mode = if ($isVanilla) { 'vanilla' } elseif ($isMinimal) { 'minimal' } else { 'full' }

    $hasLocal = Test-Path $localModDir
    $hasLocalBak = Test-Path $localModBakDir
    $hasWorkshop = Test-Path $workshopRelicDir
    $activeSource = if ($hasLocal) { 'local' } elseif ($hasWorkshop) { 'workshop' } else { 'none' }

    $running = [bool](Get-Process -Name 'Probably Stolen' -ErrorAction SilentlyContinue)

    $installedIds = @{}
    foreach ($m in $installed) { $installedIds[$m.id] = $true }
    $missing = @($currentMods | Where-Object { -not $installedIds.ContainsKey($_) })

    return [ordered]@{
        ok = $true
        saveExists = $cur.exists
        gameRunning = $running
        mode = $mode
        keepMods = $keepMods
        currentMods = $currentMods
        backupMods = $backupMods
        snapshotMods = $snapshotMods
        presets = $presets
        mods = $installed
        missingMods = $missing
        history = $history
        relicSource = [ordered]@{
            hasLocal = $hasLocal
            hasLocalBak = $hasLocalBak
            hasWorkshop = $hasWorkshop
            active = $activeSource
        }
    }
}

function Send-Json($res, $obj, [int]$status = 200) {
    $res.StatusCode = $status
    $res.ContentType = 'application/json; charset=utf-8'
    $res.Headers.Add('Cache-Control', 'no-store')
    $json = ConvertTo-Json -InputObject $obj -Depth 8 -Compress
    $bytes = $utf8NoBom.GetBytes($json)
    $res.ContentLength64 = $bytes.Length
    $res.OutputStream.Write($bytes, 0, $bytes.Length)
    $res.OutputStream.Close()
}

function Read-BodyJson($req) {
    $reader = [System.IO.StreamReader]::new($req.InputStream, $utf8NoBom)
    try {
        $body = $reader.ReadToEnd()
        if ([string]::IsNullOrWhiteSpace($body)) { return $null }
        return ($body | ConvertFrom-Json)
    } finally {
        $reader.Dispose()
    }
}

$listener = $null
$port = 43890
for ($p = 43890; $p -le 43910; $p++) {
    $tryListener = [System.Net.HttpListener]::new()
    $url = "http://127.0.0.1:$p/"
    $tryListener.Prefixes.Add($url)
    try {
        $tryListener.Start()
        $listener = $tryListener
        $port = $p
        break
    } catch {
        $tryListener.Close()
    }
}

if ($null -eq $listener) {
    Write-Host '[错误] 无法绑定本地端口 (43890-43910)。' -ForegroundColor Red
    exit 1
}

$appUrl = "http://127.0.0.1:$port/"
Write-Host "==========================================" -ForegroundColor Cyan
Write-Host "  Probably Stolen - Mod 管理器已启动" -ForegroundColor Cyan
Write-Host "  地址: $appUrl" -ForegroundColor Green
Write-Host "  (关闭此窗口或点击页面右上角「停止服务」即可退出)" -ForegroundColor Gray
Write-Host "==========================================" -ForegroundColor Cyan

Start-Process $appUrl

$runningServer = $true
try {
    while ($runningServer -and $listener.IsListening) {
        $ctx = $listener.GetContext()
        $req = $ctx.Request
        $res = $ctx.Response
        $path = $req.Url.AbsolutePath

        try {
            if ($req.HttpMethod -eq 'GET' -and ($path -eq '/' -or $path -eq '/index.html')) {
                $html = [System.IO.File]::ReadAllText($htmlPath, $utf8NoBom)
                $bytes = $utf8NoBom.GetBytes($html)
                $res.StatusCode = 200
                $res.ContentType = 'text/html; charset=utf-8'
                $res.Headers.Add('Cache-Control', 'no-store')
                $res.ContentLength64 = $bytes.Length
                $res.OutputStream.Write($bytes, 0, $bytes.Length)
                $res.OutputStream.Close()
            }
            elseif ($req.HttpMethod -eq 'GET' -and $path -eq '/api/state') {
                Send-Json $res (Get-FullState)
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/workshop/fetch-covers') {
                $body = Read-BodyJson $req
                $force = ($null -ne $body -and [bool]$body.force)
                $result = Fetch-WorkshopCovers $force
                $state = Get-FullState
                $state['coverFetch'] = $result
                if ($result.requested -eq 0) {
                    $state['message'] = '所有工坊 Mod 封面图均已就绪'
                } elseif ($result.failed -gt 0) {
                    $state['message'] = "已拉取 $($result.fetched) / $($result.requested) 个工坊封面（$($result.failed) 个失败）"
                } else {
                    $state['message'] = "已成功拉取 $($result.fetched) 个工坊 Mod 封面图"
                }
                Send-Json $res $state
            }
            elseif ($req.HttpMethod -eq 'GET' -and $path -eq '/api/mod-image') {
                $modId = [string]$req.QueryString['id']
                if ([string]::IsNullOrWhiteSpace($modId)) {
                    Send-Json $res @{ ok = $false; error = 'Missing id' } 400
                } else {
                    if ($script:modImageMap.Count -eq 0) { $null = Scan-InstalledMods }
                    $imgPath = ''
                    if ($script:modImageMap.ContainsKey($modId)) { $imgPath = [string]$script:modImageMap[$modId] }
                    if ([string]::IsNullOrWhiteSpace($imgPath) -or -not (Test-Path $imgPath)) {
                        $res.StatusCode = 404
                        $res.OutputStream.Close()
                    } else {
                        $ext = [System.IO.Path]::GetExtension($imgPath).ToLowerInvariant()
                        $contentType = switch ($ext) {
                            '.jpg' { 'image/jpeg' }
                            '.jpeg' { 'image/jpeg' }
                            '.webp' { 'image/webp' }
                            '.gif' { 'image/gif' }
                            default { 'image/png' }
                        }
                        $bytes = [System.IO.File]::ReadAllBytes($imgPath)
                        $res.StatusCode = 200
                        $res.ContentType = $contentType
                        $res.Headers.Add('Cache-Control', 'private, max-age=300')
                        $res.ContentLength64 = $bytes.Length
                        $res.OutputStream.Write($bytes, 0, $bytes.Length)
                        $res.OutputStream.Close()
                    }
                }
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/apply') {
                $body = Read-BodyJson $req
                $newMods = if ($null -ne $body.mods) { [string[]]@($body.mods) } else { @() }
                $cur = Get-CurrentModOrder
                $curMods = @($cur.mods)

                $saveSnapshot = ($null -eq $body.saveSnapshot) -or [bool]$body.saveSnapshot
                if ($saveSnapshot -and $curMods.Count -gt 0 -and (($curMods -join '|') -ne ($newMods -join '|'))) {
                    Write-JsonStringArray $snapshotFile $curMods
                }

                Set-CurrentModOrder $newMods
                $state = Get-FullState
                $state['message'] = "已应用 $($newMods.Count) 个 Mod 到 SaveFile.es3"
                Send-Json $res $state
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/backup/update') {
                $body = Read-BodyJson $req
                $mods = if ($null -ne $body.mods) { [string[]]@($body.mods) } else { @() }
                if ($mods.Count -eq 0) {
                    Send-Json $res @{ ok = $false; error = '不能将空列表保存为完整备份' } 400
                } else {
                    Write-JsonStringArray $backupFile $mods
                    $state = Get-FullState
                    $state['message'] = "已更新完整备份（$($mods.Count) 个 Mod）"
                    Send-Json $res $state
                }
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/preset/save') {
                $body = Read-BodyJson $req
                $name = ([string]$body.name).Trim()
                $mods = if ($null -ne $body.mods) { [string[]]@($body.mods) } else { @() }
                if ([string]::IsNullOrWhiteSpace($name)) {
                    Send-Json $res @{ ok = $false; error = '预设名称不能为空' } 400
                } else {
                    $presets = [System.Collections.Generic.List[object]]::new()
                    foreach ($p in (Read-Presets)) {
                        if ($p.name -ne $name) { $presets.Add($p) }
                    }
                    $presets.Add([ordered]@{
                        name = $name
                        mods = @($mods)
                        updatedAt = (Get-Date).ToString('yyyy-MM-dd HH:mm')
                    })
                    Write-Presets $presets.ToArray()
                    $state = Get-FullState
                    $state['message'] = "已保存预设「$name」（$($mods.Count) 个 Mod）"
                    Send-Json $res $state
                }
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/preset/delete') {
                $body = Read-BodyJson $req
                $name = ([string]$body.name).Trim()
                $presets = @((Read-Presets) | Where-Object { $_.name -ne $name })
                Write-Presets $presets
                $state = Get-FullState
                $state['message'] = "已删除预设「$name」"
                Send-Json $res $state
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/source/toggle') {
                $hasLocal = Test-Path $localModDir
                $hasLocalBak = Test-Path $localModBakDir
                $msg = ''
                if ($hasLocal) {
                    if (-not (Test-Path $disabledModsDir)) {
                        New-Item -ItemType Directory -Path $disabledModsDir -Force | Out-Null
                    }
                    if (Test-Path $localModBakDir) {
                        Remove-Item -Path $localModBakDir -Recurse -Force
                    }
                    Move-Item -Path $localModDir -Destination $localModBakDir -Force
                    $msg = '已切换为【工坊线上版】（本地 relic_archive 已移至 Mods_Disabled）'
                } elseif ($hasLocalBak) {
                    if (-not (Test-Path $modsDir)) {
                        New-Item -ItemType Directory -Path $modsDir -Force | Out-Null
                    }
                    Move-Item -Path $localModBakDir -Destination $localModDir -Force
                    $msg = '已切换为【本地开发版】（relic_archive 已移回 Mods\）'
                } else {
                    Send-Json $res @{ ok = $false; error = '未找到本地版备份 Mods_Disabled\relic_archive，请先执行 Release 编译' } 400
                    continue
                }
                $state = Get-FullState
                $state['message'] = $msg
                Send-Json $res $state
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/shutdown') {
                Send-Json $res @{ ok = $true; message = '服务已停止' }
                $runningServer = $false
            }
            elseif ($req.HttpMethod -eq 'GET' -and $path -eq '/api/release/state') {
                Send-Json $res (Get-ReleaseState)
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/release/changenote') {
                $body = Read-BodyJson $req
                $note = [string]$body.changenote
                if ([string]::IsNullOrWhiteSpace($note)) {
                    Send-Json $res @{ ok = $false; error = 'changenote 不能为空' } 400
                } else {
                    $savedNote = Write-WorkshopChangenote $note
                    $state = Get-ReleaseState
                    $state['message'] = '已保存 changenote 到 workshop.vdf（真实换行）'
                    $state['savedNote'] = $savedNote
                    Send-Json $res $state
                }
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/release/intro') {
                $body = Read-BodyJson $req
                $bbcode = [string]$body.bbcode
                if ([string]::IsNullOrWhiteSpace($bbcode)) {
                    Send-Json $res @{ ok = $false; error = 'BBCode 内容不能为空' } 400
                } else {
                    $savedIntro = Write-WorkshopIntro $bbcode
                    $state = Get-ReleaseState
                    $state['message'] = '已保存到 WorkshopBanners/WORKSHOP_INTRO.md'
                    $state['savedIntro'] = $savedIntro
                    Send-Json $res $state
                }
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/release/build') {
                if (Get-Process -Name 'Probably Stolen' -ErrorAction SilentlyContinue) {
                    Send-Json $res @{ ok = $false; error = '请先关闭《Probably Stolen》再构建部署，否则 RelicArchive.dll 会被占用。' } 409
                } else {
                    $buildOut = ''
                    $exitCode = 1
                    try {
                        Push-Location $repoRoot
                        $rawOut = dotnet build "$csprojPath" -c Release 2>&1 | Out-String
                        $exitCode = $LASTEXITCODE
                        $buildOut = $rawOut.Trim()
                    } catch {
                        $buildOut = $_.Exception.Message
                        $exitCode = 1
                    } finally {
                        Pop-Location
                    }
                    Send-Json $res @{
                        ok = ($exitCode -eq 0)
                        exitCode = $exitCode
                        output = $buildOut
                        message = if ($exitCode -eq 0) { 'Release 构建并同步部署成功！' } else { "构建失败（exit $exitCode）" }
                    } $(if ($exitCode -eq 0) { 200 } else { 500 })
                }
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/release/upload/start') {
                $body = Read-BodyJson $req
                $username = ([string]$body.username).Trim()
                if ($script:uploadJob.status -eq 'running' -and $null -ne $script:uploadJob.proc -and -not $script:uploadJob.proc.HasExited) {
                    Send-Json $res @{ ok = $false; error = '已有上传任务正在运行，请等待完成或先取消。' } 409
                } elseif ([string]::IsNullOrWhiteSpace($username)) {
                    Send-Json $res @{ ok = $false; error = '请先输入 Steam 登录用户名' } 400
                } elseif (-not (Test-Path $steamcmdPath)) {
                    Send-Json $res @{ ok = $false; error = "未找到 steamcmd.exe: $steamcmdPath" } 404
                } elseif (-not (Test-Path $localModDir)) {
                    Send-Json $res @{ ok = $false; error = '未检测到本地 Mods\relic_archive，请先切回本地开发版并执行 Release 构建。' } 400
                } else {
                    $rel = Get-ReleaseState
                    $null = Add-UploadHistoryEntry $rel.workshop $rel.manifest $rel.workshopIntro
                    [System.IO.File]::WriteAllText($uploadLogPath, '', $utf8NoBom)
                    $safeUser = $username.Replace('"', '')
                    $cmdLine = "/c `"`"$steamcmdPath`" +login `"$safeUser`" +workshop_build_item `"$workshopVdfPath`" +quit > `"$uploadLogPath`" 2>&1`""
                    $psi = [System.Diagnostics.ProcessStartInfo]::new('cmd.exe', $cmdLine)
                    $psi.WorkingDirectory = $repoRoot
                    $psi.UseShellExecute = $false
                    $psi.CreateNoWindow = $true
                    $proc = [System.Diagnostics.Process]::Start($psi)

                    $script:uploadJob = [ordered]@{
                        proc = $proc
                        status = 'running'
                        step = 1
                        progress = 15
                        stepText = '已记录快照，正在启动 SteamCMD...'
                        startedAt = (Get-Date).ToString('HH:mm:ss')
                        finishedAt = ''
                        exitCode = $null
                        needInteractive = $false
                        error = ''
                    }
                    $st = Get-UploadJobStatus
                    $st['uploadHistory'] = Read-UploadHistory
                    $st['message'] = '已开始页面内上传任务'
                    Send-Json $res $st
                }
            }
            elseif ($req.HttpMethod -eq 'GET' -and $path -eq '/api/release/upload/status') {
                Send-Json $res (Get-UploadJobStatus)
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/release/upload/cancel') {
                if ($null -ne $script:uploadJob.proc -and -not $script:uploadJob.proc.HasExited) {
                    try {
                        cmd.exe /c "taskkill /F /T /PID $($script:uploadJob.proc.Id)" > $null 2>&1
                    } catch {}
                }
                $script:uploadJob.proc = $null
                $script:uploadJob.status = 'cancelled'
                $script:uploadJob.stepText = '已取消上传任务'
                $script:uploadJob.finishedAt = (Get-Date).ToString('HH:mm:ss')
                Send-Json $res (Get-UploadJobStatus)
            }
            elseif ($req.HttpMethod -eq 'POST' -and $path -eq '/api/release/upload') {
                if (-not (Test-Path $uploadBatPath)) {
                    Send-Json $res @{ ok = $false; error = "未找到上传脚本: $uploadBatPath" } 404
                } elseif (-not (Test-Path $localModDir)) {
                    Send-Json $res @{ ok = $false; error = '未检测到本地 Mods\relic_archive，请先切回本地开发版并执行 Release 构建。' } 400
                } else {
                    $rel = Get-ReleaseState
                    $null = Add-UploadHistoryEntry $rel.workshop $rel.manifest $rel.workshopIntro
                    Start-Process -FilePath 'cmd.exe' -ArgumentList '/c', "`"$uploadBatPath`"" -WorkingDirectory $repoRoot
                    $state = Get-ReleaseState
                    $state['message'] = '已记录本次上传快照，并弹出 upload_workshop.bat 上传窗口。'
                    Send-Json $res $state
                }
            }
            else {
                Send-Json $res @{ ok = $false; error = 'Not Found' } 404
            }
        } catch {
            Send-Json $res @{ ok = $false; error = $_.Exception.Message } 500
        }
    }
} finally {
    if ($null -ne $listener) {
        $listener.Stop()
        $listener.Close()
    }
}
