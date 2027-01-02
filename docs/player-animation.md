---
title: 플레이어 애니메이션 재생 구조
aliases:
  - 플레이어 애니메이션
  - PlayerAnimator
tags:
  - high-king
  - player
  - animation
  - network
---

# 플레이어 애니메이션 재생 구조

플레이어 캐릭터의 대기·달리기·점프·낙하·발차기 동작이 어떻게 재생되는지 설명한다. 캐릭터 코드나 모델을 다루는 개발자를 위한 문서다. 관련 Issue는 [#20](https://github.com/KimJaeSeongJade/mp15-networkproject-03/issues/20)이다.

> [!NOTE] 한눈에 보기
> - **움직임은 루트, 겉모습은 자식 모델**이 맡는다.
> - `Animator`는 모델에 붙어 있고, `PlayerAnimator`는 루트에 붙어 있다.
> - 애니메이션 자체는 네트워크로 보내지 않는다. **이동 상태만 공유하고, 각 화면이 그 값으로 직접 재생한다.**

## 1. Prefab 구조

대상은 `Assets/_Project/Prefabs/Player/[Player] Temp_Move-Look.prefab`이다.

```text
[Player] Temp_Move-Look          ← 루트: 움직임, 충돌, 네트워크
│   Rigidbody, CapsuleCollider
│   NetworkObject, NetworkTransform, NetworkRigidbody
│   PlayerMovement               ← 이동 상태를 만든다
│   PlayerAnimator               ← 이동 상태를 Animator에 넘긴다
│   CharacterSelection           ← 고른 캐릭터의 모델로 바꾼다
│   PlayerKnockback, PlayerCamera, ChainConstraint, ChainPull
│
├── PF_HK_BlackHacker_Basic      ← 기본 모델: 겉모습 (y = -1)
│       Animator                 ← Controller: AC_Player
│       HKCharacterVisual, HKSecondaryMotion
│
└── [Canvas] PullPrompt          ← 끌어올리기 안내 UI
```

| 구성 요소 | 위치 | 역할 |
|---|---|---|
| `PlayerMovement` | 루트 | 속도와 땅에 닿았는지를 계산하고 모두에게 공유한다 |
| `PlayerAnimator` | 루트 | 공유된 값을 읽어 `Animator` 파라미터에 넣는다 |
| `CharacterSelection` | 루트 | 캐릭터 번호를 공유하고 모델을 바꾼다 |
| `Animator` | 모델 | 모델의 뼈를 실제로 움직인다 |
| `AC_Player` | 에셋 | 어떤 조건에서 어떤 클립을 재생할지 정한다 |
| `HKCharacterVisual`, `HKSecondaryMotion` | 모델 | 애니메이션이 적용된 뒤 팔뚝, 옷, 머리카락을 보정한다 |

Animator Controller는 컴포넌트가 아니라 **에셋**이다. 모델의 `Animator` 컴포넌트가 `AC_Player`를 참조한다.

모델의 `Apply Root Motion`은 꺼져 있다. 클립이 캐릭터의 위치를 옮기지 않으며, 위치는 루트의 `Rigidbody`만 바꾼다.

## 2. 재생 흐름

```mermaid
flowchart TD
    A["입력과 물리<br/>(내 캐릭터만)"] --> B["PlayerMovement<br/>FixedUpdate"]
    B -->|소유자가 쓴다| C["NetworkVariable<br/>IsGrounded, SharedVelocity"]
    C -->|모든 화면이 읽는다| D["PlayerAnimator<br/>Update"]
    D -->|파라미터 3개| E["Animator + AC_Player"]
    E --> F["모델의 동작"]
```

1. 내 캐릭터의 `PlayerMovement`가 물리 프레임마다 상태를 계산한다.
2. 결과를 `NetworkVariable`에 쓴다. 값이 바뀌면 다른 화면에 자동으로 전달되는 변수이고, 여기서는 캐릭터의 주인만 쓸 수 있다.
3. 모든 화면의 `PlayerAnimator`가 매 프레임 그 값을 읽어 `Animator`에 넣는다.
4. 각 화면의 `Animator`가 `AC_Player`의 조건에 따라 클립을 재생한다.

남의 캐릭터도 같은 코드로 재생하므로 `PlayerAnimator`에는 `IsOwner` 검사가 없다. `NetworkAnimator`도 쓰지 않는다. 남의 캐릭터는 네트워크 지연만큼 늦게 바뀐다.

### Animator 파라미터

| 파라미터 | 타입 | 넣는 값 |
|---|---|---|
| `Speed` | Float | `SharedVelocity`의 수평 속력. 0.08초에 걸쳐 부드럽게 바뀐다 |
| `VerticalSpeed` | Float | `SharedVelocity.y` |
| `IsGrounded` | Bool | 땅에 서서 조작할 수 있는 상태인지 |
| `Kick` | Trigger | 기본 공격을 쓰면 한 번 켠다 |

> [!WARNING] 이름과 실제 의미가 조금 다르다
> - **`SharedVelocity`는 땅에서 실제 속도가 아니라 입력으로 가려는 속도다.** 벽에 막혀 멈춰 있어도 키를 누르고 있으면 달리기가 나온다. 공중과 넉백 중에는 실제 속도다.
> - **`IsGrounded`는 점프로 올라가는 중이거나 짝에게 끌어올려지는 중이면** 발이 땅에 닿아도 `false`다.
> - **바닥의 레이어가 `Ground`가 아니면 `IsGrounded`가 `false`다.** 공중으로 계산되어 걷지 못하고 달리기 동작도 나오지 않는다. 맵을 만들 때 밟는 충돌체의 레이어를 확인한다.

## 3. AC_Player 상태

```mermaid
stateDiagram-v2
    [*] --> Locomotion
    Locomotion --> Jump: 상승
    Locomotion --> Fall: 하강
    Jump --> Fall: 하강
    Fall --> Jump: 상승
    Jump --> Locomotion: 착지
    Fall --> Locomotion: 착지
    Locomotion --> Kick: 기본 공격
    Jump --> Kick: 기본 공격
    Fall --> Kick: 기본 공격
    Kick --> Locomotion: 동작이 끝남
```

| 조건 | 파라미터 |
|---|---|
| 상승 | `IsGrounded`가 `false`이고 `VerticalSpeed > 1` |
| 하강 | `IsGrounded`가 `false`이고 `VerticalSpeed < -1` |
| 착지 | `IsGrounded`가 `true` |

수직 속도가 -1과 1 사이면 전환하지 않고 하던 동작을 유지한다. 점프 꼭대기에서 동작이 깜빡이지 않는다.

| 상태 | 클립 | 설명 |
|---|---|---|
| `Locomotion` | `Idle`, `Run` | `Speed` 0이면 대기, 5.6 이상이면 달리기. 그 사이는 둘을 섞는다 (Blend Tree) |
| `Jump` | `JumpStart` | 클립의 53% 지점부터 재생해 웅크리는 준비 동작을 건너뛴다 |
| `Fall` | `Fall` | 땅에 닿을 때까지 반복한다 |
| `Kick` | `Kick` | 제자리 밀어차기. 어느 상태에서든 온몸에 재생한다. 0.7초 길이이고 0.2초에 발을 다 뻗는다 |

> [!NOTE] 걷기 동작
> `Walk` 클립은 패키지에 있지만 `AC_Player`에 연결되어 있지 않다. 느리게 움직일 때의 모습은 `Idle`과 `Run`을 섞은 것이다.

달리기 기준값 5.6은 Prefab의 `Move Speed`와 맞춘 값이다. 이동 속도를 바꾸면 Blend Tree의 기준값과 재생 속도(1.19)도 같은 비율로 바꾼다.

### 발차기

발차기는 상태가 아니라 한 번 일어나는 사건이라 `NetworkVariable` 대신 RPC(다른 기기의 함수를 부르는 호출)로 알린다.

1. 공격한 사람의 `BasicAttack`이 공격을 인정하면 자기 화면에서 `PlayerAnimator.PlayKick()`을 바로 부른다.
2. `PlayKickRpc`로 다른 화면에도 같은 동작을 재생하게 한다.
3. 판정은 동작과 따로 `BasicAttackData`의 `Hit Delay Seconds`(0.2초)에 공격한 사람의 기기에서만 한다.

발이 미끄러져 보이지 않도록, 땅에서는 `BasicAttackData`의 `Move Stop Seconds`(0.6초) 동안 이동과 점프를 막는다(`PlayerMovement.StopMove`). 공중에서는 날아가던 속도를 유지한다. 사슬이 팽팽하면 짝에게 끌려갈 수 있다.

클립을 바꾸면 발을 다 뻗는 시점과 `Hit Delay Seconds`, 발이 바닥에 돌아오는 시점과 `Move Stop Seconds`를 함께 맞춘다. 차는 도중에 밀려나면 판정은 취소되지만 동작은 끝까지 재생된다.

`Kick.fbx`에는 뼈대와 동작만 있다. Blender 원본은 `ArtSource/Characters/Kick.blend`다.

## 4. 모델을 바꿀 때

HighKing 캐릭터 11종은 모두 **Humanoid** 리그다. 뼈 이름이 달라도 같은 클립을 쓸 수 있는 방식이므로 `AC_Player`를 그대로 쓴다. 충돌체와 `Rigidbody`는 루트에 있어 모델을 바꿔도 점프 높이와 충돌 크기가 같다.

```mermaid
flowchart TD
    A["내 캐릭터에서<br/>CharacterSelection.Select(번호)"] --> B["NetworkVariable<br/>캐릭터 번호"]
    B -->|모든 화면이 받는다| C["CharacterCatalog에서<br/>번호로 모델을 찾는다"]
    C --> D["새 모델을 붙이고<br/>위치와 AC_Player를 이어받는다"]
    D --> E["PlayerAnimator에<br/>새 Animator를 넘긴다"]
```

네트워크로는 **번호만** 보낸다. 늦게 접속한 화면도 현재 번호를 받아 맞는 모델을 보여 준다.

### 캐릭터를 추가할 때

- [ ] 모델이 Humanoid 리그이고 `Animator`가 모델 루트에 있는지 본다
- [ ] 모델의 발바닥이 모델 원점(y = 0)에 있는지 본다
- [ ] `Assets/_Project/Data/Player/CharacterCatalog.asset`의 **맨 뒤**에 이름과 모델 Prefab을 넣는다

목록의 0번은 플레이어 Prefab에 처음부터 붙어 있는 모델과 같아야 한다. 모델 Prefab의 `Controller`는 비어 있어도 된다.

> [!NOTE] 긴 코트
> `BlackHacker`와 `BlackAssassin`은 낙하할 때 긴 코트가 위로 뒤집힌다. 모델에 붙은 `HKSecondaryMotion`의 옷 흔들림 효과다.

### 시험 방법

`Test_NohSeungHoon`을 실행하고 왼쪽 버튼으로 캐릭터를 고른 뒤 Host 또는 Client를 누른다. 접속한 뒤에 다른 버튼을 누르면 그 자리에서 바뀐다. 이 버튼(`DevCharacterPanel`)은 개발용이다.

> [!WARNING] HighKing 패키지가 필요하다
> 모델과 클립은 `Assets/Imports/HighKing/`에 있고 Git에 올라가지 않는다. 패키지가 없으면 모델과 동작이 보이지 않는다.

## 5. 동작을 추가할 때

1. 이미 공유되는 값으로 판단할 수 있는지 먼저 본다. 가능하면 네트워크 코드를 늘리지 않는다.
2. `AC_Player`에 파라미터, 상태, 전환을 추가한다.
3. `PlayerAnimator`에서 그 파라미터에 값을 넣는다.
4. 호스트와 클라이언트를 함께 실행해 두 화면을 비교한다.

매달리기와 끌어올리기는 `ChainConstraint.IsHanging`과 `ChainPull.IsPulling`을 쓸 수 있다. 맞기처럼 한 번 일어나는 동작은 3장의 발차기처럼 RPC로 알린다.

## 6. 구현 상태

| 항목 | 상태 |
|---|---|
| 대기, 달리기, 점프, 낙하 | 검증 완료. 두 화면에서 같은 동작을 확인했다 ([PR #120](https://github.com/KimJaeSeongJade/mp15-networkproject-03/pull/120)) |
| 캐릭터 11종 교체 | 검증 완료. 11종 모두 네 동작이 재생되고 점프 높이(1.44m)와 충돌 크기가 같았다 |
| 교체한 모델의 동기화 | 검증 완료. 호스트와 클라이언트 2명, 늦은 접속 포함. Distributed Authority 세션은 미검증 |
| 로비에서 경기까지 선택 유지 | 구현 예정 ([#21](https://github.com/KimJaeSeongJade/mp15-networkproject-03/issues/21)) |
| 맞기, 매달리기, 끌어올리기 | 구현 예정 |
| 팀 색 | 구현 예정 |

## 7. 관련 파일

| 파일 | 내용 |
|---|---|
| `Assets/_Project/Scripts/Player/PlayerAnimator.cs` | 파라미터 전달 |
| `Assets/_Project/Scripts/Player/PlayerMovement.cs` | 이동 상태 계산과 공유 (`ShareMoveState`) |
| `Assets/_Project/Scripts/Player/CharacterSelection.cs` | 캐릭터 번호 공유와 모델 교체 |
| `Assets/_Project/Data/Player/CharacterCatalog.asset` | 캐릭터 이름과 모델 목록 |
| `Assets/_Project/Art/Characters/AC_Player.controller` | 상태와 전환 |
| `Assets/_Project/Art/Characters/Kick.fbx` | 발차기 클립 |
| `Assets/_Project/Scripts/Player/BasicAttack.cs` | 발차기 재생 요청과 판정 |
| `Assets/Imports/HighKing/Characters/Shared/Animations/HK_Animations.fbx` | 공용 클립 (Git 제외) |
