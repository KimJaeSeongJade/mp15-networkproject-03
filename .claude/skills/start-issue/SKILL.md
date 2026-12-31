---
name: start-issue
description: 개발 작업을 시작할 때 GitHub Issue(#번호)를 조회하거나 중복 확인 후 새로 만들고, 기획 확인, 작업 계획, 최신 develop 기반 작업 브랜치 준비까지 수행할 때 사용한다.
argument-hint: "12"
disable-model-invocation: false
---

# GitHub Issue 기반 개발 시작

> `issue-workflow` 스킬의 1~3단계를 실행하고 4단계(구현)로 넘기는 절차다. 이 세션에서 아직 읽지 않았다면 먼저 읽는다.
> 저장소·라벨·브랜치·작업자 매핑은 `.claude/project-config.md`에 있다.

입력: `$ARGUMENTS` (Issue 번호 `12`, `#12`, Issue URL 또는 작업 요청 내용. 비어 있으면 무엇을 할지 묻는다)

## 1. Issue 확인
1. 번호가 있으면 `gh issue view <번호> --json number,title,body,state,labels,assignees,url`로 한 번 조회한다. 실패하면 `gh auth status`를 확인하고 멈춘 뒤 알린다.
2. 번호가 없으면 `gh issue list --state all --search "<키워드>"`로 찾아 후보를 보여 준다.
3. 관련 Issue가 없으면 `issue-template.md`(`.claude/skills/issue-workflow/`)로 초안을 만든다. 배경이나 목적을 모르면 묻는다. 만들기는 3장 승인 뒤에 한다.
4. `issue-workflow` 2장의 예외 작업(설정·문서 정리, 담당자의 Main Scene 배치)이면 Issue 없이 `chore/이름`·`docs/이름` 브랜치로 진행한다.

## 2. 조사 (읽기 전용)
1. 실행 모드(`behavior-guidelines.md` 4장)를 정한다.
2. `docs/spec.md`에서 이 기능과 관련된 장을 읽는다. **미정** 항목에 걸리면 임의로 정하지 않고 계획에 질문으로 적는다. 게임 동작이나 수치가 바뀌지 않는 QUICK 작업만 생략할 수 있다.
3. `docs/spec.md` 7장 "기능 완성 기준"에서 이번 작업에 해당하는 기준을 골라 완료조건으로 옮긴다. 일부만 만드는 작업이면 어디까지인지 적는다. 기준이 없으면 만들지 말고 묻는다.
4. 고칠 코드와 직접 호출 관계, 관련 Prefab을 확인한다.
5. Scene이 필요하면 내 Test Scene 폴더를 정한다 (`unity-guidelines.md` 7.2).
6. `git status`와 현재 브랜치를 확인한다. 커밋하지 않은 변경이 있으면 보존하고 처리 방법을 묻는다.

## 3. 계획과 첫 번째 승인
다음을 짧게 보여 준다. DEEP이면 `behavior-guidelines.md` 5장 형식을 쓴다.
- 무엇을 만들고, 어떤 파일을 바꾸는지
- 완료 조건(완성 기준에서 가져온 것 포함)과 확인 방법 (네트워크 기능이면 몇 명을 띄워 무엇을 볼지)
- 브랜치 이름, 새로 만들거나 고칠 Issue 내용 (승인하면 Issue Status 변경과 브랜치 연결도 함께 한다)
- 질문할 것

계획을 보여 주고 승인을 기다린다. GitHub 쓰기가 없는 QUICK 작업만 기다리지 않는다. 계획만 요청받았으면 여기서 멈춘다.

## 4. 브랜치 준비
**Issue 작업**
1. Issue Status를 `In progress`로 바꾼다 (`issue-workflow` 5.1).
2. 같은 Issue의 브랜치가 이미 있는지 본다 (`gh issue develop --list 12`, `git branch -a --list "*/12-*"`). 있으면 새로 만들지 않고 이어서 쓸지 묻는다. 연결은 `issue-workflow` 5.2를 따른다.
3. 없으면 Issue에 연결된 브랜치를 만든다. GitHub의 최신 `develop`에서 만들어지고 원격에도 바로 생긴다.
   ```bash
   gh issue develop 12 --base develop --name feature/12-chain-sync --checkout
   ```
4. 브랜치가 연결됐는지, Issue와 보드가 `In progress`인지 확인한다 (`issue-workflow` 5.1).

**Issue 없는 정리 작업**
```bash
git fetch origin
git switch develop
git pull --ff-only origin develop
git switch -c docs/rule-update
```
- 버그 수정이면 `fix/`, Issue 없는 정리 작업이면 `chore/`·`docs/`를 쓴다.
- 커밋하지 않은 변경은 보존한다. 브랜치를 바꿀 수 없다고 나오면 강제로 바꾸거나 stash하지 말고 알린다.
- `develop`이 없거나 `pull`이 실패하면 멈추고 상태를 알린다. 임의로 merge·rebase하지 않는다.
- Unity Editor가 열려 있으면 브랜치를 바꾸기 전에 Scene을 저장하라고 알린다.

## 5. 구현으로 전환
확정된 범위에서 구현한다. 이후는 `issue-workflow` 4~7단계와 `create-pr` 스킬을 따른다.
