# 빼꼼 친구들 자동 테스트 — 내 PC 와 GitHub Actions 에서 똑같이 돈다
#   powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1            빌드부터 전부
#   powershell -ExecutionPolicy Bypass -File tests\run-tests.ps1 -Exe X    이미 만든 exe 로 테스트만
#   결과: test-out\summary.md, 화면 사진은 test-out\shots\
#   ※ 평소 쓰는 설정·자동 실행·이미 켜 둔 친구들은 건드리지 않는다 (시험용 폴더와 이름으로 따로 띄움)
param([string]$Out = '', [string]$Exe = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
. (Join-Path $root 'tests\lib.ps1')
if (-not $Out) { $Out = Join-Path $root 'test-out' }
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }
$shots = Join-Path $Out 'shots'
New-Item -ItemType Directory -Force $Out, $shots | Out-Null
$title = '빼꼼 친구들 테스트'

# ── 1. 빌드 ──
$ref = Join-Path $Out 'ref.tsv'
if ($Exe) {
    $exe = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Exe)
    node (Join-Path $root 'src\gen-data.js') (Join-Path $Out 'friends.tsv.gz') $ref | Out-Null
    Report '빌드' (Test-Path $exe) "이미 만든 exe: $exe"
} else {
    $exe = Join-Path $Out 'app\PeekabooFriends.exe'
    New-Item -ItemType Directory -Force (Split-Path $exe) | Out-Null
    try { & (Join-Path $root 'src\build.ps1') -Out $exe -Ref $ref | Out-Null; Report '빌드' (Test-Path $exe) ('exe ' + [math]::Round((Get-Item $exe).Length / 1MB, 2) + 'MB') }
    catch { Report '빌드' $false $_.Exception.Message }
}
if (-not (Test-Path $exe)) { $null = Write-Summary $Out $title; exit 1 }
$version = (Get-Item $exe).VersionInfo.FileVersion
$short = (($version.Split('.'))[0..1]) -join '.'

$prevDev = $env:PEEKABOO_DEV; $prevData = $env:PEEKABOO_DATA
$env:PEEKABOO_DEV = '1'
$env:PEEKABOO_DATA = Join-Path $Out 'tool-data' # 확인용 도구도 실제 설정 폴더는 쓰지 않게
function Invoke-Tool([string]$argLine, [int]$timeout = 180) {
    $p = Start-Process -FilePath $exe -ArgumentList $argLine -PassThru
    $null = $p.Handle
    if (-not $p.WaitForExit($timeout * 1000)) { try { $p.Kill() } catch { }; return 'timeout' }
    return $p.ExitCode
}

# ── 2. 그림·친구 코드 (화면 없이 계산만) ──
$o = Join-Path $Out 'parity.txt'
$r = Invoke-Tool "--parity $(Q $ref) $(Q $o)" 300
$m = [regex]::Match((Read-Text $o), '그림 (\d+)장 / 같음 (\d+) / 다름 (\d+)')
Report '그림 엔진 일치 (mochi.js = Mochi.cs)' ($m.Success -and [int]$m.Groups[3].Value -eq 0 -and [int]$m.Groups[1].Value -gt 1000) $(if ($m.Success) { $m.Value } else { "결과 없음 ($r)" })

$o = Join-Path $Out 'code-test.txt'
$r = Invoke-Tool "--code-test $(Q $o)"
$t = Read-Text $o
$m = [regex]::Match($t, '왕복 같음 (\d+) / 다름 (\d+)')
Report '친구 코드 주고받기' ($m.Success -and [int]$m.Groups[2].Value -eq 0 -and -not $t.Contains('(!)')) $(if ($m.Success) { $m.Value + ', 메신저 붙여넣기 8가지, 이상한 값·이름·엉터리 코드' } else { "결과 없음 ($r)" })

$o = Join-Path $Out 'fuzz.txt'
$r = Invoke-Tool "--fuzz $(Q $o)" 600
$t = Read-Text $o
$ok = $t.Contains('20000개 → 예외 0') -and $t.Contains('그림 실패: 없음') -and $t -match '해독 예외 0 / 다시 코드 만들기 실패 0 / 그림 실패 0'
Report '엉터리 입력 수천 개 (퍼즈)' $ok $(if ($t) { ($t.Trim() -split "`r?`n" | Select-Object -First 3) -join ' / ' } else { "결과 없음 ($r)" })

$o = Join-Path $Out 'license.txt'
$r = Invoke-Tool "--license-test $(Q $o)" 60
$t = Read-Text $o
Report '글꼴 라이선스 창' ($t.Contains('Jua: True') -and $t.Contains('Gowun: True') -and $t.Contains('OFL: True')) $(if ($t) { ($t -split "`r?`n" | Select-Object -Skip 1) -join ' ' } else { "결과 없음 ($r)" })

$o = Join-Path $Out 'lines.txt'
$r = Invoke-Tool "--lines-test $(Q $o)" 60
$t = Read-Text $o
$m = [regex]::Match($t, '틀림 (\d+)\s*$')
Report 'D-day·만난 날·새 설정 저장' ($m.Success -and $m.Groups[1].Value -eq '0' -and ([regex]::Matches($t, '(?m)^맞음').Count -ge 15)) $(if ($m.Success) { "맞음 $([regex]::Matches($t, '(?m)^맞음').Count)개, 틀림 $($m.Groups[1].Value)개" } else { "결과 없음 ($r)" })

# ── 3. 화면 사진 (눈으로 확인용, 만들어지기만 하면 통과) ──
$shotList = @(
    @('친구 고르기 창', "--picker-shot $(Q (Join-Path $shots 'picker.png'))", 'picker.png'),
    @('만들기 화면', "--picker-shot $(Q (Join-Path $shots 'edit.png')) edit", 'edit.png'),
    @('친구 코드 불러오기', "--picker-shot $(Q (Join-Path $shots 'import.png')) import", 'import.png'),
    @('설정', "--picker-shot $(Q (Join-Path $shots 'settings.png')) settings", 'settings.png'),
    @('도움말', "--picker-shot $(Q (Join-Path $shots 'help.png')) help", 'help-help.png'),
    @('친구 전체', "--sheet $(Q (Join-Path $shots 'sheet.png'))", 'sheet.png'),
    @('제스처 전체', "--gestures $(Q (Join-Path $shots 'gestures.png'))", 'gestures.png'),
    @('친구끼리 제스처', "--pair-shot $(Q (Join-Path $shots 'pair.png'))", 'pair.png'),
    @('말풍선·눈', "--overlay-shot $(Q (Join-Path $shots 'overlay.png'))", 'overlay.png'),
    @('아이콘', "--icon-sheet $(Q (Join-Path $shots 'icons.png'))", 'icons.png'),
    @('설정 창', "--settings-shot $(Q (Join-Path $shots 'settings-window.png'))", 'settings-window.png')
)
foreach ($s in $shotList) {
    $r = Invoke-Tool $s[1] 90
    $f = Join-Path $shots $s[2]
    $ok = (Test-Path $f) -and (Get-Item $f).Length -gt 2048
    Report "화면 사진: $($s[0])" $ok $(if ($ok) { "shots\$($s[2])" } else { "사진 없음 ($r)" })
}

# ── 4. 실제로 띄워 보기 ──
$run = Join-Path $Out 'run'
$good = "[PeekabooFriends]`nCharacter=치즈냥`nLeft=900`nSnapped=1`nFriend2=아기 루돌프|1000|0|1`nFriend3=눈사람|600|300|0`nScale=1`nSnow=1`nTalk=1`nTogether=1`n"

function Test-Launch([string]$name, [string]$inst, $settings, [int]$seconds, [int]$minFriends) {
    $sb = Start-Sandbox $exe (Join-Path $run $inst) $inst $settings
    Start-Sleep -Seconds $seconds
    $p = $sb.Process
    $alive = -not $p.HasExited
    $log = Read-Text $sb.Log
    $mem = 0
    if ($alive) { $p.Refresh(); $mem = [math]::Round($p.WorkingSet64 / 1MB) }
    $wins = @(if ($alive) { [PkbWin]::Windows($p.Id) } else { @() })
    $big = @($wins | Where-Object { $_[3] - $_[1] -gt 120 }).Count # 친구 창 (말풍선 제외)
    $mons = [PkbWin]::Monitors()
    # 보이는 창은 모두 어느 모니터 안에 있어야 함 (화면 밖으로 사라지면 안 됨)
    $lost = @($wins | Where-Object { $w = $_; -not ($mons | Where-Object { $w[0] -lt $_[2] -and $w[2] -gt $_[0] -and $w[1] -lt $_[3] -and $w[3] -gt $_[1] }) }).Count
    try { if (-not $p.HasExited) { $p.Kill() } } catch { }
    $p.WaitForExit(5000) | Out-Null
    $crash = $log -match 'crash|start-failed'
    $hiddenByScreen = $log -match 'auto-hide True|locked True' # 전체 화면·발표·잠금 중이라 일부러 숨은 경우
    $ok = $alive -and $log.Contains('start v') -and -not $crash -and $mem -lt 400 -and $lost -eq 0 -and ($big -ge $minFriends -or ($hiddenByScreen -and $wins.Count -eq 0))
    $why = "켜짐=$alive, 친구 창 ${big}개, 화면 밖 $lost, 메모리 ${mem}MB" + $(if ($crash) { ', 오류 기록 있음' } else { '' }) + $(if ($hiddenByScreen) { ', 전체 화면이라 숨음' } else { '' })
    Report $name $ok $why
    return $sb
}

$null = Test-Launch '켜기: 친구 3명' 'normal' $good 15 3
# 쉬는 시간 알림 (시험에서는 30분 대신 30초. 입력 없는 테스트 PC 에서 친구가 잠들지 않게 혼자 놀기는 끔)
$sb = Start-Sandbox $exe (Join-Path $run 'break') 'brk' ($good + "Break=30`nPlay=0`n") @{ PEEKABOO_BREAK_FAST = '1' }
$said = Wait-Until { (Read-Text $sb.Log) -match 'break-reminder|auto-hide True|locked True' } 60
$log = Read-Text $sb.Log
try { $sb.Process.Kill() } catch { }
# 전체 화면·잠금 중에는 일부러 미루므로, 그 경우는 "미룸"으로 통과
$held = -not ($log -match 'break-reminder') -and ($log -match 'auto-hide True|locked True')
Report '쉬는 시간 알림' $said $(if ($held) { '화면이 전체 화면·잠금 상태라 알림을 미룸 (정상)' } elseif ($said) { '정한 시간이 지나자 친구가 쉬자고 말함' } else { '60초 안에 알림 없음' })

$bad = [ordered]@{
    '빈 파일'          = ''
    '머리 줄만'        = "[PeekabooFriends]`n"
    '알 수 없는 바이트' = [byte[]](1..4096 | ForEach-Object { Get-Random -Minimum 0 -Maximum 256 })
    '엄청 큰 좌표'      = "[PeekabooFriends]`nCharacter=치즈냥`nLeft=1e300`nTop=-1e308`nSnapped=0`nFriend2=아기 루돌프|1e309|NaN|1`n"
    'NaN·무한대'       = "[PeekabooFriends]`nCharacter=치즈냥`nLeft=NaN`nTop=Infinity`nScale=Infinity`nSnapped=0`n"
    '화면 밖 자리'      = "[PeekabooFriends]`nCharacter=치즈냥`nLeft=-50000`nTop=50000`nSnapped=0`nFriend2=아기 루돌프|60000|-40000|1`n"
    '없는 친구'        = "[PeekabooFriends]`nCharacter=없는친구`nLeft=900`nSnapped=1`n"
    '아주 긴 줄'       = "[PeekabooFriends]`nCharacter=치즈냥`nCustom=" + ('A' * 200000) + "`n"
    '엉터리 친구 코드'  = "[PeekabooFriends]`nCharacter=<script>`nCustom=PKB1-!!!!`nCustom=PKB1-AAAAAAAAAAAAAAAA`nFriend2=치즈냥|||`nFriend3=|||||`n"
}
$i = 0
foreach ($k in $bad.Keys) {
    $i++
    $min = @{ '엄청 큰 좌표' = 2; 'NaN·무한대' = 1; '화면 밖 자리' = 2; '아주 긴 줄' = 1; '엉터리 친구 코드' = 1 }[$k]
    $null = Test-Launch "망가진 설정: $k" "bad$i" $bad[$k] 8 ([int]$min)
}

# ── 5. 자동 업데이트 (가짜 Release 서버로 전 과정) ──
$fake = Join-Path $root 'tests\fake-release.js'
function Test-Update([string]$name, [string]$inst, [string]$mode) {
    $dir = Join-Path $Out "update\$inst"
    $appDir = Join-Path $dir 'app'; $srvDir = Join-Path $dir 'srv'
    New-Item -ItemType Directory -Force $appDir, $srvDir | Out-Null
    $appExe = Join-Path $appDir 'PeekabooFriends.exe'
    Copy-Item $exe $appExe
    # 새 버전 흉내: 같은 exe 끝에 표시를 붙여 지문을 다르게 (실행에는 영향 없음)
    $bytes = [IO.File]::ReadAllBytes($exe) + [Text.Encoding]::ASCII.GetBytes("PEEKABOO-UPDATE-TEST-$inst")
    [IO.File]::WriteAllBytes((Join-Path $srvDir 'PeekabooFriends.exe'), $bytes)
    $sha = (Get-FileHash (Join-Path $srvDir 'PeekabooFriends.exe') -Algorithm SHA256).Hash.ToLowerInvariant()
    $shaText = if ($mode -eq 'tampered') { ('0' * 64) } else { $sha }
    [IO.File]::WriteAllText((Join-Path $srvDir 'PeekabooFriends.exe.sha256'), "$shaText  PeekabooFriends.exe`n")
    $before = (Get-FileHash $appExe -Algorithm SHA256).Hash.ToLowerInvariant()
    $port = Get-Random -Minimum 20000 -Maximum 40000
    # retry: 처음 2번은 확인 실패(인터넷이 아직 안 붙은 상황) → 다시 해서 업데이트 / giveup: 계속 실패 → 3번만 다시 하고 멈춤
    $failFirst = @{ retry = 2; giveup = 99 }[$mode]; if (-not $failFirst) { $failFirst = 0 }
    $srv = Start-Process node -ArgumentList "$(Q $fake) $port $(Q $srvDir) v$short $failFirst" -PassThru -WindowStyle Hidden
    try {
        $up = Wait-Until { try { (Invoke-WebRequest "http://127.0.0.1:$port/ping" -UseBasicParsing -TimeoutSec 2).StatusCode -eq 200 } catch { $false } } 15
        if (-not $up) { Report $name $false '가짜 서버가 안 켜짐'; return }
        $envs = @{ PEEKABOO_UPDATE_API = "http://127.0.0.1:$port/latest"; PEEKABOO_UPDATE_DELAY = '2'; PEEKABOO_UPDATE_RETRY = '2'; PEEKABOO_UPDATE_AUTO = '1' }
        if ($mode -ne 'same') { $envs['PEEKABOO_FAKE_VERSION'] = '0.1' }
        $sb = Start-Sandbox $appExe $dir $inst $good $envs
        if ($mode -eq 'retry') {
            $swapped = Wait-Until { (Read-Text $sb.Log) -match 'update-swapped' } 60
            $log = Read-Text $sb.Log
            $fails = ([regex]::Matches($log, 'update-check-failed')).Count
            Report $name ($swapped -and $fails -eq 2 -and $log.Contains('update-retry 2')) "실패 ${fails}번 뒤 다시 해서 바꿔 끼움=$swapped"
        } elseif ($mode -eq 'giveup') {
            $gaveUp = Wait-Until { (Read-Text $sb.Log) -match 'update-retry-giveup' } 60
            Start-Sleep -Seconds 6   # 멈춘 뒤에도 계속 물어보는지 (다시 하는 간격 2초의 3배)
            $log = Read-Text $sb.Log
            $fails = ([regex]::Matches($log, 'update-check-failed')).Count
            Report $name ($gaveUp -and $fails -eq 4 -and -not $sb.Process.HasExited) "확인 ${fails}번(처음 1 + 다시 3) 뒤 멈춤=$gaveUp, 앱 계속 켜짐=$(-not $sb.Process.HasExited)"
        } elseif ($mode -eq 'ok') {
            $restarted = Wait-Until { (Read-Text $sb.Log) -match 'start v\S+ after-update' } 90
            $cleaned = Wait-Until { -not (Test-Path "$appExe.old") -and -not (Test-Path "$appExe.new") } 30
            $after = (Get-FileHash $appExe -Algorithm SHA256).Hash.ToLowerInvariant()
            $zone = Get-Item $appExe -Stream Zone.Identifier -ErrorAction SilentlyContinue
            $log = Read-Text $sb.Log
            $ini = Read-Text $sb.Ini
            $running = @(Get-Process -Name PeekabooFriends -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $appExe }).Count
            Report "$name - 받아서 바꿔 끼우기" ($log.Contains('update-swapped') -and $after -eq $sha) "지문 일치=$($after -eq $sha)"
            Report "$name - 새 버전으로 다시 켜짐" ($restarted -and $running -ge 1 -and -not ($log -match 'crash')) "다시 켜짐=$restarted, 떠 있는 앱 ${running}개"
            Report "$name - 옛 파일 정리" $cleaned '.old/.new 남지 않음'
            Report "$name - 인터넷 표시 없음 (Windows 경고 안 뜸)" ($null -eq $zone) $(if ($zone) { 'Zone.Identifier 있음' } else { 'Zone.Identifier 없음' })
            Report "$name - 친구·설정 그대로" ($ini.Contains('Character=치즈냥') -and $ini.Contains('아기 루돌프')) 'settings.ini 유지'
        } elseif ($mode -eq 'tampered') {
            $refused = Wait-Until { (Read-Text $sb.Log) -match '올바르지 않아서' } 60
            $after = (Get-FileHash $appExe -Algorithm SHA256).Hash.ToLowerInvariant()
            Report $name ($refused -and $after -eq $before -and -not (Test-Path "$appExe.new") -and -not $sb.Process.HasExited) "거부=$refused, exe 그대로=$($after -eq $before), 앱 계속 켜짐=$(-not $sb.Process.HasExited)"
        } else {
            $checked = Wait-Until { (Read-Text $sb.Log) -match 'update-check current=' } 40
            Start-Sleep -Seconds 3
            $log = Read-Text $sb.Log
            Report $name ($checked -and -not $log.Contains('update-swapped')) "확인함=$checked, 바꿔 끼움=$($log.Contains('update-swapped'))"
        }
    } finally {
        Stop-ByPath $appExe
        try { $srv.Kill() } catch { }
    }
}
Test-Update '업데이트: 새 버전' 'upd1' 'ok'
Test-Update '업데이트: 지문이 틀린 파일은 거부' 'upd2' 'tampered'
Test-Update '업데이트: 같은 버전이면 그대로' 'upd3' 'same'
Test-Update '업데이트: 확인 실패하면 다시 해서 받기' 'upd4' 'retry'
Test-Update '업데이트: 계속 실패하면 3번만 다시 하고 멈춤' 'upd5' 'giveup'

$env:PEEKABOO_DEV = $prevDev; $env:PEEKABOO_DATA = $prevData
$fail = Write-Summary $Out $title
if ($fail -gt 0) { exit 1 } else { exit 0 }
