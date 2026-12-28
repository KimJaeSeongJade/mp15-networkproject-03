---
name: issue-workflow
description: 개발 작업(기능·버그·개선·리팩토링·에셋 변경)의 GitHub Issue 기준 7단계 진행 방법과 승인 시점. GitHub Issue를 조회·중복 검색·생성·본문 수정·댓글·라벨·Close 하거나 개발 작업의 단계 진행을 판단할 때 사용한다. 이슈 작성 형식은 같은 폴더의 issue-template.md.
disable-model-invocation: false
---

# GitHub Issue 정책 및 개발 작업 흐름

> 작성 형식은 `issue-template.md`(같은 폴더), Git 규칙은 `git-workflow` 스킬, 실행 모드·승인은 `behavior-guidelines.md` 4·5장을 따른다. 저장소·라벨은 `.claude/project-config.md`에 있다.

## 1. 기본 정책
- 할 일은 GitHub Issue로 관리한다. 브랜치(`feature/12-chain-sync`)와 PR 본문(`Closes #12`)으로 연결한다.
- 일정과 진행 상태는 Issue를 올린 GitHub 프로젝트 보드에서 관리한다. 날짜를 추측해 적지 않는다.
- `gh`로 실제 Issue를 조회한다 (`gh issue view <번호> --json number,title,body,state,labels,assignees`). 접근에 실패하면 내용을 추측하지 않고 멈춘 뒤 알린다.
- 승인 없이 Issue를 생성·수정·닫거나 댓글을 쓰지 않는다. 도구가 반환한 실제 번호·상태·URL만 보고한다.
- 이미 조회한 Issue는 쓰기 직후 확인할 때를 빼고 다시 조회하지 않는다.

## 2. 적용 범위
- **적용:** 기능 구현, 버그 수정, 리팩토링, 에셋 변경.
- **예외 (Issue 없이 가능):** 코드 설명, 읽기 전용 검토, 질문, 오타 수정, 규칙·설정·문서 정리, 담당자의 Main Scene 배치. 파일이 바뀌면 `chore/이름` 또는 `docs/이름` 브랜치와 PR은 그대로 쓴다.
- 애매하면 묻는다.

## 3. 흐름과 승인
| 단계 | 할 일 | 승인 |
|---|---|---|
| 1. Issue 확인 | 조회 또는 중복 검색, 없으면 초안 | — |
| 2. 계획 | 범위, 파일, 확인 방법, 브랜치, Issue 변경 내용 | **① 계획 승인** (Issue 생성·수정 포함) |
| 3. 준비 | 승인된 Issue 반영, 작업 브랜치 생성 | — |
| 4. 구현·검증 | 확정된 범위만 구현하고 확인 | 범위가 바뀔 때만 |
| 5. 결과 보고 | 완료 조건별 결과, 미검증 항목, 문서 영향 | **② 결과 확인** (커밋·Push·PR 포함) |
| 6. 커밋·Push·PR | `create-pr` 스킬 | — |
| 7. 마무리 | 팀원 확인 후 사람이 병합, Issue 닫힘 확인 | 사람이 병합 |

- 승인은 **두 번**이 기본이다. 승인받은 범위 안에서 단계마다 다시 묻지 않는다.
- QUICK 작업은 ①에서 기다리지 않고 진행할 수 있다. **②는 항상 받는다.**
- 패키지 추가, `ProjectSettings/` 변경처럼 항상 승인이 필요한 일은 계획에 없었다면 따로 받는다. Main Scene과 다른 팀원 Scene은 승인받아도 수정하지 않는다 (`behavior-guidelines.md` 5장).

## 4. 단계별 주의

### 1단계. Issue 확인
- 번호가 없으면 열린·닫힌 Issue를 모두 검색한다 (`gh issue list --state all --search "<키워드> in:title,body" --json number,title,state`). 중복 Issue를 만들지 않는다.
- 배경이나 목적을 확인할 수 없으면 묻는다. 추측으로 채우지 않는다.

### 2단계. 계획
- 하나의 Issue는 혼자 확인할 수 있는 기능 하나 크기로 잡는다. 크면 나누자고 제안한다.
- `docs/spec.md`의 **미정** 항목이 필요하면 질문으로 적는다.

### 3단계. 준비
- 승인된 내용만 반영한다 (`gh issue create --title … --body-file … --label …`, `gh issue edit`). 실제 번호를 보고한다.
- 최신 `develop`에서 브랜치를 만든다 (`start-issue` 4장).

### 4단계. 구현·검증
- 범위를 벗어나는 일이 생기면 멈추고 이유와 영향을 설명한 뒤 승인받는다. 별도 작업이면 새 Issue로 나눈다.

### 5단계. 결과 보고
- 포함할 파일, 커밋 메시지, PR 제목을 함께 보여 준다. 여기서 승인받으면 `create-pr`에서 다시 묻지 않는다.
- `behavior-guidelines.md` 8장 형식에 완료 조건별 충족 여부와 멀티 검증 여부를 더한다.
- **게임 규칙이나 완성 기준이 바뀌었으면 `docs/spec.md`, 기술 구조가 바뀌었으면 `project-network.md`나 `project-config.md` 갱신을 함께 제안한다** (`documentation-strategy.md` 4장). 승인받으면 같은 PR에 넣는다.
- 사용자가 확인하기 전에는 커밋하지 않는다. 수정 요청이 있으면 4단계로 돌아간다.

### 6단계. 커밋·Push·PR
- 결과는 PR 본문에 적는다. 같은 내용을 Issue 댓글로 다시 쓰지 않는다.

### 7단계. 마무리
- PR 생성만으로 Issue를 닫지 않는다. 기본 브랜치가 `main`이라 `develop`에 병합해도 자동으로 닫히지 않는다.
- 사용자가 "Issue 12번 병합했어"라고 하면 그 Issue의 작업 브랜치(`feature/12-…`)로 만든 PR을 찾아 병합을 실제로 확인하고(`gh pr list --head <브랜치> --state merged`), 완료조건이 모두 끝났는지 본 뒤, 승인받아 `gh issue close <번호> --reason completed`로 닫는다.
