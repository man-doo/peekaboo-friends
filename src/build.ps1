# 빼꼼 친구들 exe 빌드
#   필요한 것: Windows 기본 .NET Framework 4 컴파일러(csc), Node.js(그림 미리 그리기용, 빌드할 때만)
#   1) mdata.js 의 친구 정의를 friends.tsv.gz 로 묶는다 (그림은 앱 안의 Mochi.cs 가 그림)
#   2) 아이콘 없이 한 번 빌드 → 그 exe 로 아이콘을 그린다
#   3) 아이콘을 넣어 최종 빌드 → ..\PeekabooFriends.exe (또는 -Out 경로)
#   -Ref <파일> : mochi.js 로 그린 기준 그림도 적어 둔다 (테스트에서 Mochi.cs 와 비교)
param([string]$Out = '', [string]$Ref = '')
$ErrorActionPreference = 'Stop'
$src = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = if ($Out) { $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Out) } else { Join-Path (Split-Path -Parent $src) 'PeekabooFriends.exe' }
$obj = Join-Path $src 'obj'
$fw  = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$wpf = Join-Path $fw 'WPF'

if (Test-Path $obj) { Remove-Item $obj -Recurse -Force }
New-Item -ItemType Directory -Force $obj | Out-Null

$data = Join-Path $obj 'friends.tsv.gz'
if ($Ref) { node (Join-Path $src 'gen-data.js') $data ($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Ref)) } else { node (Join-Path $src 'gen-data.js') $data }
if ($LASTEXITCODE -ne 0) { throw '그림 데이터 만들기 실패' }

# 글꼴(주아·고운돋움, OFL)은 WPF 가 pack://application 주소로 읽을 수 있게 .g.resources 로 묶는다
$gres = Join-Path $obj 'PeekabooFriends.g.resources'
$rw = New-Object System.Resources.ResourceWriter($gres)
foreach ($f in Get-ChildItem (Join-Path $src 'fonts') -File) {
    $rw.AddResource('fonts/' + $f.Name.ToLowerInvariant(), (New-Object System.IO.MemoryStream(,[IO.File]::ReadAllBytes($f.FullName))))
}
$rw.Generate(); $rw.Close()

$resources = @(
    "/resource:$gres,PeekabooFriends.g.resources",
    "/resource:$data,friends.tsv.gz",
    "/resource:$(Join-Path $src 'app.css'),app.css",
    "/resource:$(Join-Path $src 'Picker.xaml'),Picker.xaml",
    "/resource:$(Join-Path $src 'SettingsWindow.xaml'),SettingsWindow.xaml"
)

function Invoke-Csc([string]$target, [string]$icon) {
    $cscArgs = @('/nologo', '/target:winexe', '/optimize+', '/codepage:65001', "/out:$target",
        "/reference:$(Join-Path $wpf 'PresentationFramework.dll')",
        "/reference:$(Join-Path $wpf 'PresentationCore.dll')",
        "/reference:$(Join-Path $wpf 'WindowsBase.dll')",
        "/reference:$(Join-Path $wpf 'UIAutomationTypes.dll')",
        "/reference:$(Join-Path $fw 'System.Xaml.dll')",
        "/reference:$(Join-Path $fw 'System.Xml.dll')",
        "/reference:$(Join-Path $fw 'System.Drawing.dll')",
        "/reference:$(Join-Path $fw 'System.Windows.Forms.dll')",
        "/reference:$(Join-Path $fw 'System.Web.Extensions.dll')") + $resources
    if ($icon) { $cscArgs += "/win32icon:$icon" }
    $cscArgs += @(Get-ChildItem (Join-Path $src '*.cs') | ForEach-Object { $_.FullName })
    & (Join-Path $fw 'csc.exe') @cscArgs
    if ($LASTEXITCODE -ne 0) { throw "컴파일 실패 ($LASTEXITCODE)" }
}

$tmpExe = Join-Path $obj 'stage1.exe'
Invoke-Csc $tmpExe $null
$ico = Join-Path $obj 'app.ico'
$env:PEEKABOO_DEV = '1'   # 빌드용 옵션(--icon) 켜기
$p = Start-Process $tmpExe -ArgumentList "--icon `"$ico`"" -PassThru -Wait
Remove-Item Env:PEEKABOO_DEV
if ($p.ExitCode -ne 0 -or -not (Test-Path $ico)) { throw '아이콘 만들기 실패' }

Invoke-Csc $out $ico
Write-Output "빌드 완료: $out"
