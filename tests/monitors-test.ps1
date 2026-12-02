# 여러 모니터·화면 배율 확인 (모니터가 달린 내 PC 에서만. GitHub 서버에는 모니터가 하나뿐)
#   powershell -ExecutionPolicy Bypass -File tests\monitors-test.ps1 [-Exe <exe>]
#   주 모니터의 친구 하나를 다른 모니터 작업표시줄 근처에 "놓은 것처럼" 해서 붙는지도 본다 (마우스는 안 움직임)
#   배율 확인: 설정 > 디스플레이에서 한 모니터만 배율을 바꾼 뒤 다시 돌리면 된다
param([string]$Exe = '', [string]$Out = '')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent (Split-Path -Parent $MyInvocation.MyCommand.Path)
. (Join-Path $root 'tests\lib.ps1')
if (-not $Out) { $Out = Join-Path $root 'test-out\monitors' }
$Out = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out)
if (Test-Path $Out) { Remove-Item $Out -Recurse -Force }
New-Item -ItemType Directory -Force $Out | Out-Null
$title = '빼꼼 친구들 여러 모니터 확인'

if ($Exe) { $exe = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Exe) }
else {
    $exe = Join-Path $Out 'app\PeekabooFriends.exe'
    New-Item -ItemType Directory -Force (Split-Path $exe) | Out-Null
    & (Join-Path $root 'src\build.ps1') -Out $exe | Out-Null
}

# 앱이 보는 모니터 (DIP) 와 실제 화면 픽셀 모니터 — 같은 순서
$prevDev = $env:PEEKABOO_DEV; $env:PEEKABOO_DEV = '1'
$sf = Join-Path $Out 'screens.txt'
$p = Start-Process $exe -ArgumentList "--screens $(Q $sf)" -PassThru; $p.WaitForExit(30000) | Out-Null
$env:PEEKABOO_DEV = $prevDev
$ci = [Globalization.CultureInfo]::InvariantCulture
$app = @(Get-Content $sf | Where-Object { $_ -like 'screen *' } | ForEach-Object { , ([double[]]($_.Split(' ') | Select-Object -Skip 1 | ForEach-Object { [double]::Parse($_, $ci) })) })
$phys = @([PkbWin]::Monitors())
$desc = for ($i = 0; $i -lt $phys.Count; $i++) { $m = $phys[$i]; "$($i+1)번 $($m[2]-$m[0])x$($m[3]-$m[1]) 배율 $($m[8])%" + $(if ($m[9]) { ' (주)' } else { '' }) }
Report '모니터' ($app.Count -eq $phys.Count -and $app.Count -ge 1) ($desc -join ', ')

# 친구 배치: 모니터마다 한 명씩 작업표시줄에, 그리고 없는 모니터 자리·모니터 사이 빈 곳에 한 명씩
$names = @('치즈냥', '아기 루돌프', '눈사람', '시바견', '꿀꿀 돼지')
$slots = New-Object System.Collections.ArrayList
for ($i = 0; $i -lt [math]::Min($app.Count, 3); $i++) {
    $a = $app[$i]
    [void]$slots.Add(@{ Name = $names[$slots.Count]; Left = [math]::Round(($a[5] + $a[7]) / 2 - 80); Top = $a[8] - 150; Snap = 1; Mon = $i })
}
[void]$slots.Add(@{ Name = $names[$slots.Count]; Left = -50000; Top = 3000; Snap = 1; Mon = -1 })                 # 떼어 낸 모니터에 있던 친구
$primary = $app | Where-Object { $_[0] -eq 1 } | Select-Object -First 1
[void]$slots.Add(@{ Name = $names[$slots.Count]; Left = $primary[3] - 400; Top = $primary[4] + 600; Snap = 0; Mon = -1 }) # 주 모니터 아래 빈 곳
$ini = "[PeekabooFriends]`nScale=1`nSnow=1`nTalk=0`nTogether=0`nHideSeek=0`nPlay=0`n"
$n = 0
foreach ($s in $slots) {
    $n++
    $v = "$($s.Name)|$($s.Left.ToString($ci))|$($s.Top.ToString($ci))|$($s.Snap)"
    if ($n -eq 1) { $ini += "Character=$($s.Name)`nLeft=$($s.Left.ToString($ci))`nTop=$($s.Top.ToString($ci))`nSnapped=$($s.Snap)`n" } else { $ini += "Friend$n=$v`n" }
}
# 주 모니터 친구를 다른 모니터 작업표시줄 30 위에 놓은 것처럼 (PEEKABOO_TEST_DROP)
$pIdx = [array]::IndexOf(@($app | ForEach-Object { $_[0] }), [double]1)
$tIdx = if ($pIdx -eq 0) { 1 } else { 0 }
$extra = @{}
if ($app.Count -ge 2) {
    $mover = ($slots | Where-Object { $_.Mon -eq $pIdx } | Select-Object -First 1).Name
    $ta = $app[$tIdx]
    $extra['PEEKABOO_TEST_DROP'] = "$mover|$((($ta[5] + $ta[7]) / 2 - 300).ToString($ci))|$(($ta[8] - 150 - 30).ToString($ci))"
}
$sb = Start-Sandbox $exe (Join-Path $Out 'run') 'mon' $ini $extra
Start-Sleep -Seconds 4

function Get-Friends { @([PkbWin]::Windows($sb.Process.Id) | Where-Object { $_[3] - $_[1] -gt 120 }) }
# 작업표시줄에 붙은 친구 창의 아래 끝 = 작업 영역 아래 + 10 DIP (그림 바닥선 아래 여백)
function Test-OnTaskbar($w, $m) { [math]::Abs($w[3] - ($m[7] + [math]::Round(10 * $m[8] / 100))) -le 3 }

$wins = Get-Friends
for ($i = 0; $i -lt [math]::Min($app.Count, 3); $i++) {
    $m = $phys[$i]
    $hit = @($wins | Where-Object { $_[4] -eq $i -and (Test-OnTaskbar $_ $m) })
    Report "$($i+1)번 모니터 작업표시줄에 붙기" ($hit.Count -ge 1) "그 모니터 작업표시줄 위 친구 $($hit.Count)명"
}
# 친구 그림 상자(창에서 눈 내리는 여백을 뺀 160x160)가 한 모니터 안에 다 들어와야 함
$lost = @($wins | Where-Object {
    $w = $_; $mx = ($w[2] - $w[0]) * 50 / 260; $my = ($w[3] - $w[1]) * 60 / 220
    -not ($phys | Where-Object { $w[0] + $mx -ge $_[0] - 2 -and $w[2] - $mx -le $_[2] + 2 -and $w[1] + $my -ge $_[1] - 30 -and $w[3] -le $_[3] + 30 })
}).Count
Report '없는 모니터·빈 곳의 친구도 화면 안으로' ($wins.Count -eq $slots.Count -and $lost -eq 0) "친구 창 $($wins.Count)/$($slots.Count), 화면에 다 안 들어온 창 $lost"

if ($app.Count -ge 2) {
    $t = $phys[$tIdx]
    $before = @($wins | Where-Object { $_[4] -eq $tIdx -and (Test-OnTaskbar $_ $t) }).Count
    Start-Sleep -Seconds 6
    $after = @(Get-Friends | Where-Object { $_[4] -eq $tIdx -and (Test-OnTaskbar $_ $t) }).Count
    $dropped = (Read-Text $sb.Log) -match 'test-drop .* snapped=True'
    $saved = (Read-Text $sb.Ini) -match ([regex]::Escape($mover) + '\|-?[\d.]+\|[\d.]+\|1')
    Report '다른 모니터 작업표시줄 근처에 놓으면 붙기' ($dropped -and $after -eq $before + 1 -and $saved) "$($tIdx+1)번 모니터 작업표시줄 친구 $before → ${after}명, 저장=$saved"
}
$log = Read-Text $sb.Log
Stop-ByPath $exe
Report '오류 기록 없음' (-not ($log -match 'crash')) $(if ($log -match 'crash') { '오류 기록 있음' } else { '없음' })
$fail = Write-Summary $Out $title
if ($fail -gt 0) { exit 1 } else { exit 0 }
