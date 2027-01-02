# 팀 작업 방법 (브랜치·Scene)

팀원 네 명이 서로의 작업을 덮어쓰지 않고 합치는 방법이다. AI도 같은 규칙을 따른다.

## 1. 브랜치
```text
main      ← 항상 실행되는 버전
 └ develop      ← 완성된 기능을 모으는 곳. 평소 기준
    ├ feature/12-chain-sync
    └ fix/20-gauge-reset
```

| 브랜치 | 언제 | 합치는 방법 |
|---|---|---|
| `feature/번호-이름` | 기능 하나 = Issue 하나 | PR → `develop`, 1명 승인, **Create a merge commit** |
| `fix/번호-이름` | 버그 수정 | 위와 같다 |
| `chore/이름`, `docs/이름` | 설정·문서 정리, Main Scene 배치 (Issue 없어도 된다) | `feature`와 같다 |
| `develop` → `main` | 끝까지 플레이되는 것을 함께 확인했을 때 | PR, **Create a merge commit** |

- `main`과 `develop`에는 직접 Push하지 않는다.
- 브랜치는 혼자 확인할 수 있는 기능 하나 크기로 만든다. 오래 두면 충돌이 커진다.
- `develop` → `main` PR은 팀장(정승원)이 만들고 다른 팀원이 승인한다. Squash하면 다음에 합칠 때 충돌하므로 쓰지 않는다. 병합 뒤 **`develop` 브랜치를 지우지 않는다.**

## 2. Scene
```text
Assets/_Project/Scenes/
├── Main/   Login, Lobby, Room, GameMain   ← 담당자만 수정
├── JungSeungWon/Test_JungSeungWon.unity   ← 각자 자기 것만
├── ChoiSungWon/Test_ChoiSungWon.unity
├── LeeDongHwi/Test_LeeDongHwi.unity
└── NohSeungHoon/Test_NohSeungHoon.unity
```

1. 기능은 **Prefab**으로 만들고 내 Test Scene에서 시험한다.
2. Prefab과 코드를 PR로 `develop`에 합친다.
3. Main Scene 담당자가 Unity에서 Prefab을 배치하고, `chore/scene-gamemain`처럼 배치만 담은 브랜치로 PR을 올린다.

- **AI는 GameMain을 비롯한 Main Scene을 수정하지 않는다.** 읽고 설명하거나, 어디에 무엇을 놓을지 목록으로 알려 주는 것까지만 한다.
- Scene 파일은 두 사람이 동시에 고치면 합치기 어렵다. Main Scene을 고치기 전에 팀 채팅에 "GameMain 수정 시작", 합친 뒤 "끝"이라고 남긴다.
- 같은 Prefab도 동시에 고치지 않는다. 큰 Prefab은 작은 Prefab으로 나눈다. 단, `NetworkObject`가 붙은 Prefab을 다른 네트워크 Prefab 안에 넣지 않는다.
- 맵도 Prefab(`Prefabs/Map/`)으로 만든다. 그러면 GameMain을 열지 않고 내 Test Scene에 맵을 놓고 시험할 수 있다.
- NetworkManager가 든 시작용 Prefab은 `Login`과 개인 Test Scene에만 둔다. `Login`으로 돌아왔을 때 이미 있으면 새로 생긴 쪽을 지운다. `Lobby`, `Room`, `GameMain`에 또 넣으면 두 개가 생길 수 있다.
- 네트워크 테스트를 할 Scene은 Build Profiles의 Scene List에 있어야 한다. Main 4개와 개인 Test Scene 4개는 이미 등록되어 있다. 각자 따로 바꾸면 충돌한다. 제출용 빌드에서는 개인 Scene의 체크를 끈다.

### Main Scene 담당
`GameMain`·`Login`·`Lobby` 정승원 · `Room` 이동휘

## 3. 함께 쓰는 파일
아래 파일은 바꾸기 전에 팀 채팅에 알리고, 그 변경만 담은 PR로 바로 합친다.
- `Packages/manifest.json`, `Packages/packages-lock.json` (패키지)
- `ProjectSettings/` (태그, 레이어, Scene List)
- `Assets/_Project/Settings/InputSystem_Actions.inputactions` (입력 키)

네트워크 패키지와 Unity Cloud 프로젝트 연결은 이미 들어 있다. 프로젝트를 열면 자동으로 받아지므로 **따로 설치하거나 버전을 올리지 않고, 다른 Cloud 프로젝트에 연결하지 않는다.** 바꾸면 충돌하고 서로 접속할 수 없다. 입력 키도 필요한 것을 모아 한 번에 추가한다 (레디용 `R` 키가 아직 없다).

**Firebase SDK는 저장소에 올리지 않고 각자 가져온다.** 네 명 모두 같은 버전의 `.unitypackage`를 쓴다. 설치 방법은 아래 "Firebase SDK 설치"에 있다. 패키지 관리자(`.tgz`)로 설치하면 `Packages/manifest.json`이 바뀌므로 쓰지 않는다. Firebase를 쓰는 코드가 합쳐진 뒤에는 SDK가 없는 PC에서 컴파일 오류가 나므로, 그 PR을 합치기 전에 팀 채팅에 알린다.

Network Prefabs 목록은 새 네트워크 Prefab과 **같은 PR**에 넣는다. 충돌하면 양쪽 항목을 모두 남긴다.

**이 저장소는 누구나 볼 수 있다.** 한 번 Push한 것은 지워도 기록에 남는다. 재배포가 허용되지 않은 유료·스토어 에셋과 비밀번호·키를 올리지 않는다. 키를 올렸다면 그 키를 바로 폐기한다.

### Firebase SDK 설치
**최성원이 Windows 빌드 시험이 끝났다고 알린 뒤에 가져온다.** 시험에 실패하면 SDK 대신 다른 방식을 쓸 수 있다.

| 항목 | 값 |
|---|---|
| Firebase Unity SDK | `14.3.0` (App·Auth·Database 모두 같은 버전) |
| External Dependency Manager | `1.2.190` (SDK에 들어 있어 따로 받지 않는다) |
| 다운로드 | [firebase_unity_sdk_14.3.0.zip](https://dl.google.com/firebase/sdk/unity/firebase_unity_sdk_14.3.0.zip) |
| 공식 안내 | [Unity 프로젝트에 Firebase 추가](https://firebase.google.com/docs/unity/setup) |

1. 최신 `develop`을 받는다. `Assets/google-services.json`은 저장소에 있으므로 콘솔에서 따로 받지 않는다.
2. 위 링크에서 zip을 받아 **저장소 밖**에 푼다. 다른 버전을 쓰지 않는다.
3. Unity에서 **Assets → Import Package → Custom Package**로 `FirebaseAuth.unitypackage`를 고르고, 모두 선택된 상태로 **Import**를 누른다.
4. 같은 방법으로 `FirebaseDatabase.unitypackage`를 가져온다. Firebase App은 두 패키지에 들어 있다.

**확인**
- Console에 빨간 오류가 없다.
- `Assets/Firebase/Editor/`에 `FirebaseAuth_version-14.3.0_manifest.txt`와 `FirebaseDatabase_version-14.3.0_manifest.txt`가 있다.
- `Assets/StreamingAssets/google-services-desktop.json`이 자동으로 생긴다. 없으면 `Assets/google-services.json`을 우클릭해 **Reimport**한다.
- `git status`에 새로 생긴 변경이 없다. 보이면 커밋하지 말고 최성원에게 알린다.

**Git에 올리지 않는 것**
- SDK와 External Dependency Manager: 약 240MB이고 GitHub 파일 제한(100MB)에 가까운 파일도 있다. 같은 버전을 받으면 내용이 같다.
- `google-services-desktop.json`, `FirebaseApp.androidlib`: Unity가 `google-services.json`에서 다시 만든다. 올리면 PC마다 불필요한 변경이 생긴다.
- SDK 때문에 생긴 상위 폴더의 `.meta` 다섯 개: GUID가 PC마다 다르게 만들어진다.

```text
Assets/Editor Default Resources.meta
Assets/Plugins.meta
Assets/Plugins/iOS.meta
Assets/Plugins/tvOS.meta
Assets/StreamingAssets.meta
```

위 항목은 모두 `.gitignore`에 있어 각자 설정할 것이 없다.

**`Plugins`나 `StreamingAssets` 같은 폴더에 우리 에셋을 처음 넣을 때**는 `.gitignore`의 "Firebase SDK local parent folder metadata"에서 그 폴더와 상위 폴더의 줄을 지우고, 에셋과 폴더 `.meta`를 같은 PR에 올린다. 예를 들어 `Assets/Plugins/iOS/`에 넣으면 `Plugins.meta`와 `Plugins/iOS.meta` 두 줄을 지운다. 그대로 두면 폴더 `.meta`가 빠진 채 올라간다. 다른 팀원이 Pull하면 자기 PC에 있던 `.meta`가 팀 것으로 바뀐다.

## 4. 하루 흐름
일정은 GitHub Issue로 올리고 프로젝트 보드에서 관리한다. 문서에는 날짜를 적지 않는다.

1. Unity를 닫거나 저장하고 `develop`을 최신으로 받는다.
2. Claude Code에서 `/start-issue 12`로 시작한다. 계획을 승인하면 Issue가 `In progress`로 바뀌고, Issue에 연결된 브랜치가 만들어진다.
3. 계획을 읽고 승인한다. (첫 번째 확인)
4. 내 Test Scene에서 직접 실행해 본다. 네트워크 기능은 두 명 이상을 띄운다. 한 PC에서는 Multiplayer Play Mode로 띄울 수 있다. 방법은 5장에 있다.
5. 결과가 맞으면 `/create-pr 12`로 올린다. (두 번째 확인) 웹이나 GitHub Desktop에서 PR을 직접 만들 때는 대상(base)을 **`develop`으로 바꾼다.** 기본값은 `main`이다.
   - 제목은 `Merge: #83 이메일 로그인 구현`처럼 **Issue 번호**와 한국어 요약으로 쓴다. PR 번호가 아니다. Issue가 없는 `chore`, `docs` PR은 `Merge: 규칙 정리`처럼 번호만 뺀다.
   - 본문에는 완료조건을 모두 충족했으면 `Closes #83`, 아직 남았으면 `Refs #83`을 적는다.
   - `/create-pr`은 PR을 Issue에 연결하고 `In review`로 바꾼다. 직접 올렸다면 Issue 화면 오른쪽 **Development**에서 PR을 고르고 Status를 바꾼다. `Closes`만 적어서는 연결되지 않는다.
6. 다른 팀원이 보고 승인한 뒤 **Create a merge commit**으로 병합한다. 병합 창의 제목이 `Merge pull request #...`이면 PR 제목(`Merge: #83 이메일 로그인 구현`)으로 고친다. 네트워크 동작이 바뀌는 PR은 최성원이 본다. 자기 PR은 자기가 승인할 수 없다.
   - 고쳐 달라는 의견을 받으면 같은 브랜치에서 고치고 `/create-pr 12`를 다시 실행한다. 새 PR을 만들지 않는다.
7. 병합한 뒤 Claude에게 "Issue 12번 병합했어"라고 말한다. 병합을 확인하고 완료조건 체크, 결과 댓글, Issue 종료(`Done`)까지 한 번에 처리한다. 확인하지 못한 완료조건이 있으면 닫지 않고 남은 일을 적는다.
   - 기본 브랜치가 `main`이라 `develop` 병합으로는 Issue가 자동으로 닫히지 않는다. 직접 할 때는 완료조건을 체크하고 **Close issue**를 누른다.
   - 진행 상태는 Issue의 Status에서 바꾼다. 프로젝트 보드는 따라온다.
8. 병합되면 `git switch develop`, `git pull`을 하고 다음 작업은 새 브랜치에서 시작한다.
   - GitHub Desktop: **Current Branch**에서 `develop`을 고르고 **Fetch origin**을 누른 뒤, **Pull origin**이 나타나면 누른다.

**승인하기 전에 볼 것:** 대상이 `develop`인지, Main Scene이나 남의 Scene이 섞이지 않았는지, `.meta`가 함께 있는지, 완료조건마다 확인한 결과가 적혀 있는지.

**충돌이 나면** ("This branch has conflicts") 혼자 해결하지 말고 그 파일을 고친 사람과 함께 본다.
1. Unity에서 저장하고 닫는다.
2. Claude에게 "이 브랜치의 PR 충돌을 확인하고 `develop`을 내 브랜치에 합쳐줘"라고 말한다.
3. 코드는 양쪽 내용을 보고 합친다. Scene·Prefab은 어느 쪽을 남길지 정하고, 빠진 쪽은 Unity에서 다시 작업한다. **GitHub 웹 편집기로 Scene·Prefab을 고치지 않는다.**
4. Unity에서 실행해 확인한 뒤 `/create-pr 12`로 다시 올린다.

## 5. 네트워크 시험 환경
`Assets/_Project/Prefabs/Development/DevelopmentNetworkRoot.prefab` 하나를 내 Test Scene에 놓고 Play하면, 익명 로그인부터 세션 접속과 캐릭터 생성까지 자동으로 된다. 예시는 `Scenes/ChoiSungWon/Test_ChoiSungWon.unity`에 있다.

### 개발용과 정식 게임
| | 개발용 | 정식 게임 |
|---|---|---|
| 시작용 Prefab | `DevelopmentNetworkRoot` | `NetworkBootstrap` |
| 놓는 곳 | 개인 Test Scene | `Login` |
| 접속과 캐릭터 생성 | `DevConnection`, `DevPlayerSpawner`가 자동으로 | 로그인·파티·매칭·로비 UI와 정식 PlayerSpawner가 공통 서비스 API로 |
| 참여 조건 | 1명도 캐릭터를 만들고 시험할 수 있다 | 완성된 2인 1팀 |

- `DevelopmentNetworkRoot`는 개발과 시험에만 쓴다. Editor와 Development 빌드에서만 동작하고, 배포용 빌드에서는 접속하지 않는다.
- **`DevelopmentNetworkRoot`를 지운다고 정식 게임 흐름이 시작되지는 않는다.** 정식 게임은 `NetworkBootstrap`을 놓고, `LoginUI`, `PartyUI`, `MatchingUI`, `LobbyUI`와 각 게임 단계가 `IAuthService`, `SessionManager`, `GameFlowManager`를 쓰도록 담당자가 따로 구현한다. 아직 없는 기능은 해당 Issue에서 추가한다.
- **게임플레이 코드에서 `Scripts/Development/`의 클래스(`DevConnection`, `DevPlayerSpawner`, `DevTeamAssigner`, `DevSessionPanel`)를 쓰지 않는다.** 정식 게임에는 없는 클래스다. 접속 상태는 `GameBootstrap.Instance.SessionManager`에서 읽는다.
- 플레이어, 팀, 짝은 `PlayerRegistry`에서, 판정 담당인지는 `SessionManager.IsJudge`에서 읽는다. 기능마다 따로 만들지 않는다. 쓰는 방법은 아래 "플레이어·팀·판정 담당 읽기"에 있다.

### 플레이어·팀·판정 담당 읽기
`PlayerRegistry`는 세션에 들어온 사람과 팀의 목록이다. **판정 담당**(세션 오너) 한 명만 바꾸고, 바뀐 내용은 모두에게 복사된다. 그래서 어느 기기에서나 같은 목록을 읽는다.

| 알고 싶은 것 | 코드 |
|---|---|
| 지금 목록 | `PlayerRegistry.Instance`의 `Count`, `GetPlayer(index)` |
| 네트워크 번호로 찾기 | `TryGetPlayerByClientId(clientId, out player)`. 접속 중인 사람만 찾는다 |
| 팀 번호 | `GetTeam(playerId)`. 0~3이고, 아직 없으면 `PlayerInfo.NoTeam`(-1) |
| 짝 | `GetPartner(playerId)`. 없으면 `null`. 연결이 끊긴 짝도 나오므로 `State`를 확인한다 |
| 내가 판정 담당인가 | `GameBootstrap.Instance.SessionManager.IsJudge` |
| 바뀐 순간 | `PlayerRegistry.PlayerChanged`, `SessionManager.JudgeChanged` |

- **`PlayerId`로 사람을 구분한다.** `ClientId`는 다시 들어오면 바뀐다.
- **현재 값도 함께 읽는다.** 이벤트는 구독하기 전의 일을 다시 알려 주지 않는다. `OnEnable`에서 구독한 뒤 지금 목록을 읽고, `OnDisable`에서 구독을 끊는다.
- **접속하기 전과 나간 뒤에는 `Instance`가 `null`이다.**
- `Count`에는 끊기거나 나간 사람도 들어 있다. 지금 있는 사람만 셀 때는 `State`가 `Connected`인지 확인한다.

| `State` | 뜻 | 팀 자리 |
|---|---|---|
| `Connected` | 접속 중 | 차지한다 |
| `Disconnected` | 연결이 끊겼다. 직접 나갔다는 알림을 받지 못한 경우도 포함한다 | 지킨다. 같은 계정으로 돌아오면 같은 팀이다 |
| `Left` | 직접 나갔다 | 비운다 |

**판정 담당 코드**
- 점령, 승패처럼 한 곳에서만 계산할 것은 `IsJudge`가 `true`일 때만 실행한다.
- 판정 담당은 경기 중에 바뀔 수 있다. 시작할 때 한 번만 확인하지 말고, 실행할 때마다 `IsJudge`를 보거나 `JudgeChanged`를 받는다.
- 이어받는 사람에게 필요한 값은 네트워크로 공유되는 곳에 둔다. 내 기기의 변수에만 있으면 판정 담당이 바뀔 때 사라진다.
- 판정 담당이 강제 종료되면 시험에서는 약 11초 뒤에 다음 사람이 이어받았다. 그동안은 판정 담당이 없다.
- 팀은 판정 담당이 `AssignTeam(playerId, teamIndex)`으로 정한다. 한 팀은 2명까지이고, 정한 팀은 바꿀 수 없다.

**방을 잠그는 사람은 판정 담당과 다를 수 있다.** 방 잠금처럼 세션 설정을 바꾸는 권한은 세션 호스트(`CurrentSession.IsHost`)에게 있다. 호스트가 나가면 세션 호스트와 판정 담당은 서비스가 따로 정하고, 시험에서도 서로 다른 사람이 되는 경우가 나왔다. 강제 종료라면 세션 호스트는 판정 담당보다 늦게 바뀐다. 시험에서는 약 17초 걸렸다.

### 연결이 끊긴 뒤 돌아오기
`SessionManager.ReconnectAsync`는 연결이 끊기거나 게임이 강제 종료된 사람을 같은 세션으로 돌려보낸다. 서버에 남은 참가 기록을 쓰므로 방이 잠겨 있어도 된다. 같은 팀과 짝으로 돌아오고 `ClientId`만 바뀐다. 시험에서는 4~6초 걸렸다.

| 상황 | 다른 사람이 보는 `State` | `ReconnectAsync` |
|---|---|---|
| `LeaveAsync`로 나감 | `Left` | `false`. 새로 입장해야 한다 |
| 연결이 끊김, 강제 종료 | `Disconnected` | 돌아온다 |
| 끊긴 뒤 `LeaveAsync`로 포기 | `Disconnected` | `false` |
| 끊긴 뒤 다른 세션에 들어감 | `Disconnected` | 새 세션이 돌아갈 세션이 된다 |
| 다른 사람이 모두 나감, 서버의 기록이 만료됨 | | `false` |
| 모두가 동시에 강제 종료됨 | | 시험에서는 돌아오지 못했다 |

- 연결되면 세션 ID를 PC에 계정별로 저장하고(`PlayerPrefs`), 그 세션으로만 돌아간다. 저장값은 서버의 참가 기록과 대조한다.
- **돌아갈 기회는 `LeaveAsync`로 포기하거나 다른 세션에 실제로 들어갔을 때만 없어진다.** 틀린 코드, 꽉 찬 방, 접속 실패, 취소로는 없어지지 않는다.
- 끊긴 방의 조인코드나 같은 키로 다시 들어가면 새로 입장하지 않고 원래 자리로 돌아간다.
- 서버의 참가 기록은 시험에서 강제 종료 약 136초 뒤에 지워졌다.
- **첫 시도는 실패할 수 있으므로 다시 시도해야 한다.** 정원이 찬 방은 끊긴 자리가 몇 초 늦게 비어 첫 시도가 거절됐다. 판정 담당과 거의 동시에 끊긴 사람은 첫 시도에서 30초를 기다리다 실패했고, 드물게 두 번 연속 실패했다. 1초 안에 다시 부르면 요청 제한에 걸린다. 자동으로 다시 시도하는 것, 1분 제한, 안내 화면은 #56에서 만든다.

**돌아온 사람에게 같은 캐릭터를 돌려주려면** (캐릭터 Prefab의 `NetworkObject`)
- `Don't Destroy With Owner`를 켠다. 끄면 주인이 끊길 때 캐릭터가 사라진다. 켜면 남은 사람 중 한 명이 주인이 된다.
- 캐릭터에 주인의 `PlayerId`를 `NetworkVariable`로 적어 둔다. 임시 주인이 `Returned` 알림을 받고 `ChangeOwnership(player.ClientId)`으로 돌려준다.
- `SpawnAsPlayerObject`로 만들지 않는 캐릭터는 `Ownership`에서 `Distributable`을 끈다. 켜져 있으면 누가 들어올 때 살아 있는 사람의 캐릭터가 넘어갔다.
- 돌려받은 캐릭터는 그 기기의 `LocalClient.PlayerObject`에 들어가지 않는다. 내 캐릭터는 `PlayerId`나 `IsOwner`로 찾는다.

`DevelopmentNetworkRoot`의 캐릭터에는 아직 적용하지 않아 재접속하면 새로 만들어진다.

`DevelopmentNetworkRoot`에서는 `DevTeamAssigner`가 들어온 순서대로 2명씩 묶는다. **개발용 규칙이다.** 정식 게임의 팀은 해당 기능에서 `AssignTeam`으로 정한다. 상태 패널에는 팀이 1번부터 표시된다(코드의 0번이 1팀).

### 내 Test Scene에 놓기
1. Test Scene에 `NetworkManager`나 `GameBootstrap`이 이미 있으면 지운다.
2. `DevelopmentNetworkRoot`를 Scene의 맨 위 단계에 놓는다. 캐릭터는 이 위치에서 오른쪽으로 2m씩 떨어져 생긴다.
3. 시험할 맵 Prefab을 놓는다.
4. 놓은 `DevelopmentNetworkRoot`의 `DevPlayerSpawner > Player Prefabs`에 내 Player Prefab을 넣는다. 위에서부터 1번 슬롯이다.
   - Player Prefab은 루트에 `NetworkObject`가 있고 `Assets/DefaultNetworkPrefabs.asset`에 등록되어 있어야 한다.
   - 함께 접속하는 사람은 모두 같은 Player Prefab과 등록 목록을 가지고 있어야 한다.
5. Scene을 저장하고 Play한다.

- **Inspector에서 바꾼 값은 내 Scene에만 둔다.** `Session Key`, `Slot Offset`, `Player Prefabs`를 원본 Prefab에 **Apply하지 않는다.** 적용하면 모두의 설정이 바뀐다.
- 기본으로 든 `DevPlayer_` 캐릭터 4종은 동기화 확인용이라 움직이지 않는다. 이동은 플레이어 담당자가 만든 Prefab을 넣어 시험한다.
- 캐릭터가 보이지 않으면 `Assets/Imports/`에 캐릭터 에셋이 있는지 확인한다.

| 항목 | 뜻 |
|---|---|
| `Auto Connect` | Play하면 자동으로 접속한다. 강제 종료되기 전의 세션이 남아 있으면 그곳으로 돌아간다. 끄면 `F8`로 접속한다 |
| `Show Debug Panel` | 왼쪽 위 상태 패널과 단축키. 꺼도 자동 접속은 된다 |
| `Session Key` | **혼자 개발할 때는 비워 둔다.** 비우면 같은 PC에서 같은 Scene을 연 사람끼리만 모인다. 여러 PC가 함께할 때만 같은 키를 적는다 |
| `Max Players` | 세션의 최대 인원(1~8). 처음 들어온 사람의 값이 쓰인다 |
| `Slot Offset` | **PC마다** 정하는 수. Multiplayer Play Mode의 플레이어 번호에 자동으로 더해져 슬롯이 된다 |

| 키 | 동작 |
|---|---|
| `F6` | 로그인만 한다 |
| `F7` | 진행 중인 로그인이나 접속을 취소한다 |
| `F8` | 접속한다. 필요하면 로그인부터 한다. 돌아갈 세션이 있으면 그곳으로 간다 |
| `F9` | 세션에서 나간다. 끊긴 뒤에 누르면 돌아가기를 포기한다 |
| `M` | 정식 게임과 같은 8명 공개 방을 만들고 조인코드를 클립보드에 복사한다 |
| `J` | 클립보드의 조인코드로 방에 들어간다 |
| `K` | 연결이 끊기거나 강제 종료된 뒤 같은 세션으로 돌아간다 |

`M`, `J`, `K`는 세션에서 나온 상태에서만 동작한다. 자동 접속이 켜져 있으면 `F9`로 먼저 나간다. `Session Key`와 `Max Players`는 이 방에 쓰이지 않는다.

단축키는 지금 선택된 창에만 전달된다.

### 한 PC에서 여러 명
1. **Window → Multiplayer → Multiplayer Play Mode**에서 `Player 2`~`Player 4`를 켠다.
2. 메인 Editor에서 Play한다. 메인 Editor가 1번, `Player 2`가 2번 슬롯을 쓴다.
3. 4명을 띄우면 메모리를 많이 쓴다. 느리면 2명으로 시험한다.

**Inspector 값을 바꿨으면 Scene을 저장한 뒤 Play한다.** 저장하지 않은 변경은 메인 Editor에만 적용되고 `Player 2`~`Player 4`는 저장된 값으로 실행된다. 예를 들어 `Auto Connect`를 끄고 저장하지 않으면 `Player 2`는 그대로 자동 접속한다.

Development 빌드를 함께 띄울 때는 실행 인자로 번호를 정한다. 예: `빌드이름.exe -name "Player 5"`

### 여러 PC에서 함께
1. 모든 PC가 **같은 커밋**을 받고 `Assets/Imports/`도 같게 맞춘다.
2. **같은 Scene**을 연다. Scene이 다르면 늦게 온 쪽이 먼저 온 쪽의 Scene으로 옮겨질 수 있다.
3. 모두 같은 `Session Key`를 넣는다. 저장소가 공개이므로 비밀번호 같은 값을 쓰지 않는다.
4. 슬롯 범위가 겹치지 않게 PC마다 `Slot Offset`을 정한다. 예: 두 PC가 2명씩이면 첫 PC는 `0`(1~2번 슬롯), 둘째 PC는 `2`(3~4번 슬롯). 겹쳐도 접속은 되지만 같은 자리에 생긴다
5. **한 PC가 모두 접속한 뒤** 다음 PC가 Play한다.
6. 시험이 끝나면 `Session Key`와 `Slot Offset` 변경을 커밋하지 않는다.

### 개발용 Session Key와 정식 참가코드
| | 개발용 `Session Key` | 정식 참가코드 |
|---|---|---|
| 정하는 쪽 | 시험하는 사람이 Inspector에 적는다 | Unity 서비스가 방마다 발급한다 |
| 방이 없을 때 | 새로 만든다 | 들어가지 못한다 |
| 용도 | Editor와 Development 빌드 시험 | 실제 플레이어의 방 입장 (#49에서 구현) |

`Session Key`를 정식 방 입장에 쓰지 않는다.

### 끝낼 때
- **Editor:** Play를 끄면 된다. 바로 다시 Play해도 접속된다.
- **Development 빌드:** `F9`로 나가 패널의 세션이 `Disconnected`가 된 뒤 창을 닫는다. 이렇게 하면 바로 다시 실행해도 접속된다.
- 빌드 창을 바로 닫으면 참가 기록이 서버에 한동안 남고, 그동안 최대 인원에도 들어간다. 같은 이름으로 다시 실행해 접속하면 원래 세션으로 돌아간다. 새로 들어가려면 `F9`로 포기한 뒤 `F8`을 누른다.

### 알려진 문제
| 증상 | 확인한 것 | 대처 |
|---|---|---|
| 한 명이 나갈 때 다른 사람도 끊긴다 | 4명이 동시에 접속하면 몇 번에 한 번꼴로 나왔고, 2초 간격으로 접속하면 나오지 않았다. **확인됨:** SDK가 나간 사람을 참가자 목록의 순번으로 찾아서, 기기마다 순서가 다르면 다른 사람이 끊긴다 | 끊긴 사람이 `K`로 돌아온다. 첫 시도가 실패하면 한 번 더 누른다 |
| `Failed to start the network manager` | 정원이 찬 세션에서 누가 끊기거나 나간 직후 들어갈 때 나왔다. 자리에 여유가 있으면 나오지 않았다. **추정:** 서비스가 빈자리를 몇 초 늦게 비운다 | 몇 초 뒤 다시 시도한다 |
| 접속하다가 30초 뒤 시간 초과 | **확인됨:** 판정 담당이 막 강제 종료되어 아직 바뀌지 않았거나, 방을 만들던 사람이 도중에 강제 종료되면 멈춘다. 4명이 동시에 접속할 때도 드물게 나왔다 | 다시 시도한다. 같은 세션에서 계속되면 `Session Key`를 바꾼다 |

자동 접속은 번호마다 2초씩 늦게 시작한다. 첫 번째 문제를 **줄이려는 개발용 임시 방법이고 해결책이 아니다.** Editor마다 Play에 들어가는 속도가 달라 간격이 더 짧아질 수 있고, PC 사이에는 적용되지 않는다. 첫 번째 문제는 SDK에서 생기므로 우리 코드로 막지 못한다. 끊긴 사람이 자동으로 돌아오게 하는 것은 #56에서 만든다.

**여러 PC 시험:** 같은 `Session Key`로 같은 세션에 접속하는 것까지 확인했다. PC 사이의 위치·회전 동기화, 퇴장과 재접속, 여러 PC의 동시 접속은 아직 확인하지 않았다.
