---
name: git-workflow
description: Git 브랜치(main·develop·feature)·커밋 메시지(Conventional Commits v1.0.0)·커밋 단위·Push·PR·병합 정책. 작업 브랜치 생성, 커밋 메시지 작성, Push, PR 제목·본문 작성, develop/main 병합 흐름을 판단할 때 사용한다. 실행 절차는 start-issue·create-pr 스킬.
disable-model-invocation: false
---

# Git 브랜치 및 커밋 정책

> 이 문서는 **정책**만 정의하며 실제 실행 순서는 `start-issue`와 `create-pr` 스킬에서 관리한다.
> 값(저장소, 브랜치, 병합 전략, scope)은 `.claude/project-config.md` "Git / GitHub"이 원본이다. 이 문서와 다르면 그 표를 따른다. 사람용 설명은 `docs/team-workflow.md`에 있다.

## 1. 브랜치 역할
| 브랜치 | 역할 |
| --- | --- |
| `main` | 항상 실행되는 버전. `develop`에서 PR로만 반영 (끝까지 플레이되는 것을 함께 확인했을 때) |
| `develop` | 기능을 모으고 함께 확인하는 기준 브랜치. 작업 브랜치에서 PR로 병합 |
| `feature/<Issue번호>-<이름>`, `fix/<Issue번호>-<이름>` | Issue 단위 작업 브랜치. **최신 `develop`에서 분기** |
| `chore/<이름>`, `docs/<이름>` | Issue 없이 하는 설정·규칙·문서 정리, 담당자의 Main Scene 배치 (`issue-workflow` 2장 예외) |

## 2. 필수 흐름
```text
최신 develop
   └── feature/12-chain-sync
           └── PR (Squash) → develop (함께 실행해 확인)
                       └── PR (Merge commit) → main (확인 완료 후)
```
- 작업 브랜치는 **항상 최신 `develop`** 기준으로 만든다. `main`에서 분기하지 않는다. 작업 브랜치를 `main`에 직접 병합하지 않는다.
- `main`, `develop` 직접 커밋·Push 금지. **PR 병합은 사람이 한다.**
- `develop` → `main` PR은 사용자가 따로 요청할 때만 만든다.
- 병합된 작업 브랜치는 삭제를 원칙으로 하되 Agent가 삭제하려면 승인을 받는다.
- 이미 `develop`이나 `main`에서 파일을 고친 상태라면 되돌리지 말고 `git switch -c <작업 브랜치>`로 변경을 옮길지 묻는다.

## 3. 작업 브랜치명
- 형식: `feature/<실제 Issue 번호>-<영문 소문자 kebab-case>`. 버그 수정은 `fix/`를 쓴다. 예: Issue `#12` → `feature/12-chain-sync`
- Issue 제목을 `gh issue view <번호> --json title`로 조회하여 의미를 보존하는 짧은 영문으로 만든다. 공백·특수문자는 `-`로 정리한다.
- 제목을 조회할 수 없다면 임의로 만들지 말고 확인을 요청한다.
- Issue 작업 브랜치는 `gh issue develop`으로 만들어 Issue에 연결한다 (`start-issue` 4장).
- 기존 브랜치를 임의로 이름 변경하거나 중복 생성하지 않는다.

## 4. 커밋 메시지 (Conventional Commits v1.0.0)
기준: [Conventional Commits v1.0.0](https://www.conventionalcommits.org/ko/v1.0.0/). 아래에서 **명세 규칙**과 **프로젝트 권장 규칙**을 구분한다.

```text
<type>[optional scope][!]: <description>

[optional body]

[optional footer(s)]
```

**명세 규칙**
- 제목은 type, 선택적 `(scope)`, 선택적 `!`, 필수 `: `(콜론+공백), 설명 순서로 쓴다.
- `feat`: 새로운 기능 추가. `fix`: 버그 수정.
- scope는 코드베이스 영역을 나타내는 명사를 괄호로 감싼다. 예: `fix(parser):`
- body는 제목 다음 빈 줄 하나 뒤에 시작한다. footer는 body(또는 제목) 다음 빈 줄 뒤에 `token: value` 또는 `token #value` 형식으로 쓰며, token의 공백은 `-`로 쓴다 (예: `Reviewed-by`).
- Breaking Change는 `:` 바로 앞의 `!` 또는 footer `BREAKING CHANGE: <설명>`으로 표시한다. `BREAKING CHANGE`는 반드시 대문자이며 `BREAKING-CHANGE`와 같은 의미다. `!`를 쓰면 footer는 생략할 수 있다.
- `feat`, `fix` 외의 type도 사용할 수 있다. 명세는 그 밖의 type 목록, 대소문자(BREAKING CHANGE 제외), 설명 언어를 강제하지 않는다.

**프로젝트 권장 규칙** (`feat`·`fix` 외 type은 이 프로젝트의 권장 목록이다)

| type | 용도 |
|---|---|
| `feat` | 새로운 기능 |
| `fix` | 버그 수정 |
| `docs` | 문서 변경 |
| `refactor` | 기능 변경 없는 리팩터링 |
| `perf` | 성능 개선 |
| `test` | 테스트 추가·수정 |
| `build` | 빌드 시스템 및 의존성 (예: 패키지, 빌드 스크립트) |
| `ci` | CI/CD 설정 |
| `chore` | 기타 유지보수 (예: 에디터·프로젝트 설정 동기화) |
| `style` | 코드 동작에 영향 없는 형식 변경 |
| `revert` | 이전 커밋 되돌리기 (footer `Refs: <SHA>`) |

- type은 소문자로 통일한다. 변경 목적이 둘 이상이면 type을 섞지 말고 4.1 기준으로 커밋을 나눈다.
- scope는 선택이다. 프로젝트가 scope 목록을 정했으면(`.claude/project-config.md`) 그 목록을 따른다.
- 설명은 변경 내용을 간결하게 쓴다. **한국어와 영어를 자연스럽게 혼용한다.** 클래스명, 시스템명, 기술 용어는 영어를 유지해도 된다. 끝 마침표 없이, 제목 전체 72자 이내를 권장한다.
- 기존 `[feat]`, `[fix]` 같은 대괄호 형식은 쓰지 않는다.
- body는 필요할 때만 무엇을·왜 바꿨는지 쓴다.
- GitHub Issue 번호는 커밋 제목에 넣지 않고 (PR 제목은 5.1을 따른다) 필요 시 footer에 `Refs #12`로 쓴다. Issue를 닫는 `Closes #12`는 PR 본문에만 쓴다 (5장).
- PR 제목을 그대로 쓰는 병합 커밋 제목(5.1)과 `git revert` 기본 메시지(`Revert "..."`)는 형식 검증 대상에서 제외한다.

예:
```text
feat(chain): 짝 사이 거리 제한 구현
fix(network): Client Spawn 동기화 오류 수정
refactor(player): PlayerController 책임 분리
docs: 점령전 연장 규칙 반영
chore(unity): Unity 프로젝트 초기 설정
feat(account)!: 유저 기록 저장 형식 변경

BREAKING CHANGE: 이전 형식의 기록은 읽을 수 없다
```
footer 예:
```text
fix(capture): 다른 팀이 나간 뒤 게이지가 멈추는 문제 수정

구역을 벗어날 때만 인원을 세어 이탈한 플레이어가 남아 있었다.

Refs #20
```

**형식 검증 (선택)**
- 기본은 Agent가 커밋 전에 이 형식을 확인하는 것이다. 별도 도구를 강제하지 않는다.
- 로컬 검증 도구(`commit-msg` 훅, commitlint 등) 도입은 프로젝트가 결정한다.
- 훅이 실패하면 `--no-verify`로 우회하지 않고 메시지를 고친다.

**공통**
- 관련 파일만 커밋한다. 스택 규칙이 보존을 요구하는 파일(예: Unity `.meta` GUID)을 보존한다.
- 캐시·빌드 산출물·비밀 정보는 커밋하지 않는다.
- `CLAUDE.md`와 `.claude/`의 공용 AI 작업 설정은 팀이 Git으로 공유한다. 개인 설정(`.claude/settings.local.json`, `CLAUDE.local.md`)은 커밋하지 않는다.
- `docs/` 기술문서·다이어그램(Excalidraw 원본 포함)·측정 결과 등 프로젝트 산출물은 일반 파일처럼 커밋한다.

### 4.1 커밋 단위
커밋은 파일·폴더·클래스 단위가 아니라 **논리적으로 완결된 변경 단위**로 만든다. 목표는 커밋 수를 줄이는 것이 아니라 목적과 책임에 맞게 묶는 것이다.

- 같은 목적을 달성하는 연관 변경은 하나의 커밋으로 묶는다. 파일이나 폴더가 다르다는 이유만으로 나누지 않는다.
- 하나의 이슈가 반드시 여러 커밋일 필요는 없다.
- 기능 구현과 해당 기능의 테스트·설정 변경은 함께 커밋할 수 있다.
- 하나의 목적을 가진 대규모 파일 이동은 파일 수와 관계없이 하나의 커밋으로 묶을 수 있다.
- 독립적으로 검토하거나 되돌려야 하는 변경은 별도 **PR**로 분리한다. `develop`에는 PR 하나가 커밋 하나로 합쳐진다.
- 중간 작업 상태를 기록하기 위한 커밋은 만들지 않는다.
- 커밋 수를 줄이려고 서로 무관한 변경을 억지로 합치지 않는다.

**분리 판단:** 커밋을 나누기 전에 다음을 확인한다. 분리할 이유가 명확하지 않으면 하나로 묶는 것이 기본값이다.
- 두 변경이 같은 목적을 달성하는가?
- 하나만 독립적으로 되돌릴 필요가 있는가?
- 분리하면 리뷰가 실질적으로 쉬워지는가?
- 분리된 커밋이 각각 의미 있는 완결 상태인가?
- 단지 파일이나 폴더가 다르다는 이유로 나누고 있지 않은가?

**작업 규모별 권장 커밋 수** (강제 제한이 아니다. 커밋의 독립성과 리뷰 가능성이 개수보다 우선한다.)

| 작업 유형 | 권장 커밋 수 |
|---|---|
| 단순 버그 수정 | 1 |
| 단일 기능 구현 | 1 |
| 여러 클래스가 연관된 기능 구현 | 1~2 |
| 중간 규모 리팩터링 | 1~3 |
| 대규모 기능 또는 구조 변경 | 2~5 |
| 파일 및 폴더 구조 정리 | 일반적으로 1~2 |

**브리핑과 커밋 전 확인**
- 작업 브리핑에 예상 커밋 수와 분리 이유를 간략히 적는다. 작업 중 달라질 수 있으며 강제하지 않는다.
- 파일을 수정할 때마다 커밋 계획을 다시 세우거나 승인을 요청하지 않는다. 커밋·Push 승인 절차는 기존 규칙을 따른다.
- 커밋 전에 stage된 파일과 diff를 확인해 관련 없는 변경이 섞이지 않았는지 검증한다.

## 5. PR 정책
- 작업 PR: `feature/…`·`fix/…`·`chore/…`·`docs/…` → `develop`. PR을 만들 때 대상 브랜치를 `--base develop`으로 명시한다.
- 통합 PR: `develop` → `main` (함께 실행해 본 뒤 별도 요청 시)
- PR 본문에 관련 Issue(아래 기준), 변경사항, 테스트 방법, 완료조건별 검증 결과(확인함/확인 못 함, 멀티 검증 여부), 바뀐 Scene·Prefab 목록, Main Scene 배치 요청(해당 시)을 적는다.
- 관련 Issue: 완료조건을 모두 충족했으면 `Closes #번호`, 일부만 구현했거나 충족하지 못한 완료조건이 있으면 `Refs #번호`를 쓴다.
- `Closes`는 PR이 저장소 **기본 브랜치**에 병합될 때만 Issue를 닫는다. 이 저장소의 기본 브랜치는 `main`이라 `develop` 대상 PR은 Issue에 자동으로 연결되지도, 병합할 때 닫히지도 않는다. 연결은 `issue-workflow` 5.2, 종료는 7단계로 따로 한다.
- Agent는 PR을 병합하지 않는다.

### 5.1 PR 제목
| PR | 형식 | 예 |
| --- | --- | --- |
| Issue 작업(`feature/`, `fix/`) → `develop` | `Merge: #<Issue 번호> <작업 요약>` | `Merge: #83 이메일 로그인 구현` |
| Issue 없는 `chore/`, `docs/` → `develop` | 4장 커밋 형식 | `docs: 점령전 연장 규칙 반영` |
| `develop` → `main` | `Release: 내용` | `Release: 점령전 플레이 버전` |

- `#` 뒤에는 PR 번호가 아니라 작업한 **Issue 번호**를 쓴다. PR 번호는 Squash할 때 GitHub가 끝에 자동으로 붙인다.
- 작업 요약은 한국어로 간결하게 쓴다. 클래스명, 시스템명, 기술 용어는 영어를 유지해도 된다.
- 병합 커밋 제목은 PR 제목과 같게 한다. 병합하는 사람이 병합 창의 제목을 확인하고, 다르면 PR 제목으로 고친다.

### 5.2 병합 방식
- 작업 → `develop`: **Squash and merge**. 기능 하나가 `develop` 기록 한 줄이 된다.
- `develop` → `main`: **Create a merge commit**. Squash하면 두 브랜치의 기록이 갈라져 다음 병합 때 충돌하므로 쓰지 않는다.

## 6. 안전
- 작업 트리의 미커밋 변경을 임의로 삭제·덮어쓰기·stash하지 않는다.
- 강제 Push, `git reset --hard`, `git clean`은 하지 않는다. 승인 없는 브랜치 삭제와 임의 merge 금지. rebase는 쓰지 않는다.
- PR이 `develop`과 충돌하면 승인받고 작업 브랜치에서 `git fetch origin` → `git merge origin/develop`으로 푼다. Scene·Prefab 충돌은 텍스트로 풀지 말고 그 파일을 고친 사람과 함께 정하도록 알린다.
- `develop`과의 차이가 있으면 충돌 위험을 확인하고 사용자에게 보고한다.
- PR 생성만으로 Issue를 닫지 않는다.
