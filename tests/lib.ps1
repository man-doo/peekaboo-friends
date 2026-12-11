# 테스트 공용 도구 (run-tests.ps1, monitors-test.ps1, real-update-test.ps1 에서 씀)

$script:results = New-Object System.Collections.ArrayList
if ($env:GITHUB_ACTIONS) { try { [Console]::OutputEncoding = New-Object Text.UTF8Encoding($false) } catch { } }

function Report([string]$name, [bool]$ok, [string]$detail) {
    [void]$script:results.Add([pscustomobject]@{ Name = $name; Ok = $ok; Detail = $detail })
    $mark = if ($ok) { '통과' } else { '실패' }
    Write-Host "[$mark] $name - $detail"
    # GitHub Actions: 실패한 테스트는 실행 화면 맨 위에 바로 보이게 (로그인 없이도 보임)
    if (-not $ok -and $env:GITHUB_ACTIONS) { Write-Host ("::error title=테스트 실패::" + (("$name - $detail") -replace "`r?`n", ' ')) }
}

function Write-Summary([string]$outDir, [string]$title) {
    $lines = @("## $title", '', '| 결과 | 테스트 | 내용 |', '|---|---|---|')
    foreach ($r in $script:results) {
        $mark = if ($r.Ok) { '✅' } else { '❌' }
        $lines += "| $mark | $($r.Name) | $(($r.Detail -replace '\|', '/') -replace "`r?`n", ' ') |"
    }
    $fail = @($script:results | Where-Object { -not $_.Ok }).Count
    $lines += ''
    $lines += "통과 $($script:results.Count - $fail) / 실패 $fail"
    $utf8 = New-Object Text.UTF8Encoding($false)
    [IO.File]::WriteAllLines((Join-Path $outDir 'summary.md'), [string[]]$lines, $utf8)
    if ($env:GITHUB_STEP_SUMMARY) { [IO.File]::AppendAllText($env:GITHUB_STEP_SUMMARY, (($lines -join "`n") + "`n"), $utf8) }
    Write-Host ''
    Write-Host "통과 $($script:results.Count - $fail) / 실패 $fail   (자세히: $(Join-Path $outDir 'summary.md'))"
    return $fail
}

function Q([string]$s) { return '"' + $s + '"' }

function Read-Text([string]$path) {
    # 앱이 기록을 쓰는 중에도 막지 않도록 같이 쓰기를 허락하고 읽는다
    if (-not (Test-Path $path)) { return '' }
    try {
        $fs = New-Object IO.FileStream($path, [IO.FileMode]::Open, [IO.FileAccess]::Read, [IO.FileShare]'ReadWrite, Delete')
        try { return (New-Object IO.StreamReader($fs, [Text.Encoding]::UTF8)).ReadToEnd() } finally { $fs.Dispose() }
    } catch { return '' }
}

# 시험용 앱 띄우기: 실제 설정 대신 $dir\data, 이미 켜진 친구들과 겹치지 않는 이름, 기록은 $dir\log.txt
function Start-Sandbox([string]$exePath, [string]$dir, [string]$instance, $settings, [hashtable]$extraEnv = @{}) {
    $data = Join-Path $dir 'data'
    New-Item -ItemType Directory -Force $data | Out-Null
    $ini = Join-Path $data 'settings.ini'
    if ($settings -is [byte[]]) { [IO.File]::WriteAllBytes($ini, $settings) }
    elseif ($null -ne $settings) { [IO.File]::WriteAllText($ini, [string]$settings, (New-Object Text.UTF8Encoding($false))) }
    $log = Join-Path $dir 'log.txt'
    $envs = @{
        PEEKABOO_DEV = '1'; PEEKABOO_DATA = $data; PEEKABOO_INSTANCE = $instance; PEEKABOO_LOG = $log
        PEEKABOO_UPDATE_DELAY = '99999'; PEEKABOO_UPDATE_API = 'http://127.0.0.1:9/none'
    }
    foreach ($k in $extraEnv.Keys) { $envs[$k] = $extraEnv[$k] }
    $saved = @{}
    foreach ($k in $envs.Keys) { $saved[$k] = [Environment]::GetEnvironmentVariable($k); [Environment]::SetEnvironmentVariable($k, $envs[$k]) }
    try { $p = Start-Process -FilePath $exePath -PassThru; $null = $p.Handle }
    finally { foreach ($k in $saved.Keys) { [Environment]::SetEnvironmentVariable($k, $saved[$k]) } }
    return [pscustomobject]@{ Process = $p; Dir = $dir; Log = $log; Ini = $ini; Exe = $exePath }
}

# 그 exe 경로로 떠 있는 시험용 앱만 끈다 (평소 쓰는 친구들은 경로가 달라서 건드리지 않음)
function Stop-ByPath([string]$exePath) {
    $full = [IO.Path]::GetFullPath($exePath)
    Get-Process -Name PeekabooFriends -ErrorAction SilentlyContinue | Where-Object {
        try { $_.Path -and ([IO.Path]::GetFullPath($_.Path) -eq $full) } catch { $false }
    } | ForEach-Object { try { $_.Kill(); $_.WaitForExit(5000) | Out-Null } catch { } }
}

function Wait-Until([scriptblock]$cond, [int]$seconds) {
    $sw = [Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $seconds) {
        if (& $cond) { return $true }
        Start-Sleep -Milliseconds 400
    }
    return (& $cond)
}

# 창 위치를 실제 화면 픽셀로 (배율이 다른 모니터에서도 정확하게)
if (-not ('PkbWin' -as [type])) {
    Add-Type -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
public static class PkbWin
{
    [StructLayout(LayoutKind.Sequential)] public struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public int dwFlags; }
    delegate bool EnumProc(IntPtr h, IntPtr l);
    delegate bool MonProc(IntPtr m, IntPtr dc, ref RECT r, IntPtr l);
    [DllImport("user32.dll")] static extern bool EnumWindows(EnumProc f, IntPtr l);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
    [DllImport("user32.dll")] static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, MonProc f, IntPtr l);
    [DllImport("user32.dll")] static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);
    [DllImport("user32.dll")] static extern IntPtr SetThreadDpiAwarenessContext(IntPtr c);
    [DllImport("user32.dll")] static extern uint GetDpiForWindow(IntPtr h);
    [DllImport("shcore.dll")] static extern int GetDpiForMonitor(IntPtr m, int type, out uint x, out uint y);
    [DllImport("user32.dll")] static extern IntPtr MonitorFromRect(ref RECT r, uint flags);

    static void PerMonitor() { try { SetThreadDpiAwarenessContext(new IntPtr(-4)); } catch { } }

    // 보이는 창: [left, top, right, bottom, 그 창이 가장 많이 걸친 모니터 번호]
    public static List<int[]> Windows(int pid)
    {
        PerMonitor();
        var mons = MonitorHandles();
        var list = new List<int[]>();
        EnumWindows((h, l) =>
        {
            uint p; GetWindowThreadProcessId(h, out p);
            RECT r;
            if (p == pid && IsWindowVisible(h) && GetWindowRect(h, out r))
            {
                IntPtr m = MonitorFromRect(ref r, 2);
                list.Add(new[] { r.Left, r.Top, r.Right, r.Bottom, mons.IndexOf(m) });
            }
            return true;
        }, IntPtr.Zero);
        return list;
    }

    static List<IntPtr> MonitorHandles()
    {
        var hs = new List<IntPtr>();
        EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (IntPtr m, IntPtr dc, ref RECT r, IntPtr l) => { hs.Add(m); return true; }, IntPtr.Zero);
        return hs;
    }

    // 모니터: [left, top, right, bottom, 작업영역 left, top, right, bottom, 배율(%), 주 모니터=1]
    public static List<int[]> Monitors()
    {
        PerMonitor();
        var list = new List<int[]>();
        foreach (var m in MonitorHandles())
        {
            var mi = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            GetMonitorInfo(m, ref mi);
            uint dx = 96, dy = 96;
            try { GetDpiForMonitor(m, 0, out dx, out dy); } catch { }
            list.Add(new[] { mi.rcMonitor.Left, mi.rcMonitor.Top, mi.rcMonitor.Right, mi.rcMonitor.Bottom,
                             mi.rcWork.Left, mi.rcWork.Top, mi.rcWork.Right, mi.rcWork.Bottom, (int)Math.Round(dx * 100.0 / 96), (mi.dwFlags & 1) });
        }
        return list;
    }
}
'@
}
