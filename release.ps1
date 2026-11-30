# 빼꼼 친구들 새 버전 내기
#   사용: powershell -ExecutionPolicy Bypass -File release.ps1 -Version 1.1 -Notes "말풍선 겹침 고침"
#   1) 소스의 버전 숫자를 바꾸고  2) 빌드하고  3) dist\ 에 exe 와 SHA-256 지문 파일을 만들고
#   4) GitHub Release(v버전)를 만들어 두 파일을 올린다
#      - 로그인: 환경 변수 GITHUB_TOKEN, 없으면 git push 때 저장된 man-doo 로그인(Git Credential Manager)을 쓴다
#      - 로그인 정보가 없으면 웹에서 올리는 방법을 알려 준다
#   -UploadOnly : 이미 만들어 둔 dist\ 파일을 다시 빌드하지 않고 올리기만
#   -Notes 를 비우면 dist\notes.md 가 있을 때 그 내용을 설명으로 쓴다
#   ※ Release 를 만들기 전에 바뀐 소스를 먼저 push 해 두세요. 태그가 main 의 최신 커밋에 붙어요.
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Notes = '',
    [switch]$UploadOnly
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$repo = 'man-doo/peekaboo-friends'
$owner = 'man-doo'
if ($Version -notmatch '^\d+\.\d+(\.\d+)?$') { throw '버전은 1.1 또는 1.1.2 처럼 숫자로 적어 주세요.' }
$dist = Join-Path $root 'dist'
$exe = Join-Path $dist 'PeekabooFriends.exe'

if (-not $UploadOnly) {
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
    New-Item -ItemType Directory -Force $dist | Out-Null
    Copy-Item (Join-Path $root 'PeekabooFriends.exe') $exe -Force
    $hash = (Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant()
    [IO.File]::WriteAllText("$exe.sha256", "$hash  PeekabooFriends.exe`n", (New-Object Text.UTF8Encoding($false)))
    Write-Output "배포 파일: $exe"
    Write-Output "SHA-256: $hash"
}

# 올릴 파일 확인 (exe 버전이 맞는지, 지문이 맞는지)
if (-not (Test-Path $exe) -or -not (Test-Path "$exe.sha256")) { throw 'dist\ 에 배포 파일이 없어요. -UploadOnly 없이 한 번 실행해 주세요.' }
$fileVer = (Get-Item $exe).VersionInfo.FileVersion
if (-not $fileVer.StartsWith($Version)) { throw "dist\PeekabooFriends.exe 의 버전($fileVer)이 v$Version 과 달라요." }
$expect = ([IO.File]::ReadAllText("$exe.sha256") -split '\s+')[0]
if ((Get-FileHash $exe -Algorithm SHA256).Hash.ToLowerInvariant() -ne $expect) { throw '지문 파일과 exe 가 맞지 않아요. -UploadOnly 없이 다시 만들어 주세요.' }
if (-not $Notes -and (Test-Path (Join-Path $dist 'notes.md'))) { $Notes = [IO.File]::ReadAllText((Join-Path $dist 'notes.md'), [Text.Encoding]::UTF8) }

# 4) GitHub Release
$token = $env:GITHUB_TOKEN
if (-not $token) {
    # git push 때 저장된 로그인 정보 (이 PC 안에서만 쓰고 화면에 보이지 않음)
    $saved = "protocol=https`nhost=github.com`nusername=$owner`n`n" | git credential fill 2>$null
    $line = $saved | Where-Object { $_ -like 'password=*' } | Select-Object -First 1
    if ($line) { $token = $line.Substring(9) }
}
if (-not $token) {
    Write-Output ''
    Write-Output '로그인 정보가 없어서 웹에서 올려 주세요:'
    Write-Output "  1. https://github.com/$repo/releases/new 열기"
    Write-Output "  2. Tag: v$Version  /  Title: v$Version  /  설명: 바뀐 점"
    Write-Output '  3. dist\PeekabooFriends.exe 와 dist\PeekabooFriends.exe.sha256 두 파일을 끌어다 놓고 Publish'
    Write-Output '  (두 파일이 모두 있어야 앱이 자동 업데이트를 할 수 있어요)'
    return
}
[Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
$headers = @{ Authorization = "Bearer $token"; Accept = 'application/vnd.github+json'; 'User-Agent' = 'peekaboo-release' }
$body = @{ tag_name = "v$Version"; name = "v$Version"; body = $Notes; target_commitish = 'main' } | ConvertTo-Json
$rel = Invoke-RestMethod -Method Post -Uri "https://api.github.com/repos/$repo/releases" -Headers $headers -Body ([Text.Encoding]::UTF8.GetBytes($body)) -ContentType 'application/json; charset=utf-8'
foreach ($f in @($exe, "$exe.sha256")) {
    $name = [IO.Path]::GetFileName($f)
    Invoke-RestMethod -Method Post -Uri "https://uploads.github.com/repos/$repo/releases/$($rel.id)/assets?name=$name" -Headers $headers -InFile $f -ContentType 'application/octet-stream' | Out-Null
    Write-Output "올림: $name"
}
$token = $null
Write-Output "완료: $($rel.html_url)"
