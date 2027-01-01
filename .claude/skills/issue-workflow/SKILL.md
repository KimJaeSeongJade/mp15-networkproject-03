---
name: issue-workflow
description: 개발 작업(기능·버그·개선·리팩토링·에셋 변경)의 GitHub Issue 기준 7단계 진행 방법과 승인 시점. GitHub Issue를 조회·중복 검색·생성·본문 수정·댓글·라벨·Close 하거나 개발 작업의 단계 진행을 판단할 때 사용한다. 이슈 작성 형식은 같은 폴더의 issue-template.md.
disable-model-invocation: false
---

# GitHub Issue 정책 및 개발 작업 흐름

> 작성 형식은 `issue-template.md`(같은 폴더), Git 규칙은 `git-workflow` 스킬, 실행 모드·승인은 `behavior-guidelines.md` 4·5장을 따른다. 저장소·라벨은 `.claude/project-config.md`에 있다.

## 1. 기본 정책
- 할 일은 GitHub Issue로 관리한다. 작업 브랜치와 PR은 Issue의 **Development**에 실제로 연결한다 (5장).
- 진행 상태는 **Issue Status**가 기준이고 프로젝트 보드에는 자동으로 반영된다 (5장). 일정은 보드에서 관리한다. 날짜를 추측해 적지 않는다.
- `gh`로 실제 Issue를 조회한다 (`gh issue view <번호> --json number,title,body,state,labels,assignees`). 접근에 실패하면 내용을 추측하지 않고 멈춘 뒤 알린다.
- 승인 없이 Issue를 생성·수정·닫거나 댓글을 쓰지 않는다. 예외로 5장의 상태 변경과 Development 연결은 ①·② 승인에 포함되고, 병합이 확인된 Issue의 7단계 처리는 다시 묻지 않는다. 도구가 반환한 실제 번호·상태·URL만 보고한다.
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
| 3. 준비 | 승인된 Issue 반영, `In progress`, Issue에 연결된 작업 브랜치 생성 | — |
| 4. 구현·검증 | 확정된 범위만 구현하고 확인 | 범위가 바뀔 때만 |
| 5. 결과 보고 | 완료 조건별 결과, 미검증 항목, 문서 영향 | **② 결과 확인** (커밋·Push·PR 포함) |
| 6. 커밋·Push·PR | `create-pr` 스킬, PR 연결, `In review` | — |
| 7. 마무리 | 사람이 병합한 뒤 완료조건 체크, 결과 댓글, `Done` | 병합은 사람이. 이후 처리는 다시 묻지 않는다 |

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
- Issue Status를 `In progress`로 바꾸고, 최신 `develop`에서 Issue에 연결된 브랜치를 만든다 (`start-issue` 4장).

### 4단계. 구현·검증
- 범위를 벗어나는 일이 생기면 멈추고 이유와 영향을 설명한 뒤 승인받는다. 별도 작업이면 새 Issue로 나눈다.

### 5단계. 결과 보고
- 포함할 파일, 커밋 메시지, PR 제목을 함께 보여 준다. 여기서 승인받으면 `create-pr`에서 다시 묻지 않는다.
- `behavior-guidelines.md` 8장 형식에 완료 조건별 충족 여부와 멀티 검증 여부를 더한다.
- **게임 규칙이나 완성 기준이 바뀌었으면 `docs/spec.md`, 기술 구조가 바뀌었으면 `project-network.md`나 `project-config.md` 갱신을 함께 제안한다** (`documentation-strategy.md` 4장). 승인받으면 같은 PR에 넣는다.
- 사용자가 확인하기 전에는 커밋하지 않는다. 수정 요청이 있으면 4단계로 돌아간다.

### 6단계. 커밋·Push·PR
- 결과는 PR 본문에 적는다. 이 단계에서는 Issue 댓글을 쓰지 않는다.
- PR을 Issue의 Development에 연결한 **뒤** Issue Status를 `In review`로 바꾼다 (`create-pr` 4장). Draft PR이면 `In progress`로 둔다.

### 7단계. 마무리
- PR 생성만으로 Issue를 닫지 않는다. 기본 브랜치가 `main`이라 `develop`에 병합해도 자동으로 닫히지 않는다.
- 사용자가 병합했다고 알리거나 그 작업을 이어서 하면, 작업 브랜치의 PR이 `develop`에 병합됐는지 실제로 확인한다 (`gh pr list --head <브랜치> --state merged --json number,baseRefName,mergedAt`).
- 병합이 확인되면 승인을 다시 묻지 않고 아래 순서로 처리한다.
  1. 검증한 완료조건만 `[x]`로 바꾼다. 본문의 다른 내용은 고치지 않는다.
  2. `issue-template.md` 4장 형식으로 완료조건별 결과와 PR 번호를 댓글로 남긴다. PR 본문을 그대로 옮기지 않는다.
  3. 완료조건을 모두 충족했으면 `gh issue close <번호> --reason completed`로 닫는다. Issue Status는 `Done`이 된다.
  4. Issue와 보드가 모두 `Done`인지 확인한다.
- 충족하지 못했거나 검증하지 못한 완료조건이 있으면 닫지 않는다. 남은 작업을 댓글에 적고 Issue Status를 `In progress`로 되돌린다.

## 5. 상태와 Development 연결

### 5.1 Issue Status
| 작업 단계 | Issue Status |
|---|---|
| 작업 대기 | `Todo` |
| 작업 시작, Draft PR | `In progress` |
| PR 리뷰 대기 | `In review` |
| 병합 및 완료조건 충족 | `Done` (Issue를 닫으면 자동) |

```bash
# 상태 변경: 이름으로 ID를 찾는다. 상태 이름은 위 표와 정확히 같게 쓴다
status=$(gh api graphql -f query='{repository(owner:"KimJaeSeongJade",name:"mp15-networkproject-03"){planningStatuses(first:20){nodes{id name}}}}' --jq '.data.repository.planningStatuses.nodes[]|select(.name=="In progress").id')
gh api graphql -f issue="$(gh issue view 12 --json id --jq .id)" -f status="$status" -f query='mutation($issue:ID!,$status:ID!){setIssueStatus(input:{issueId:$issue,statusId:$status}){issue{status{name}}}}'

# 확인: Issue Status, 연결된 브랜치와 PR
gh api graphql -F n=12 -f query='query($n:Int!){repository(owner:"KimJaeSeongJade",name:"mp15-networkproject-03"){issue(number:$n){state status{name} linkedBranches(first:5){nodes{ref{name}}} closedByPullRequestsReferences(first:5,includeClosedPrs:true){nodes{number state}}}}}' --jq .data.repository.issue

# 확인: 프로젝트 보드
gh project item-list 3 --owner swchoi-dev --limit 200 --format json --jq '.items[]|select(.content.number==12 and .content.type=="Issue")|{id,status}'
```
- 보드는 **이름이 같은 상태만** 따라온다. 보드에는 `Todo`가 없고 `Backlog`·`Ready`가 있으므로 작업 대기 단계는 서로 달라도 그대로 둔다.
- 상태를 바꾼 뒤 몇 초 기다려 보드를 확인한다. 맞으면 보드를 따로 고치지 않는다. 다르면 원인을 확인하고, 그래도 반영되지 않을 때만 `gh project item-edit`으로 보드의 그 항목만 고친다.
- 끝나지 않은 Issue를 보드에서 `Done`으로 옮기지 않는다. 보드 자동화가 Issue를 닫는다.
- 보드는 비공개다. 접근할 수 없으면(`project` 권한이나 초대 없음) Issue Status까지만 처리하고, 보드는 확인하지 못했다고 보고한다.
- Issue Status는 GitHub 미리보기 기능이다. 명령이 실패하면 추측해서 우회하지 말고, 사용자에게 Issue 화면에서 바꿔 달라고 알린다.

### 5.2 Development 연결
- **브랜치:** `gh issue develop`으로 만들면 자동으로 연결된다 (`start-issue` 4장). 이미 있는 브랜치는 다시 만들지 않는다. Issue 화면 오른쪽 **Development**에서 사용자가 연결하게 안내하고, 어려우면 PR을 만들 때 PR로 연결한다.
- **PR:** `develop` 대상 PR은 본문에 `Closes`를 써도 연결되지 않는다. 직접 연결한다.

```bash
gh api graphql -f issue="$(gh issue view 12 --json id --jq .id)" -f pr="$(gh pr view 34 --json id --jq .id)" -f query='mutation($issue:ID!,$pr:ID!){addCloseIssueReferences(input:{issueId:$issue,pullRequestIds:[$pr]}){issue{number}}}'
```
- 연결 여부는 5.1의 확인 명령으로 본다. 제목이나 본문에 `#번호`가 있다는 것만으로 연결됐다고 판단하지 않는다.
- PR을 연결하면 Development에서 브랜치 대신 PR이 보일 수 있다. PR이 연결돼 있으면 정상이므로 브랜치를 다시 연결하지 않는다.
- PR을 연결하면 보드 자동화가 보드만 `In progress`로 바꾼다. 그래서 `In review`는 **연결한 뒤** 설정한다.
