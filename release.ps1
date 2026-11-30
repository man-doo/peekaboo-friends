# 빼꼼 친구들 새 버전 내기
#   사용: powershell -ExecutionPolicy Bypass -File release.ps1 -Version 1.1 -Notes "말풍선 겹침 고침"
#   1) 소스의 버전 숫자를 바꾸고  2) 빌드하고  3) dist\ 에 exe 와 SHA-256 지문 파일을 만든다
#   4) 환경 변수 GITHUB_TOKEN 이 있으면 GitHub Release(v버전)를 만들고 두 파일을 올린다
#      (없으면 웹에서 올리는 방법을 알려 준다)
#   ※ Release 를 만들기 전에 바뀐 소스를 먼저 push 해 두세요. 태그가 main 의 최신 커밋에 붙어요.
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Notes = ''
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = 'man-doo/peekaboo-friends'
if ($Version -notmatch '^\d+\.\d+(\.\d+)?$') { throw '버전은 1.1 또는 1.1.2 처럼 숫자로 적어 주세요.' }

# 1) 버전 숫자
$cs = Join-Path $root 'src\PeekabooFriends.cs'
$parts = @($Version.Split('.')) + @('0', '0')
$asm = ($parts[0..2] -join '.') + '.0'
$t = [IO.File]::ReadAllText($cs, [Text.Encoding]::UTF8)
$t = $t -replace 'public const string Version = "[^"]*"', ('public const string Version = "' + $Version + '"')
$t = $t -replace 'AssemblyVersion\("[^"]*"\)', ('AssemblyVersion("' + $asm + '")')
$t = $t -replace 'AssemblyFileVersion\("[^"]*"\)', ('AssemblyFileVersion("' + $asm + '")')
[IO.File]::WriteAllText($cs, $t, (New-Object Text.UTF8Encoding($true)))
Write-Output "버전: v$Version ($asm)"

# 2) 빌드
& (Join-Path $root 'src\build.ps1')

# 3) 배포 파일
$dist = Join-Path $root 'dist'
New-Item -ItemType Directory -Force $dist | Out-Null
$exe = Join-Path $dist 'PeekabooFriends.exe'
Copy-Item (Join-Path $root 'PeekabooFriends.exe') $exe -Force
$hash = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText("$exe.sha256", "$hash  PeekabooFriends.exe`n", (New-Object Text.UTF8Encoding($false)))
Write-Output "배포 파일: $exe"
Write-Output "SHA-256: $hash"

# 4) GitHub Release
if (-not $env:GITHUB_TOKEN) {
    Write-Output ''
    Write-Output '웹에서 올리기:'
    Write-Output "  1. https://github.com/$repo/releases/new 열기"
    Write-Output "  2. Tag: v$Version  /  Title: v$Version  /  설명: 바뀐 점"
    Write-Output '  3. dist\PeekabooFriends.exe 와 dist\PeekabooFriends.exe.sha256 두 파일을 끌어다 놓고 Publish'
    Write-Output '  (두 파일이 모두 있어야 앱이 자동 업데이트를 할 수 있어요)'
    return
}
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$headers = @{ Authorization = "Bearer $env:GITHUB_TOKEN"; Accept = 'application/vnd.github+json'; 'User-Agent' = 'peekaboo-release' }
$body = @{ tag_name = "v$Version"; name = "v$Version"; body = $Notes; target_commitish = 'main' } | ConvertTo-Json
$rel = Invoke-RestMethod -Method Post -Uri "https://api.github.com/repos/$repo/releases" -Headers $headers -Body ([Text.Encoding]::UTF8.GetBytes($body)) -ContentType 'application/json; charset=utf-8'
foreach ($f in @($exe, "$exe.sha256")) {
    $name = [IO.Path]::GetFileName($f)
    Invoke-RestMethod -Method Post -Uri "https://uploads.github.com/repos/$repo/releases/$($rel.id)/assets?name=$name" -Headers $headers -InFile $f -ContentType 'application/octet-stream' | Out-Null
    Write-Output "올림: $name"
}
Write-Output "완료: $($rel.html_url)"
