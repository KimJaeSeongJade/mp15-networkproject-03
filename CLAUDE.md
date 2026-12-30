<!--
팀 공용 CLAUDE.md (Git으로 공유). 사용 안내: docs/AI-Harness.md
- 자주 바뀌거나 특정 작업에서만 필요한 값은 `.claude/project-config.md`에 둔다.
- 이 문서는 매 세션 로드되므로 짧게 유지한다. 개인 지시는 `CLAUDE.local.md`(Git 제외)에 둔다.
-->

# High-King — Claude Code 프로젝트 공통 지침

## 프로젝트
- 2인 1팀이 사슬로 묶여 오르며 다른 팀과 경쟁하는 Unity 3인칭 멀티 플랫포머. 최대 4팀(8명), 최소 2팀. 사이버펑크 톤.
- 메인 모드는 **점령전**이다. 경주 모드와 캐릭터 고유 스킬은 보류다. 요청 없이 만들지 않는다.
- 4명이 만드는 포트폴리오용 게임이다. 네트워크를 배우면서 만들기 때문에, 구현을 설명할 때 네트워크 개념은 한두 줄로 풀어 쓴다.
- 게임 규칙의 원본은 `docs/spec.md`다. Unity 버전·네트워크 스택은 `.claude/project-config.md`에 있다. 아직 정하지 않은 값은 "미정"으로 표시한다. **미정 값은 추측해서 확정하지 않고 묻는다.**
- 요청 범위의 최소 변경, 가독성, 기존 구조와의 일관성을 우선하며 과한 추상화는 피한다. 기존 코드·Scene·Prefab·`.meta`·GUID를 보존한다.

## 지침 위치 (로딩 방식)
매 세션 기본으로 읽는 지침은 이 문서와 `.claude/rules/behavior-guidelines.md` 두 개다. 나머지는 해당 작업에서만 로드한다.

| 상황 | 지침 | 로딩 |
|---|---|---|
| 기능 구현·수정 | `docs/spec.md`의 관련 장 | 구현 전에 직접 읽는다 |
| C# 파일 작업 | `.claude/rules/coding-conventions.md` | `**/*.cs` 파일을 읽을 때 자동. 새 파일을 만들기 전에는 직접 읽는다 |
| 네트워크·룸·사슬·아이템·점령 코드 | `.claude/rules/project-network.md` | `Assets/**/*.cs` 파일을 읽을 때 자동. 새 파일을 만들기 전에는 직접 읽는다 |
| Unity 에셋·Scene·Prefab 작업 | `.claude/rules/unity-guidelines.md` | `Assets/**` 등 파일을 읽을 때 자동. **Unity MCP·Editor 도구로 조작하기 전에는 직접 읽는다** (`paths`는 파일 읽기에만 반응) |
| Issue 검색·생성·수정, 개발 작업 단계 | `issue-workflow` 스킬 | 해당 작업 시 |
| 브랜치·커밋·Push·PR 규칙 | `git-workflow` 스킬 | 해당 작업 시 |
| Issue로 작업 시작 | `start-issue` 스킬 | `/start-issue 12` 또는 자동 선택 |
| 커밋·PR 생성 | `create-pr` 스킬 | `/create-pr 12` 또는 자동 선택 |
| Blender 3D 에셋 | `blender` 스킬 | 해당 작업 시 |
| 사람용 기술 문서·다이어그램 | `write-tech-doc` 스킬 | **사용자가 요청할 때만** |
| 프로젝트 고유값 | `.claude/project-config.md` | 위 스킬·규칙이 필요할 때 직접 읽는다 |
| 작업지시서 작성 | `.claude/templates/task-instruction.md` | 요청 시 |
| Agent용 설계 문서(`docs/agent/`), 문서 영향 판단 | `.claude/rules/documentation-strategy.md` | `docs/agent/**`를 읽을 때 자동, 그 외에는 직접 읽는다 |

- 한 세션에서 이미 읽은 스킬·설정은 다시 읽지 않는다. `docs/`는 작업과 관련된 장만 읽는다.
- 공통 규칙 파일이 아니라 이 문서, `.claude/project-config.md`, `.claude/rules/project-*.md`에 프로젝트 고유 규칙을 둔다.

## 필수 안전 규칙 (스킬 미로드 시에도 적용)
- **브랜치:** `main`·`develop`에 직접 커밋·Push하지 않는다. 최신 `develop`에서 만든다. 기능은 `feature/<Issue번호>-<영문-kebab>`, 버그 수정은 `fix/<Issue번호>-<영문-kebab>`, Issue 없는 설정·Main Scene 배치는 `chore/<영문-kebab>`, 문서 정리는 `docs/<영문-kebab>`이다. PR 대상은 `develop`이다. PR 병합은 사람이 한다.
- **Scene:** `Assets/_Project/Scenes/Main/`(GameMain 포함)과 다른 팀원의 Scene은 **수정·저장하지 않는다.** 기능은 Prefab과 내 개인 Scene에서 만든다. Main Scene 배치는 담당자가 Unity Editor에서 직접 한다 (`unity-guidelines.md` 7장).
- **Unity YAML:** `.unity`·`.prefab`·`.meta`를 텍스트로 편집하지 않는다. 셸 명령(`sed` 등)으로 우회하지도 않는다.
- **커밋:** `type(scope): 설명` (예: `feat(chain): 사슬 길이 제한 추가`). `[feat]` 형식은 쓰지 않는다.
- **PR 제목:** Issue 작업은 `Merge: #<Issue번호> <한국어 작업 요약>`이다 (예: `Merge: #83 이메일 로그인 구현`). Issue가 없으면 번호만 뺀다. 병합 커밋 제목도 PR 제목과 같게 한다. 나머지 PR 제목과 `Closes`·`Refs` 기준은 `git-workflow` 스킬 5장을 따른다.
- **Issue:** 개발 작업은 GitHub Issue 기준으로 한다. 새로 만들기 전에 중복을 검색한다. 조회하지 않은 Issue 번호·상태·URL을 만들지 않는다. 시작하면 `In progress`, PR을 올리면 `In review`, 병합과 완료조건을 확인하면 `Done`으로 관리하고 브랜치와 PR을 Issue의 Development에 연결한다 (`issue-workflow` 스킬 5장).
- **승인:** 계획 확인 한 번, 결과 확인 후 커밋·Push·PR 한 번이 기본이다 (`behavior-guidelines.md` 5장).
- **문서:** 일정과 마감을 적지 않는다. 일정은 GitHub Issue와 프로젝트 보드에서 관리한다. 작업 일지·결과 보고서·일회성 요약 Markdown을 만들지 않는다. 결과는 최종 응답으로 보고한다.
- **AI 생성 UI/아트:** 라이선스·해상도·피벗을 확인한 뒤 반영한다. 직접 만들거나 AI로 생성한 것은 `Assets/_Project/`, 외부에서 받은 것은 `Assets/Imports/`에 둔다.
- 키·토큰·비밀번호와 개인 설정(`.claude/settings.local.json`, `CLAUDE.local.md`)을 커밋하지 않는다. 이 저장소는 **공개**다.

## 프로젝트 고유 제약
- 팀 배정, 레디, 점령 게이지, 승패는 **판정 담당(호스트 등 기기 한 곳)**에서만 계산한다. 나머지는 결과를 받아 표시한다.
- 사슬은 룸에 들어갈 때부터 연결된다. 게임 중에 끊어지지 않는다.
- 호스트가 나가도 다른 사람이 이어받아 경기를 계속한다. 방식은 Distributed Authority로 정했고, 작은 시험을 통과한 뒤 큰 구조를 만든다 (`project-network.md` 2장).
- **DEEP 모드 대상** (승인 후 구현): 세션·호스트 이어받기, 사슬 동기화, 점령 판정, 씬 전환 흐름, 유저 기록 저장 구조.
- 구현과 설계가 다를 수 있으므로 코드와 `docs/spec.md`를 확인한 뒤 변경한다.
