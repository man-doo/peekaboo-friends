# 빼꼼 친구들 새 버전 내기
#   powershell -ExecutionPolicy Bypass -File release.ps1 -Version 1.1
#
#   1) release-notes\v1.1.md (바뀐 점, 업데이트 창에 그대로 보임)이 있는지 확인
#   2) 소스의 버전 숫자를 바꾸고 내 PC 에서 자동 테스트 (tests\run-tests.ps1)
#   3) "v1.1" 커밋과 태그를 GitHub 에 올림
#      → GitHub Actions 가 다시 빌드·테스트하고 "미리 보기(pre-release)" Release 를 만든다
#        미리 보기는 사용자 앱에 아직 안 보인다
#   그다음 (스크립트가 마지막에 다시 알려 줌):
#   4) powershell -ExecutionPolicy Bypass -File tests\real-update-test.ps1 -Tag v1.1   ← 실제 인터넷으로 업데이트 확인
#   5) GitHub > Actions > "모두에게 배포" > Run workflow > v1.1                         ← 이때부터 사용자에게 알림
#
#   -SkipTests : 내 PC 테스트 건너뛰기 (GitHub 에서는 어차피 다시 테스트함)
#   -NoPush    : 커밋·태그까지만 하고 올리지 않기
param(
    [Parameter(Mandatory = $true)][string]$Version,
    [switch]$SkipTests,
    [switch]$NoPush
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$repoUrl = 'https://github.com/man-doo/peekaboo-friends'
if ($Version -notmatch '^\d+\.\d+(\.\d+)?$') { throw '버전은 1.1 또는 1.1.2 처럼 숫자로 적어 주세요.' }
$tag = "v$Version"
$notes = "release-notes/$tag.md"

Push-Location $root
try {
    if ((git rev-parse --abbrev-ref HEAD) -ne 'main') { throw 'main 브랜치에서 실행해 주세요.' }
    if (git tag -l $tag) { throw "$tag 는 이미 있어요. 더 큰 숫자로 해 주세요." }
    $dirty = @(git status --porcelain -uall | Where-Object { $_.Substring(3).Trim('"') -ne $notes })
    if ($dirty.Count) { throw "커밋하지 않은 변경이 있어요. 먼저 커밋해 주세요:`n$($dirty -join "`n")" }
    if (-not (Test-Path $notes)) {
        New-Item -ItemType Directory -Force 'release-notes' | Out-Null
        [IO.File]::WriteAllText((Join-Path $root $notes), "- `n", (New-Object Text.UTF8Encoding($false)))
        throw "$notes 를 만들었어요. 바뀐 점을 적고 다시 실행해 주세요. (업데이트 창에 그대로 보여요)"
    }

    # 1) 버전 숫자
    $cs = Join-Path $root 'src\PeekabooFriends.cs'
    $parts = @($Version.Split('.')) + @('0', '0')
    $asm = ($parts[0..2] -join '.') + '.0'
    $t = [IO.File]::ReadAllText($cs, [Text.Encoding]::UTF8)
    $t = $t -replace 'public const string Version = "[^"]*"', ('public const string Version = "' + $Version + '"')
    $t = $t -replace 'AssemblyVersion\("[^"]*"\)', ('AssemblyVersion("' + $asm + '")')
    $t = $t -replace 'AssemblyFileVersion\("[^"]*"\)', ('AssemblyFileVersion("' + $asm + '")')
    [IO.File]::WriteAllText($cs, $t, (New-Object Text.UTF8Encoding($true)))
    Write-Output "버전: $tag ($asm)"

    # 2) 내 PC 에서 테스트
    if (-not $SkipTests) {
        powershell -NoProfile -ExecutionPolicy Bypass -File (Join-Path $root 'tests\run-tests.ps1')
        if ($LASTEXITCODE -ne 0) {
            git checkout -- src/PeekabooFriends.cs
            throw '테스트가 실패해서 멈췄어요 (버전 숫자는 되돌렸어요). test-out\summary.md 를 보세요.'
        }
    }

    # 3) 커밋 · 태그 · 올리기
    git add src/PeekabooFriends.cs $notes
    git commit -m $tag
    if ($LASTEXITCODE -ne 0) { throw '커밋 실패' }
    git tag -a $tag -m $tag
    if ($NoPush) { Write-Output "커밋과 태그만 만들었어요. 올리려면: git push origin main; git push origin $tag"; return }
    git push origin main
    if ($LASTEXITCODE -ne 0) { throw 'main 올리기 실패' }
    git push origin $tag
    if ($LASTEXITCODE -ne 0) { throw '태그 올리기 실패' }

    Write-Output ''
    Write-Output "올렸어요. GitHub 이 빌드·테스트 후 미리 보기 Release 를 만들어요 (10분쯤): $repoUrl/actions"
    Write-Output '미리 보기가 생기면:'
    Write-Output "  1) powershell -ExecutionPolicy Bypass -File tests\real-update-test.ps1 -Tag $tag"
    Write-Output "  2) 모두 통과하면 $repoUrl/actions/workflows/promote.yml 에서 Run workflow → $tag"
}
finally { Pop-Location }
