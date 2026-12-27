# 팀원 PC가 작업을 시작할 준비가 됐는지 확인한다.
# 읽기만 한다. 아무것도 설치하거나 바꾸지 않는다.
# 실행: powershell -ExecutionPolicy Bypass -File tools\check-setup.ps1

$unityVersion = '6000.3.9f1'
$repo = Split-Path -Parent $PSScriptRoot
$script:todo = 0

function Show-Check([bool]$ok, [string]$name, [string]$fix) {
    if ($ok) {
        Write-Host "[정상] $name" -ForegroundColor Green
    } else {
        $script:todo++
        Write-Host "[필요] $name" -ForegroundColor Yellow
        Write-Host "       -> $fix"
    }
}

function Test-Tool([string]$name) {
    return [bool](Get-Command $name -ErrorAction SilentlyContinue)
}

Write-Host ''
Write-Host 'High-King 시작 준비 확인'
Write-Host '------------------------'

# Git
$hasGit = Test-Tool 'git'
Show-Check $hasGit 'Git 설치' 'winget install --id Git.Git 실행 후 PowerShell을 새로 연다'

if ($hasGit) {
    $lfs = git config --get filter.lfs.process 2>$null
    Show-Check ([bool]$lfs) 'Git LFS 설정' 'git lfs install 을 실행한다'

    $userName = git config --get user.name 2>$null
    Show-Check ([bool]$userName) 'Git 이름 설정' 'git config --global user.name "내 GitHub 로그인"'

    # 개인 이메일이 화면에 남지 않게 주소는 출력하지 않는다
    $userEmail = git config --get user.email 2>$null
    Show-Check ($userEmail -like '*@users.noreply.github.com') 'Git 이메일이 GitHub noreply 주소' 'GitHub Settings > Emails의 noreply 주소를 git config --global user.email 로 설정한다'
}

# GitHub CLI
$hasGh = Test-Tool 'gh'
Show-Check $hasGh 'GitHub CLI 설치' 'winget install --id GitHub.cli 실행 후 PowerShell을 새로 연다'
if ($hasGh) {
    gh auth status 2>$null | Out-Null
    Show-Check ($LASTEXITCODE -eq 0) 'GitHub 로그인' 'gh auth login 을 실행한다'
}

# Claude Code
Show-Check (Test-Tool 'claude') 'Claude Code 명령' 'Claude Code를 설치한다. 데스크톱 앱만 쓰면 넘어가도 된다'

# Unity (Hub 기본 경로와 Hub에서 바꾼 설치 경로)
$editorRoots = @("$env:ProgramFiles\Unity\Hub\Editor")
$secondary = "$env:APPDATA\UnityHub\secondaryInstallPath.json"
if (Test-Path $secondary) {
    $path = (Get-Content $secondary -Raw -Encoding UTF8 | ConvertFrom-Json)
    if ($path) { $editorRoots += $path }
}
$unity = $editorRoots | Where-Object { Test-Path "$_\$unityVersion\Editor\Unity.exe" }
Show-Check ([bool]$unity) "Unity $unityVersion 설치" "Unity Hub > Installs에서 $unityVersion 이 있는지 직접 확인한다. 없으면 설치한다"

# 브랜치
if ($hasGit) {
    $branch = git -C $repo branch --show-current 2>$null
    Show-Check ([bool]$branch -and $branch -ne 'main') "현재 브랜치: $branch" 'git switch develop 을 실행한다. 작업은 develop에서 시작한다'
}

Write-Host '------------------------'
if ($script:todo -eq 0) {
    Write-Host '모두 정상이다. Unity Hub에서 이 폴더를 열면 된다.' -ForegroundColor Green
} else {
    Write-Host "$($script:todo)개를 해결한 뒤 다시 실행한다." -ForegroundColor Yellow
}
Write-Host ''
