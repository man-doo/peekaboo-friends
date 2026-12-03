# 실제 업데이트 확인 — 사용자에게 정식 배포하기 전에 내 PC 에서
#   powershell -ExecutionPolicy Bypass -File tests\real-update-test.ps1 -Tag v1.1
#
#   1) 지금 사용자들이 쓰는 버전(-From, 기본: GitHub 정식 최신)을 GitHub 에서 그대로 내려받는다
#   2) 그 앱이 미리 보기 Release(-Tag)를 GitHub 에서 직접 받아 업데이트하게 한다 ("지금 업데이트"도 자동으로 누름)
#   3) 새 버전으로 다시 켜졌는지 · 지문 · 인터넷 표시(Windows 경고 원인) · 친구와 설정 유지 · 옛 파일 정리를 확인
#
#   ※ v1.0 은 시험용 공간 기능이 없어서, 평소 켜 둔 친구들을 잠깐 끄고 설정을 백업해 두었다가
#     끝나면 설정을 되돌리고 친구들을 다시 켠다. (v1.1 부터는 평소 친구들을 건드리지 않음)
#   -Api : 확인용 주소를 직접 지정 (가짜 서버로 이 스크립트 자체를 시험할 때)
param([Parameter(Mandatory = $true)][string]$Tag, [string]$From = '', [string]$Out = '', [string]$Api = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
. (Join-Path $root 'tests\lib.ps1')
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$repo = 'man-doo/peekaboo-friends'
$gh = @{ 'User-Agent' = 'peekaboo-update-check'; Accept = 'application/vnd.github+json' }
if (-not $Out) { $Out = Join-Path $root 'test-out\real-update' }
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }
New-Item -ItemType Directory -Force $Out | Out-Null
$title = "실제 업데이트 확인 ($Tag)"

# GitHub 은 로그인 없이 한 시간에 60번만 물어볼 수 있다. 다 썼으면 앱도 확인을 못 해서 시험이 의미 없음
if (-not $Api) {
    $rl = (Invoke-RestMethod 'https://api.github.com/rate_limit' -Headers $gh).resources.core
    if ($rl.remaining -lt 5) {
        $at = [DateTimeOffset]::FromUnixTimeSeconds([long]$rl.reset).ToLocalTime().ToString('HH:mm')
        Report 'GitHub 확인 한도' $false "이 인터넷 주소에서 한 시간에 60번인 한도를 다 썼어요. $at 이후에 다시 해 주세요."
        $null = Write-Summary $Out $title; exit 1
    }
}

# ── 새 버전 정보 (미리 보기 Release) ──
if (-not $Api) { $Api = "https://api.github.com/repos/$repo/releases/tags/$Tag" }
$rel = Invoke-RestMethod $Api -Headers $gh
$exeUrl = ($rel.assets | Where-Object name -eq 'PeekabooFriends.exe').browser_download_url
$shaUrl = ($rel.assets | Where-Object name -eq 'PeekabooFriends.exe.sha256').browser_download_url
Report '새 버전 Release 찾기' ($exeUrl -and $shaUrl) "$($rel.tag_name), 미리 보기=$($rel.prerelease), 파일 2개=$([bool]($exeUrl -and $shaUrl))"
if (-not ($exeUrl -and $shaUrl)) { $null = Write-Summary $Out $title; exit 1 }
$shaResp = Invoke-WebRequest $shaUrl -UseBasicParsing -Headers @{ 'User-Agent' = 'peekaboo-update-check' }
$wantSha = ([regex]::Match([Text.Encoding]::ASCII.GetString($shaResp.RawContentStream.ToArray()), '[0-9a-fA-F]{64}')).Value.ToLowerInvariant()
$wantVer = ([regex]::Match($rel.tag_name, '\d+\.\d+(\.\d+)?')).Value

# ── 지금 사용자들이 쓰는 버전 내려받기 ──
if (-not $From) { $From = (Invoke-RestMethod "https://api.github.com/repos/$repo/releases/latest" -Headers $gh).tag_name }
$appDir = Join-Path $Out 'app'
New-Item -ItemType Directory -Force $appDir | Out-Null
$exe = Join-Path $appDir 'PeekabooFriends.exe'
Invoke-WebRequest "https://github.com/$repo/releases/download/$From/PeekabooFriends.exe" -OutFile $exe -UseBasicParsing
$fromVer = [version]((Get-Item $exe).VersionInfo.FileVersion)
Report "지금 버전($From) 내려받기" ($fromVer -ne $null) "파일 버전 $fromVer"
$legacy = $fromVer -lt [version]'1.1'

$settingsDir = Join-Path $env:LOCALAPPDATA 'PeekabooFriends'
$settingsFile = Join-Path $settingsDir 'settings.ini'
$backup = Join-Path $Out 'settings-backup.ini'
$userApps = @()
$log = Join-Path $Out 'log.txt'
function Friend-Names([string]$path) {
    $t = Read-Text $path
    @(([regex]::Matches($t, '(?m)^(?:Character=([^\r\n]+)|Friend\d+=([^|\r\n]+))') | ForEach-Object { ($_.Groups[1].Value + $_.Groups[2].Value).Trim() }) | Sort-Object)
}

try {
    if ($legacy) {
        # 평소 친구들 잠깐 끄기 + 설정 백업 (같은 이름으로 한 번에 하나만 켜지는 앱이라)
        $userApps = @(Get-Process -Name PeekabooFriends -ErrorAction SilentlyContinue | ForEach-Object { $_.Path } | Where-Object { $_ } | Sort-Object -Unique)
        Get-Process -Name PeekabooFriends -ErrorAction SilentlyContinue | ForEach-Object { try { $_.Kill(); $_.WaitForExit(5000) | Out-Null } catch { } }
        if (Test-Path $settingsFile) { Copy-Item $settingsFile $backup -Force }
        $before = Friend-Names $settingsFile
        $prev = @{}
        foreach ($k in 'PEEKABOO_DEV', 'PEEKABOO_UPDATE_API') { $prev[$k] = [Environment]::GetEnvironmentVariable($k) }
        $env:PEEKABOO_DEV = '1'; $env:PEEKABOO_UPDATE_API = $Api
        try { $p = Start-Process $exe -PassThru } finally { foreach ($k in $prev.Keys) { [Environment]::SetEnvironmentVariable($k, $prev[$k]) } }
        Write-Host "옛 버전을 켰어요. 45초 뒤 업데이트 창이 뜨면 자동으로 '지금 업데이트'를 눌러요…"
        $clicked = Wait-Until {
            $cond = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, '빼꼼 친구들 업데이트')
            $win = [Windows.Automation.AutomationElement]::RootElement.FindFirst([Windows.Automation.TreeScope]::Children, $cond)
            if (-not $win) { return $false }
            $bc = New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty, '지금 업데이트')
            $btn = $win.FindFirst([Windows.Automation.TreeScope]::Descendants, $bc)
            if (-not $btn) { return $false }
            $btn.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
            return $true
        } 150
        Report '업데이트 창이 뜨고 "지금 업데이트"' $clicked $(if ($clicked) { '눌렀어요' } else { '150초 안에 창이 안 떴어요' })
        $friendsBefore = $before
    } else {
        # v1.1 부터: 평소 친구들은 그대로 두고, 설정 복사본으로 시험용 앱을 따로 띄움
        # 주의: $x = if (...) { 바이트 배열 } 처럼 쓰면 PowerShell 이 배열을 풀어서 byte[] 가 아니게 된다
        $copy = $null
        if (Test-Path $settingsFile) { $copy = [IO.File]::ReadAllBytes($settingsFile) }
        $sb = Start-Sandbox $exe $Out 'realupd' $copy @{ PEEKABOO_UPDATE_API = $Api; PEEKABOO_UPDATE_DELAY = '3'; PEEKABOO_UPDATE_AUTO = '1' }
        $log = $sb.Log
        $friendsBefore = Friend-Names $sb.Ini
        $settingsFile = $sb.Ini
    }

    $swapped = Wait-Until { ((Get-Item $exe).VersionInfo.FileVersion) -like "$wantVer*" } 180
    $running = Wait-Until { @(Get-Process -Name PeekabooFriends -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $exe }).Count -ge 1 } 30
    $cleaned = Wait-Until { -not (Test-Path "$exe.old") -and -not (Test-Path "$exe.new") } 40
    $got = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    $zone = Get-Item $exe -Stream Zone.Identifier -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 3
    $friendsAfter = Friend-Names $settingsFile
    Report 'GitHub 에서 받아 바꿔 끼우기' $swapped "exe 버전 $((Get-Item $exe).VersionInfo.FileVersion)"
    Report '받은 파일 = 올린 파일 (SHA-256)' ($got -eq $wantSha) $got.Substring(0, 16)
    Report '새 버전으로 다시 켜짐' $running $(if ($running) { '떠 있음' } else { '안 떠 있음' })
    Report '인터넷 표시 없음 (Windows 경고 안 뜸)' ($null -eq $zone) $(if ($zone) { 'Zone.Identifier 있음' } else { 'Zone.Identifier 없음' })
    Report '옛 파일 정리' $cleaned '.old/.new 남지 않음'
    Report '친구·설정 그대로' ((($friendsBefore -join ',') -eq ($friendsAfter -join ',')) -and $friendsAfter.Count -gt 0) "친구 $($friendsAfter.Count)명: $($friendsAfter -join ', ')"
    if (Test-Path $log) { Report '오류 기록 없음' (-not ((Read-Text $log) -match 'crash')) '' }
}
finally {
    Stop-ByPath $exe
    if ($legacy) {
        if (Test-Path $backup) { Copy-Item $backup (Join-Path $settingsDir 'settings.ini') -Force }
        foreach ($a in $userApps) { if (Test-Path $a) { Start-Process $a } }
        if ($userApps.Count) { Write-Host "평소 친구들을 다시 켰어요: $($userApps -join ', ')" }
    }
}
$fail = Write-Summary $Out $title
if ($fail -gt 0) { exit 1 } else { exit 0 }
