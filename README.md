# High-King

[![GitHub Projects](https://img.shields.io/badge/Projects-프로젝트_보드-2EA44F?style=for-the-badge&logo=github&logoColor=white)](https://github.com/users/swchoi-dev/projects/3)
[![GitHub Issues](https://img.shields.io/badge/Issues-이슈_목록-0969DA?style=for-the-badge&logo=github&logoColor=white)](https://github.com/KimJaeSeongJade/mp15-networkproject-03/issues)
[![Pull Requests](https://img.shields.io/badge/PR-Pull_Requests-8957E5?style=for-the-badge&logo=github&logoColor=white)](https://github.com/KimJaeSeongJade/mp15-networkproject-03/pulls)

2인 1팀 사슬 액션 멀티 플랫포머 **High-King**을 4명이 함께 개발하기 위한 Claude Code 작업 규약·스킬·문서 세트입니다. 저장소에 함께 두고 Pull만 하면 팀원 전원이 같은 브랜치 규칙, 에셋 보호 기준, 스킬을 쓰게 됩니다.

## 팀 전제 및 분담 (4인 기준)
- **네트워크·계정 (최성원):** 로그인·기록 저장, 연결·재접속, 파티 코드·매칭·방 입장, 씬 전환과 로딩 대기, 호스트 이어받기, 판정 진입점, 동기화 계약 관리
- **플레이어·사슬·점령 (노승훈):** 이동, 사슬 연결·물리, 매달린 짝 끌어올리기, 기본 공격, 피격 반응(소유자 측 적용), 점령 게이지·연장전·순위·이탈 판정
- **맵·UI (정승원):** GameMain 맵, 로그인·로비·룸·로딩·점령·관전·결과 UI
- **아이템·룸 (이동휘):** 방망이·폭탄 등 아이템 20종류 이상, 스폰, 플레이어블 룸, 레디, 게임 시작 조건(동기화 스펙은 최성원과 사전 합의)
- **아트:** 각자 맡은 기능의 2D/3D 에셋을 AI 보조로 제작·정리

> `Main` 씬은 담당자만 수정·저장합니다. (`GameMain`·`Login`·`Lobby` 정승원, `Room` 이동휘) 수정 전에는 팀 채팅에 알립니다.

## 하네스 구성
```text
.
├── README.md                    # 저장소 진입점·활용법 (이 문서)
├── CLAUDE.md                    # 매 세션 자동 로드되는 핵심 지침
├── .gitignore / .gitattributes    # Unity 캐시 제외, LF 통일, Git LFS 설정
├── .claude/
│   ├── settings.json            # 위험 명령·직접 편집 제한
│   ├── project-config.md        # 저장소, 브랜치, 기술 스택, 미정 항목, 담당 표
│   ├── rules/                   # 행동 원칙, C# 컨벤션, 네트워크, Unity, 문서 전략
│   ├── skills/                  # start-issue, create-pr, issue-workflow, git-workflow, blender, write-tech-doc
│   └── templates/               # 작업지시서, Agent 설계 문서 템플릿
├── docs/
│   ├── spec.md                  # 게임 규칙 원본
│   ├── team-workflow.md         # 브랜치·Scene 협업 절차
│   └── AI-Harness.md            # 상세 세팅·도구·승인 루프 가이드
└── tools/
    └── check-setup.ps1          # 팀원 PC 준비 상태 확인
```

## 팀원 초기 세팅 (1회)
1. `docs/AI-Harness.md` 2장대로 프로그램을 설치하고 `git lfs install` 및 `gh auth login`을 먼저 실행합니다. (LFS를 먼저 켜야 그림·모델이 제대로 받아집니다)
2. 저장소 Clone 후 `develop` 브랜치로 전환합니다. `main`이 먼저 열리지만 작업은 `develop`에서 시작합니다.
3. Unity `6000.3.9f1`을 설치한 뒤, 저장소 폴더에서 `powershell -ExecutionPolicy Bypass -File tools\check-setup.ps1`을 실행해 PC 준비 상태를 확인합니다. `[필요]`가 나오면 안내대로 고칩니다.
4. `develop`에서 Unity Hub로 이 폴더를 엽니다. 프로젝트를 새로 만들지 않습니다.
5. Firebase SDK는 저장소에 없습니다. Windows 빌드 시험이 끝났다는 안내를 받은 뒤 `docs/team-workflow.md` 3장 "Firebase SDK 설치"를 따라 가져옵니다.
6. `.claude/project-config.md`에서 `미정` 항목과 담당 표를 확인합니다.
7. 개인 메모·로컬 권한은 Git 제외 파일(`CLAUDE.local.md`, `.claude/settings.local.json`)에 둡니다.

## 일상 개발 루프
1. **시작:** `/start-issue <번호>`로 이슈와 `docs/spec.md`의 관련 장, 완성 기준을 읽고 최신 `develop`에서 Issue에 연결된 작업 브랜치를 만듭니다. Issue는 `In progress`가 됩니다.
2. **구현·검증:** 기능은 Prefab 중심으로 만들고 본인 `Test_*.unity` 씬에서 검증합니다. 네트워크 기능은 2인 이상 클라이언트로 확인합니다.
3. **PR:** `/create-pr <번호>`로 보호 대상 파일·`.meta` 누락·테스트 여부를 확인한 뒤 `develop` 대상 PR을 올립니다. Issue는 `In review`가 됩니다. 병합한 뒤 "Issue 12번 병합했어"라고 말하면 완료조건을 확인하고 Issue를 닫습니다.
4. **문서 반영:** 규칙 변경은 `docs/spec.md` 먼저 수정하고, 사람용 기술문서·다이어그램이 필요할 때만 `write-tech-doc` 스킬을 호출합니다.

## 문서·스킬 선택 치트시트
| 목적 | 대상 |
|---|---|
| 게임 규칙, 기능 완성 기준 | `docs/spec.md` |
| 브랜치·Scene·충돌 규칙 | `docs/team-workflow.md` |
| 스택·저장소·미정 상태 | `.claude/project-config.md` |
| 3D 에셋 Export/검증 | `blender` 스킬 |
| 사람용 기술문서·도식 | `write-tech-doc` 스킬 |
