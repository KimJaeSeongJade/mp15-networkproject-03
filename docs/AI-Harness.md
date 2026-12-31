# AI Harness (Claude Code) 사용 가이드

High-King 팀 공용 Claude Code 설정이다. 저장소에 들어 있어서 Pull만 하면 네 명이 같은 규칙과 Skill을 쓴다.
브랜치와 Scene을 어떻게 쓰는지는 `docs/team-workflow.md`에 있다.

## 1. 구성
```text
CLAUDE.md                        # 매번 자동으로 읽는 프로젝트 공통 지침
.claude/
├── settings.json                # 실제로 막는 설정 (강제 Push, Scene 텍스트 편집 등)
├── project-config.md            # 프로젝트 고유값 (저장소·브랜치·기술 스택·폴더·담당)
├── rules/                       # behavior-guidelines(항상), project-network, coding-conventions, unity-guidelines, documentation-strategy
├── skills/                      # 아래 Skills 목록
└── templates/                   # task-instruction, agent-design-doc
docs/
├── spec.md                      # 게임 규칙 원본
├── team-workflow.md             # 브랜치·Scene 작업 방법
└── AI-Harness.md                # 이 문서
```

| Skill | 용도 | 호출 |
|---|---|---|
| `start-issue` | Issue 확인 → 계획 → 작업 브랜치 준비 | `/start-issue 12` |
| `create-pr` | 확인 → 커밋 → Push → PR 생성 | `/create-pr 12` |
| `issue-workflow` | 작업 단계와 승인 시점, Issue 작성 형식 | 자동 선택 |
| `git-workflow` | 브랜치·커밋·PR 규칙 | 자동 선택 |
| `blender` | Unity용 3D 에셋 제작·Export·Import 확인 | `/blender` 또는 자동 선택 |
| `write-tech-doc` | 기술 문서·다이어그램 작성 | 요청할 때만 |

## 2. 팀원 처음 설정 (각자 한 번)
1. GitHub 초대를 수락한다.
2. Git, GitHub CLI, GitHub Desktop, Claude Code, Unity `6000.3.9f1`을 설치한다. Git LFS는 Git for Windows에 들어 있다. 설치한 뒤에는 PowerShell을 새로 연다.
   ```powershell
   winget install --id Git.Git
   winget install --id GitHub.cli
   ```
3. 아래를 순서대로 실행한다. LFS를 먼저 켜야 그림·모델이 제대로 받아진다. 이메일은 GitHub **Settings → Emails**에 보이는 `...@users.noreply.github.com` 주소를 쓴다. 공개 저장소라 개인 이메일을 쓰면 커밋 기록에 남는다.
   ```powershell
   git lfs install
   git config --global user.name "내 GitHub 로그인"
   git config --global user.email "내 noreply 주소"
   gh auth login
   ```
4. 저장소를 Clone하고 `develop`으로 이동한다. 기본 브랜치가 `main`이라 Clone한 직후에는 `main`이 열린다. `main`은 가끔만 합쳐서 옛날 버전일 수 있으므로, 작업하기 전에 현재 브랜치 이름이 `develop`인지 확인한다.
   - GitHub Desktop: **File → Clone repository**에서 저장소를 고른 뒤, **Current Branch**에서 `develop`을 고른다.
   - 명령어:
   ```powershell
   git clone https://github.com/KimJaeSeongJade/mp15-networkproject-03.git
   cd mp15-networkproject-03
   git switch develop
   ```
5. 저장소 폴더에서 준비가 끝났는지 확인한다. 확인만 하고 아무것도 바꾸지 않는다. `[필요]`가 나오면 안내대로 고치고 다시 실행한다.
   ```powershell
   powershell -ExecutionPolicy Bypass -File tools\check-setup.ps1
   ```
6. 팀장(정승원)에게 Unity Cloud의 HighKing 프로젝트 초대를 받고, Unity Hub에 초대받은 계정으로 로그인한다.
7. `develop`으로 옮긴 뒤 Unity Hub → Add → Add project from disk로 이 폴더를 연다. 프로젝트를 새로 만들지 않는다. 처음 열 때는 패키지를 받느라 몇 분 걸린다.
8. 같은 폴더에서 `claude`를 실행하고, 폴더를 신뢰하는지 물으면 확인한 뒤 허용한다.
9. `.claude/project-config.md` 매핑 표에 내 GitHub 로그인이 있는지 본다. "미정"이면 팀장에게 알려 준다.

Firebase SDK는 저장소에 없다. Windows 빌드 시험이 끝났다는 안내를 받은 뒤 `docs/team-workflow.md` 3장 "Firebase SDK 설치"대로 각자 가져온다.

그림이 깨져 보이면 `git lfs install` 후 `git lfs pull`을 실행한다.

설정이 바뀌면 `develop`을 Pull하고 Claude Code를 다시 시작한다.

## 3. 공용 설정과 개인 설정
| 구분 | 파일 | Git |
|---|---|---|
| 공용 | `CLAUDE.md`, `.claude/settings.json`, `.claude/project-config.md`, `.claude/rules`, `.claude/skills`, `.claude/templates`, `docs/` | 커밋 |
| 개인 | `CLAUDE.local.md`, `.claude/settings.local.json`, `~/.claude/`, MCP 사용자 등록, `gh` 인증 | 커밋하지 않음 |

- 이 저장소는 공개다. 인증 토큰·API 키는 어떤 파일에도 쓰지 않는다. Firebase 앱 설정 파일(`Assets/google-services.json`)은 예외로 올린다. 서비스 계정 키는 올리지 않는다.
- MCP는 개인 범위로 등록한다 (`claude mcp add --scope user ...` 또는 기본 local 범위). 프로젝트 `.mcp.json`은 팀 합의 없이 만들지 않는다.
- `settings.json`은 AI가 흔히 쓰는 명령과 파일 편집을 막는 안전장치다. 모든 우회를 막지는 못하므로 GitHub 브랜치 보호를 함께 켠다. Unity MCP로 Scene을 저장하는 동작은 막지 못한다.

## 4. 외부 도구 및 MCP
모두 선택 사항이며 각자 설치·인증한다. Claude Code는 현재 세션에서 사용 가능한 도구만 쓴다.

| 도구 | 용도 | 설정 |
|---|---|---|
| GitHub CLI (`gh`) | Issue·PR 조회·생성 (**필수**) | 설치 후 `gh auth login`, 확인 `gh auth status` |
| Unity MCP | Unity Editor 조회·조작 | Unity 공식 문서의 연동 방법을 따른다 |
| Blender | 3D 에셋 작업 | Blender 설치. CLI 기본 경로: Windows `C:\Program Files\Blender Foundation\Blender <버전>\blender.exe`, macOS `/Applications/Blender.app/Contents/MacOS/Blender` |
| Blender MCP | 실행 중인 Blender를 대화형으로 조작 | 사용할 Blender MCP의 공식 안내(Add-on 설치, `claude mcp add --scope user ...`)를 따른다. 외부 에셋 다운로드·AI 생성 기능은 승인 후에만 사용 |
| Node.js 18+ / Chrome·Edge | `write-tech-doc` 다이어그램 렌더링 (`diagram-render.mjs`) | 설치만 하면 된다 |
| Draw.io Desktop | 다이어그램 Export | Windows `winget install --id JGraph.Draw --exact --scope user`, macOS `brew install --cask drawio`. 실행 파일: Windows `%LOCALAPPDATA%\Programs\draw.io\draw.io.exe`, macOS `/Applications/draw.io.app/Contents/MacOS/draw.io` |
| Excalidraw CLI (선택) | 다이어그램 초안 | `npm install -g @excalidraw/cli`. MCP를 쓰면 외부 업로드 도구 `export_to_excalidraw`를 개인 설정 `permissions.deny`에 추가 |

## 5. AI에게 일을 맡기는 순서
1. `/start-issue 12` 또는 "점령 게이지 만들어줘"라고 말한다.
2. AI가 `docs/spec.md`의 규칙과 완성 기준을 읽고, 완료조건이 든 계획을 보여 준다. 맞으면 승인한다. **(첫 번째 확인)**
3. AI가 구현하면 내 Test Scene에서 직접 실행해 본다. 네트워크 기능은 두 명 이상을 띄운다.
4. `/create-pr 12`를 실행한다. 포함될 파일을 보고 승인하면 커밋·Push·PR까지 한 번에 한다. **(두 번째 확인)**
5. 팀원이 확인하고 병합한다. AI는 병합하지 않는다. 고쳐 달라는 의견을 받으면 같은 브랜치에서 고치고 `/create-pr 12`를 다시 실행한다. 기존 PR에 이어서 올라간다.
6. 병합한 뒤 "Issue 12번 병합했어"라고 말하면 AI가 병합을 확인하고, 완료조건 체크와 결과 댓글, Issue 종료까지 다시 묻지 않고 처리한다. 확인하지 못한 완료조건이 있으면 닫지 않는다.

명령을 실행해도 되는지 묻는 권한 창은 이 두 번의 확인과 별개로 뜰 수 있다.

이해하지 못한 코드는 합치지 않는다. "이 코드가 호스트와 클라이언트에서 각각 어떻게 실행되는지 설명해줘"라고 물어본다.

## 6. AI UI·아트 및 Blender Skill 사용
- UI/2D/3D 에셋을 AI로 생성할 때는 출처·라이선스·`Assets/_Project/` 배치 규칙을 지키고, 원본은 덮어쓰지 않는다.
- 아래는 Blender 작업 예시이다.
- 예: "`ArtSource/Props/Crate.blend`의 Crate를 Unity용 FBX로 Export해줘", "/blender 캐릭터 Pivot을 발밑으로 맞춰줘"
- 원본 파일은 덮어쓰지 않고, 파괴적 작업(Modifier·Transform 적용, 병합·분리 저장, Decimate 등)은 확인 후 실행한다.
- Export 후 치수·축·Scale·Unity Import 결과를 검증 항목으로 보고한다.

## 7. 공용 설정 변경
- `CLAUDE.md`, `.claude/**`, `docs/**`는 `chore/이름` 또는 `docs/이름` 브랜치에서 고치고 PR로 합친다. Issue는 없어도 된다.
- 프로젝트 고유값은 `.claude/project-config.md`나 `CLAUDE.md`, `.claude/rules/project-*.md`에 쓴다.
- 개인 취향은 개인 파일(3장)에 둔다.
