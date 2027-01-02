---
title: 보이는 사슬 구현 구조
aliases:
  - 에너지 사슬
  - ChainView
tags:
  - high-king
  - chain
  - rendering
---

# 보이는 사슬 구현 구조

짝과 이어진 에너지 사슬이 화면에 어떻게 그려지는지 설명한다. 사슬이나 이펙트를 다루는 개발자를 위한 문서다. 관련 Issue는 [#22](https://github.com/KimJaeSeongJade/mp15-networkproject-03/issues/22)이다.

> [!NOTE]
> **한눈에 보기**
> - **거리 제한은 `ChainConstraint`, 보이는 모양은 `ChainView`** 가 맡는다. 모양은 움직임에 영향을 주지 않는다.
> - `LineRenderer`가 점 32개를 이어 선을 그리고, `ChainEnergy` Material이 빛나는 느낌을 낸다.
> - **사슬 모양은 네트워크로 보내지 않는다.** 각 화면이 두 캐릭터의 위치를 보고 직접 그린다.

![두 캐릭터 사이에 하늘색 에너지 사슬이 일렁이는 실제 화면](images/chain-view-slack.png)

*거리 3m, 완전히 느슨한 상태. Test Scene에서 실제 플레이어 Prefab으로 실행한 화면이다.*

## 1. 왜 에너지 사슬인가

`ChainConstraint`는 두 사람의 **직선 거리**만 제한하고 지형은 보지 않는다. 그래서 한 명이 매달리면 사슬이 바닥을 그대로 통과한다. 쇠사슬이라면 어색하지만, 에너지 줄기라면 연출로 받아들일 수 있다.

| | 에너지 사슬 (선택) | 모서리에서 꺾이는 물리 사슬 |
|---|---|---|
| 바꿀 코드 | 표시용 `ChainView` 추가 | 거리 제한, 매달림 판정, 끌어올리기까지 수정 |
| 네트워크 | 동기화할 것이 없다 | 기기마다 짝의 위치가 조금씩 달라 꺾이는 점이 어긋날 수 있다 |
| 포기하는 것 | 사슬이 모서리에 걸리는 물리적인 재미 | 지금의 단순한 구조와 조작감 |

## 2. 구성

`[Player] Temp_Move-Look` Prefab의 **루트**에 함께 붙어 있다.

| 구성 요소 | 역할 |
|---|---|
| `ChainConstraint` | 짝(`Partner`)과 현재 사슬 길이(`CurrentLength`)를 알려 준다 |
| `ChainView` | 매 프레임 점의 위치와 색을 계산해 `LineRenderer`에 넣는다 |
| `LineRenderer` | 점을 이어 선을 그린다. 폭 0.1m, 그림자 없음 |
| `ChainEnergy` | 선의 Material. 겹친 색을 더해 밝게 보이게 한다 |

## 3. 그리는 흐름

```mermaid
flowchart TD
    A["LateUpdate"] --> B{"짝이 있고<br/>내가 그릴 차례인가"}
    B -->|아니오| C["선을 끈다"]
    B -->|예| D["거리로 팽팽한 정도를<br/>0~1로 계산한다"]
    D --> E["점 32개의 위치"]
    D --> F["선의 색"]
    E --> G["LineRenderer"]
    F --> G
```

`LateUpdate`에서 그리는 이유는 캐릭터가 모두 움직인 뒤의 위치를 쓰기 위해서다. 먼저 그리면 선이 몸보다 늦게 따라온다.

### 팽팽한 정도

| 짝과의 거리 (길이 6m 기준) | 팽팽한 정도 | 모양 | 색 |
|---|---|---|---|
| 3m 이하 (길이의 50%) | 0 | 가장 크게 일렁인다 | `Slack Color` |
| 3~6m | 0에서 1로 커진다 | 점점 곧아진다 | 두 색을 섞는다 |
| 6m 이상 | 1 | 직선 | `Taut Color` |

기준은 고정된 6m가 아니라 `CurrentLength`다. 짝을 끌어올려 사슬이 짧아지면 기준도 함께 줄어든다.

### 물결

- **사슬과 수직인 두 방향**으로만 흔든다. 사슬 방향으로도 흔들면 선이 접힌다.
- 흔들리는 폭에 `sin`을 곱해 **양 끝은 0, 가운데는 최대**가 되게 한다. 그래서 선의 끝이 몸에서 떨어지지 않는다.

### 누가 그리는가

두 캐릭터가 서로를 짝으로 가리키면 선이 두 번 겹쳐 그려질 수 있다. 이때는 `NetworkObjectId`(네트워크 오브젝트마다 붙는 번호)가 **작은 쪽만** 그린다. 한쪽만 짝을 알고 있으면 아는 쪽이 그린다.

## 4. ChainEnergy Material

`Assets/_Project/Art/Effects/ChainEnergy.mat`

| 설정 | 값 | 이유 |
|---|---|---|
| Shader | `Universal Render Pipeline/Particles/Unlit` | 조명을 받지 않고, `LineRenderer`의 색을 반영한다 |
| Surface Type | Transparent | 뒤가 비쳐 보인다 |
| Blending Mode | Additive | 배경에 색을 더해 빛처럼 보인다 |
| Base Color | 흰색, HDR 세기 3 | 선의 색에 곱해 더 밝게 만든다 |

화면의 색은 **`ChainView`의 색 × Material의 Base Color**다. 세기가 3이라 `Slack Color`의 파란색이 화면에서는 하늘색에 가깝게 보인다.

> [!WARNING]
> **Shader를 `Universal Render Pipeline/Unlit`으로 바꾸지 않는다.** 이 Shader는 `LineRenderer`의 색을 쓰지 않아, 느슨할 때와 팽팽할 때의 색 구분이 사라진다.

빛이 주변으로 번지는 효과는 이 Material만으로 나오지 않는다. Scene의 Bloom(밝은 부분을 번지게 하는 후처리)이 필요하며, Test Scene에서는 번짐이 거의 보이지 않았다.

## 5. 모양을 조절할 때

| 바꾸고 싶은 것 | 위치 | 현재 값 |
|---|---|---|
| 느슨할 때의 색 | `ChainView` > Slack Color | (0, 0.6, 1), 투명도 0.5 |
| 팽팽할 때의 색 | `ChainView` > Taut Color | (1, 0.2, 0.8), 투명도 1 |
| 일렁이는 폭 | `ChainView` > Wave Width | 0.25m |
| 일렁이는 속도 | `ChainView` > Wave Speed | 6 |
| 몸에 붙는 높이 | `ChainView` > Attach Height | 0 (캐릭터 가운데) |
| 선의 굵기 | `LineRenderer` > Width | 0.1m |
| 밝기 | `ChainEnergy` > Base Color의 세기 | 3 |
| 물결의 촘촘함, 점의 수 | `ChainView.cs`의 상수 | 3, 32 |

사슬의 **길이**는 `ChainView`가 아니라 `ChainConstraint`에서 바꾼다.

## 6. 예외 상황

| 상황 | 동작 |
|---|---|
| 짝이 없거나 나갔다 | 선을 끈다 |
| 짝에 `ChainConstraint`가 없다 (움직이지 않는 시험용 짝) | 내가 그린다 |
| 다른 팀의 사슬 | **아직 보이지 않는다.** 지금은 시험용 코드(`PlayerTestStarter`)가 내 캐릭터에만 짝을 지정한다 |

다른 팀의 사슬까지 보이려면 [#24](https://github.com/KimJaeSeongJade/mp15-networkproject-03/issues/24)에서 짝을 연결할 때, 모든 화면에서 **모든 캐릭터에** `SetPartner`를 불러야 한다.

## 7. 구현 상태

| 항목 | 상태 |
|---|---|
| 느슨할 때와 팽팽할 때의 모양과 색 변화 | 검증 완료. 임시 오브젝트와 임시 Material로 2m, 4m, 6m와 수직 6m를 확인했다 |
| 실제 Prefab과 `ChainEnergy`로 표시 | 검증 완료. 호스트 1개에 캐릭터 2명을 띄워 3m 거리에서 확인했다 |
| 서로 짝일 때 한 번만 그리기, 짝이 사라지면 끄기 | 검증 완료. 위와 같은 환경 |
| 호스트와 클라이언트를 따로 띄운 두 화면 | 구현 완료·미검증 |
| 지연 100ms에서의 표시 | 구현 완료·미검증 |
| 다른 팀의 사슬 표시 | 구현 예정 ([#24](https://github.com/KimJaeSeongJade/mp15-networkproject-03/issues/24)) |

## 8. 관련 파일

| 파일 | 내용 |
|---|---|
| `Assets/_Project/Scripts/Chain/ChainView.cs` | 점과 색 계산 |
| `Assets/_Project/Scripts/Chain/ChainConstraint.cs` | 거리 제한, 짝과 현재 길이 |
| `Assets/_Project/Art/Effects/ChainEnergy.mat` | 선의 Material |
| `Assets/_Project/Prefabs/Player/[Player] Temp_Move-Look.prefab` | 컴포넌트가 붙은 플레이어 Prefab |
