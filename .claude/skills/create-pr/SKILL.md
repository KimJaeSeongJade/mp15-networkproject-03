---
name: create-pr
description: 작업 브랜치의 변경사항을 검증하고 Conventional Commits 형식으로 커밋한 뒤 GitHub Issue와 연결된 develop 대상 Pull Request를 만들 때 사용한다.
argument-hint: "12"
disable-model-invocation: false
---

# 작업 PR 생성

> 브랜치명·커밋 메시지·커밋 단위·PR 형식은 `git-workflow` 스킬(`.claude/skills/git-workflow/SKILL.md`)이 원본이다. 이 세션에서 아직 읽지 않았다면 먼저 읽는다.

## 1. 사전 확인
1. 현재 브랜치가 `feature/<Issue번호>-이름`, `fix/<Issue번호>-이름`, `chore/이름`, `docs/이름` 중 하나인지 확인한다. `main`이나 `develop`이면 멈추고 작업 브랜치를 만들지 묻는다. (`develop` → `main` 통합 PR 요청이면 5장으로 간다)
2. `git status`와 diff로 변경 파일을 확인한다.
3. **보호 대상이 섞였는지 확인한다.** 있으면 되돌리지 말고 보고하고, 확인 전에는 stage하지 않는다.
   - `Assets/_Project/Scenes/Main/` 변경 (담당자가 직접 고친 경우만 허용)
   - 다른 팀원의 Scene 폴더, `Assets/Imports/`
   - 의도하지 않은 `ProjectSettings/`·`Packages/`·`.asset` 변경 (Unity가 자동으로 바꾼 것, `unity-guidelines.md` 5장). 새 네트워크 Prefab 때문에 바뀐 Network Prefabs 목록은 함께 넣는다
   - 새 에셋에 `.meta`가 빠졌거나 `.meta`만 남은 파일. `.meta`를 직접 만들지 말고, 사용자에게 Unity Editor를 한 번 클릭해 새로고침해 달라고 한 뒤 다시 확인한다
   - 키·토큰·비밀번호 (이 저장소는 공개다)
4. Issue 완료 조건을 확인한다. 이 세션에서 이미 조회했다면 다시 조회하지 않는다.
5. 검증은 `behavior-guidelines.md` 7장 기준으로 한다. 이미 한 검증은 재사용하고 못 한 검증은 미실행으로 적는다.

## 2. 승인 (한 번에)
`issue-workflow` 5단계에서 아래 목록까지 보여 주고 이미 승인받았고 그 뒤 바뀐 것이 없으면 다시 묻지 않는다.

사용자가 `/create-pr`을 직접 실행했거나 커밋·PR을 요청했으면, 다음을 보여 주고 **한 번** 확인받은 뒤 커밋·Push·PR을 이어서 한다. 단계마다 다시 묻지 않는다.
- 포함할 파일, 커밋 메시지, PR 제목, 검증하지 못한 항목

1장에서 문제가 나왔거나 승인받은 내용과 달라지면 멈추고 다시 묻는다.

## 3. 커밋·Push
- 관련 파일만 이름을 지정해 stage한다. `git add .`와 `git add -A`를 쓰지 않는다.
- stage된 파일을 확인한 뒤 커밋한다. 훅이 실패하면 우회하지 않고 원인을 고친다.
- `git push -u origin <작업 브랜치>`

## 4. PR
1. `gh pr list --head <작업 브랜치> --state open --json number,url`로 이 브랜치의 열린 PR을 확인한다. 있으면 새로 만들지 않는다. 3장의 Push로 이미 반영됐으므로, 검증 결과가 달라졌으면 `gh pr edit <번호> --body-file <임시 파일>`로 본문을 고치고 4번으로 간다 (이미 연결됐으면 상태만 확인한다). 제목이 규칙과 다르면 `--title`로 함께 고친다.
2. 제목은 `git-workflow` 5.1, 본문은 5장에 맞춰 쓴다. Issue 작업이면 제목은 `Merge: #<Issue 번호> <한국어 작업 요약>`, Issue가 없으면 `Merge: <한국어 작업 요약>`이다. 본문의 `Closes`와 `Refs`는 완료조건 결과로 정한다. **완료조건마다 "확인함" 또는 "확인 못 함(이유)"을 적는다.** Main Scene에 배치할 것이 있으면 `unity-guidelines.md` 7.4 형식의 "배치 요청"을 넣는다.
3. `gh pr create --base develop --title "<제목>" --body-file <임시 파일>`로 만든다. 임시 파일은 저장소 밖에 둔다.
4. Issue 작업이면 이어서 처리한다 (명령은 `issue-workflow` 5장). ② 승인에 포함되므로 다시 묻지 않는다.
   1. PR의 대상이 `develop`인지 확인한다.
   2. PR을 Issue의 Development에 연결하고, 실제로 연결됐는지 확인한다.
   3. Draft가 아니면 Issue Status를 `In review`로 바꾼다. Draft면 `In progress`로 둔다.
   4. 보드도 같은 상태인지 확인한다.
5. 실제 PR URL을 보고하고, 팀원 1명에게 확인을 부탁하라고 안내한다. 네트워크 동작이 바뀌는 PR이면 `project-network.md` 7장에 따라 확인할 사람을 알려 준다. PR을 병합하지 않는다. 병합은 사람이 **Create a merge commit**으로 하고, 병합 창의 제목을 PR 제목과 같게 고치라고 안내한다. 병합한 뒤 "Issue 12번 병합했어"라고 말하면 완료조건 체크부터 Issue 종료까지 처리하겠다고 안내한다 (`issue-workflow` 7단계).

## 5. 통합 PR (`develop` → `main`)
사용자가 따로 요청할 때만 한다. 1~4장 대신 다음만 한다.
1. `git fetch origin` 후 `git log --oneline origin/main..origin/develop`으로 들어갈 내용을 정리해 보여 주고 승인받는다.
2. `gh pr create --base main --head develop --title "Release: <내용>" --body-file <임시 파일>`
3. 병합은 사람이 **Create a merge commit**으로 하고, 병합 뒤 `develop` 브랜치를 지우지 말라고 안내한다.
