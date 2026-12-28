---
paths:
  - "Assets/**"
  - "ProjectSettings/**"
  - "Packages/**"
---

# Unity 프로젝트 개발 지침

> Unity 버전·대상 플랫폼·콘텐츠 루트·폴더 구조·작업자 매핑은 `.claude/project-config.md`에 정의한다.
> Unity MCP·Editor 도구로 Scene/Prefab/에셋을 조작하기 전에는 이 문서를 직접 읽는다 (`paths` 조건은 파일 읽기에만 반응한다).

## 1. 개발 환경
- 프로젝트에 지정된 Unity 버전을 기준으로 한다. 승인 없이 Editor나 패키지를 업그레이드하지 않는다.
- 대상 플랫폼은 `.claude/project-config.md` "기술 스택"을 따른다. 한 화면에 최대 8명이 보이는 상황의 성능을 고려한다.
- Unity 공식 연동 도구(MCP 등)는 현재 세션에서 실제 사용 가능한 기능을 확인한 뒤 사용한다.
- Scene이나 에셋을 수정하기 전에 연동 도구로 확인할 수 있는 실제 프로젝트 상태를 조사한다.

## 2. 프로젝트 폴더
- 새 콘텐츠는 `Assets/_Project/` 아래에 둔다. 폴더 구조는 `.claude/project-config.md` "Unity"가 원본이다.
- 외부 에셋은 `Assets/ThirdParty/`에 두고 수정하지 않는다. 고쳐야 하면 `_Project`에 Prefab Variant나 사본을 만든다.
- 기존 폴더 구조를 따르며 중복 폴더를 만들지 않는다.

## 3. Scene 및 에셋 보호
- `.meta` 파일과 GUID 참조를 보존한다. 에셋을 임의로 재생성하지 않는다. 파일을 옮기거나 이름을 바꿀 때는 Unity Editor에서 한다.
- `.unity`·`.prefab`·`.meta`는 텍스트로 편집하지 않는다. Unity MCP·Editor 도구가 없으면 사용자가 Editor에서 할 순서를 알려 준다.
- Scene/Prefab 전체를 불필요하게 재작성하지 않는다. Component 또는 필드 변경 전에 직렬화 참조를 확인한다.
- ScriptableObject 에셋의 직렬화 필드명·타입을 바꾸면 기존 에셋 값이 유실될 수 있으므로 사전 승인 대상(데이터 계약)으로 다룬다.
- 명시적 승인 없이 Assembly Definition 파일이나 신규 패키지를 추가하지 않는다.
- Input System 및 렌더 파이프라인은 프로젝트의 현재 설정을 확인하고 따른다.

## 4. 3D 에셋 및 성능
- 1 Unit = 1 m를 기준으로 한다. 모델 제작·Export는 `blender` 스킬을 따른다.
- 움직이지 않는 발판은 단순한 Collider(Box, Capsule)를 우선 쓴다. 복잡한 모델에 그대로 Mesh Collider를 붙이지 않는다.
- 사이버펑크 효과(네온, Bloom, 파티클)는 플레이어와 발판이 잘 보이는지 먼저 확인한다.
- 이슈 범위나 승인 없이 Addressables, 신규 빌드 자동화, 렌더 파이프라인 변경을 도입하지 않는다.

## 5. Editor 변경과 작업 변경 구분
Unity Editor는 프로젝트를 열거나 임포트·빌드할 때 작업과 무관한 파일을 자동으로 바꿀 수 있다 (예: `ProjectSettings/*.asset`, `Packages/packages-lock.json`, `.meta` 임포터 설정, IDE 프로젝트 파일).
- 작업 전 `git status`로 기존 변경을 확인하고, 작업 후 **의도한 변경**과 **Editor 자동 변경**을 구분해 보고한다.
- Editor 자동 변경은 작업 커밋에 섞지 않는다. 필요하면 승인 후 별도 커밋으로 분리한다 (예: `chore(unity): sync editor project settings`).
- 예외: 새 네트워크 Prefab 때문에 바뀐 Network Prefabs 목록은 그 Prefab과 같은 PR에 넣는다.
- `.meta` 변경에 GUID 변경이 포함되면 원인을 확인하고 보고한다.
- `Library/`, `Temp/`, `Logs/`, `UserSettings/`, `obj/`, 빌드 산출물, 자동 생성 `*.csproj`·`*.sln`은 커밋하지 않는다 (프로젝트 `.gitignore` 기준).

## 6. 검증
| 구분 | 대상 | 확인 방법 |
|---|---|---|
| 컴파일 | 모든 C# 변경 | Editor Console 컴파일 오류·관련 Warning |
| EditMode | 순수 C# 로직, 데이터 변환, Editor 도구 | Test Runner EditMode 테스트 |
| PlayMode | MonoBehaviour 수명 주기, Scene·Prefab 동작, 입력·물리·애니메이션 | PlayMode 테스트 또는 개인 Scene Play 검증 |
| 멀티 | 네트워크 동기화, 룸·레디, 사슬, 아이템, 점령, 씬 전환·로딩 | 호스트 + 클라이언트 동시 실행 (`project-network.md` 6장) |
| 플랫폼 | 플랫폼 분기 코드, 빌드 설정, 네이티브 플러그인, 텍스처 압축 | 대상 플랫폼 Player 컴파일/빌드 |

- 변경 영향에 맞는 구분만 실행한다. 플랫폼 빌드는 `behavior-guidelines.md` 7장 조건에서만 한다.
- 실행 수단(Unity MCP, Editor 메뉴, batchmode CLI 등)은 현재 세션에서 실제로 쓸 수 있는 것을 확인한 뒤 쓴다. 공식 도구가 특정 Editor 작업을 지원하지 않으면 존재하지 않는 명령어를 만들어 내지 말고 한계를 보고한다.
- 보고 시 컴파일 / EditMode / PlayMode / 멀티 / 플랫폼을 구분해 실행·미실행을 표기한다.

## 7. Scene 전략
사람용 설명은 `docs/team-workflow.md` 2장에 있다. 작업자 폴더와 Main Scene 담당은 `.claude/project-config.md` "Unity"가 원본이다.

### 7.1 구조와 권한
| 위치 | 용도 | Agent가 할 수 있는 일 |
|---|---|---|
| `Scenes/Main/` (Login, Lobby, Room, GameMain) | 실제 게임 Scene | **읽기만.** 수정·저장하지 않는다 |
| `Scenes/<내 폴더>/` | 개인 개발·테스트 | Unity MCP·Editor 도구로 생성·수정 |
| `Scenes/<다른 팀원>/` | 다른 팀원 작업 | **읽기만** |
| `Prefabs/` | 기능 단위 결과물 | Unity MCP·Editor 도구로 생성·수정 |

- 사용자가 Main Scene 수정을 요청해도 직접 저장하지 않는다. 이유(동시 수정 충돌)를 짧게 알리고 7.4의 배치 요청을 만들어 준다. 팀이 이 정책 자체를 바꾸려면 이 문서를 PR로 고친다.
- 저장하지 않고 Play로 실행해 확인하는 것은 허용한다 (예: Room → GameMain 전환 확인).
- 테스트 후 원상 복구하는 방식으로 Main Scene을 쓰는 것도 금지한다.
- Unity MCP로 작업하기 전에 **지금 열린 Scene이 내 Test Scene인지 확인**한다. Main Scene이 열려 있으면 바꾸기 전에 사용자에게 알린다. "모두 저장" 동작은 다른 Scene까지 저장할 수 있으므로 저장할 Scene을 지정한다.

### 7.2 내 폴더 정하기
1. `gh api user --jq .login`으로 GitHub 로그인을 조회한다.
2. `.claude/project-config.md`의 매핑 표에서 폴더를 찾는다.
3. 표에 없거나 "미정"이거나 조회에 실패하면 사용자에게 이름을 묻는다. Git `user.name`만으로 정하지 않는다.
4. 한 세션에서 정한 폴더는 다시 조회하지 않는다. Scene과 무관한 작업에서는 이 절차를 하지 않는다.

### 7.3 작업 순서
1. 기능을 Prefab과 스크립트로 만든다. Scene에만 존재하는 오브젝트로 기능을 완성하지 않는다.
2. 내 `Test_<이름>` Scene에 놓고 시험한다. 다른 기능이 필요하면 그 기능의 Prefab을 놓는다.
3. 네트워크 기능은 시작용 Prefab(NetworkManager 포함)을 Test Scene에 놓고 호스트와 클라이언트를 함께 띄운다. NGO의 Scene 관리를 쓰면 시험할 Scene이 Build Profiles의 Scene List에 있어야 한다.
4. 변경 파일에 Main Scene이나 다른 팀원 Scene이 섞이지 않았는지 확인한다.

### 7.4 Main Scene 배치 요청
기능 PR을 만들 때 담당자에게 넘길 내용을 본문에 적는다.
```text
배치 요청
- Prefab: Assets/_Project/Prefabs/Capture/CaptureZone.prefab
- Scene: GameMain (담당: 정승원)
- 위치·설정: 정상 플랫폼 중앙, Radius 4
- 확인: 2팀이 들어가면 게이지가 멈춘다
```

### 7.5 UI
- 화면마다 Scene을 만들지 않는다. 아래 단위의 Prefab으로 만들어 다시 쓴다: `LoginUI`, `LobbyUI`, `PartyUI`, `MatchingUI`, `RoomListUI`, `RoomUI`, `LoadingUI`, `GameHUD`, `SpectatorUI`, `ResultUI`, `PopupUI`.
- 구조가 같고 데이터만 다르면 한 Prefab의 상태로 표현한다 (예: 일반 룸과 호스트 룸, 저장 중·완료·실패).
- 시스템 안내와 오류 문구는 "~합니다"로, 버튼은 "확인", "다시 시도"처럼 짧게 쓴다. 파티 코드와 방 조인코드는 이름을 구분해 보여 준다.

### 7.6 함께 쓰는 설정
Scene List, 태그, 레이어, Network Prefabs 목록, 패키지는 모두가 함께 쓰는 파일에 저장된다. 바뀌면 보고에 따로 적고 팀 채팅에 알리도록 안내한다.
