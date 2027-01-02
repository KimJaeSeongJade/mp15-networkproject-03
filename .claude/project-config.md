<!--
프로젝트 고유 설정 (팀 공용, Git으로 공유)
- 자동 로드되지 않는다. 규칙·스킬이 필요한 시점에 직접 읽는다.
- "미정"은 아직 팀이 정하지 않은 값이다. Agent는 추측해서 채우지 않고 사용자에게 묻는다.
- 인증 토큰·비밀번호·API 키를 쓰지 않는다. Firebase 앱 설정 파일(`Assets/google-services.json`)은 예외이고, 서비스 계정 키는 금지다. 팀원 이름·GitHub 로그인은 공개되므로 동의받고 적고, 이메일은 적지 않는다.
-->

# 프로젝트 설정

## Git / GitHub
| 항목 | 값 |
|---|---|
| 저장소 | `KimJaeSeongJade/mp15-networkproject-03` (공개) |
| 배포 브랜치 | `main` (항상 실행되는 버전) |
| 통합 브랜치 | `develop` (기본 작업 기준, PR 대상) |
| 작업 브랜치 | `feature/<Issue번호>-<영문-kebab>`, 버그는 `fix/<Issue번호>-<영문-kebab>` |
| Issue 없는 설정·문서 정리, Main Scene 배치 | `chore/<영문-kebab>`, `docs/<영문-kebab>` |
| 병합 전략 | 작업 브랜치 → `develop`, `develop` → `main` 모두 **Create a merge commit** |
| PR 승인 | 1명 |
| Issue 라벨 | `enhancement`(기능·개선) / `bug` / `documentation` |
| 커밋 scope | `network`, `player`, `chain`, `items`, `capture`, `room`, `ui`, `account`, `art`, `unity` |
| CI | 없음 |

## 기술 스택
| 항목 | 값 | 상태 |
|---|---|---|
| Unity | `6000.3.9f1` (6.3 LTS). 네 명 모두 같은 버전을 설치한다. `ProjectSettings/ProjectVersion.txt`가 기준 | 확정 |
| 대상 플랫폼 | Windows PC | 확정 |
| 네트워크 | Netcode for GameObjects `2.14.0` (3.x로 올리지 않는다) + Multiplayer Services `2.6.0`, **Distributed Authority** | 확정 (시험 필요) |
| 사슬 | 각자 자기 캐릭터를 움직이고 짝과의 거리 제한을 로컬에서 계산 | 확정 (시험 필요) |
| 로그인 | Firebase Authentication 이메일 로그인. Firebase Unity SDK `14.3.0`(Auth, Database)을 각자 가져온다 (`docs/team-workflow.md` 3장) | 확정 (시험 필요) |
| 기록 저장 | Unity Cloud Save `3.4.2` | 확정 (시험 필요) |
| 멀티 테스트 | Multiplayer Play Mode `2.0.2` (한 PC에서 최대 4명), Multiplayer Tools `2.2.13` (네트워크 상태 확인) | 확정 |
| 비동기 처리 | UniTask `2.5.12` (Git URL 패키지, 버전 고정) | 확정 |
| Editor 자동화 | Unity CLI와 Unity 패키지 `com.unity.pipeline` `1.1.0` (버전 고정, 아래 참고) | 확정 |
| 카메라 | Cinemachine `3.1.8` | 확정 |
| 맵 시안 | ProBuilder `6.1.4` | 확정 |
| UI 글자 | TextMeshPro. 기본 파일은 `Assets/TextMesh Pro/`에 있다. 다시 가져오거나 옮기지 않는다. 글꼴은 `Assets/_Project/Art/Fonts/`의 `UI_Body SDF`(본문, 기본값)와 `UI_Title SDF`(제목)를 쓴다. 자주 쓰는 한글 2,350자만 들어 있다. 없는 글자(드문 한글, 한자, 기호, 이모지)는 실행할 때 `UIFallbackFonts`가 Windows 글꼴로 보여 준다 | 확정 |
| 레이어 | `Player`, `Ground`, `Item`, `CaptureZone` | 확정 |
| 렌더 파이프라인 | URP | 확정 |

- **확정 (시험 필요)**: 이 방식으로 만들되, 작은 시험을 먼저 통과한 뒤 큰 구조를 만든다. 시험에 실패하면 임의로 바꾸지 말고 결과와 대안을 팀에 알린다.
- Firebase Unity SDK는 데스크톱을 Unity Editor 개발용으로만 공식 지원한다. **Windows 빌드에서 로그인이 되는지** 먼저 확인한다. 안 되면 Firebase Auth REST API로 이메일 로그인을 유지한다.
- Firebase 로그인과 Unity 서비스(세션, Cloud Save)의 계정은 Unity Authentication의 OpenID Connect로 연결한다. 같은 시험에서 확인한다.
- 호스트 이어받기가 안 되면 "호스트가 나가면 경기를 끝내고 로비로 이동"을 대안으로 삼는다.
- Firebase 앱 설정 파일은 원본 `Assets/google-services.json`만 저장소에 올려 함께 쓴다. `google-services-desktop.json`은 Unity가 원본에서 다시 만들므로 올리지 않는다. **서비스 계정 키는 절대 올리지 않는다.** SDK는 커밋하지 않고 네 명이 같은 버전을 각자 가져온다 (`docs/team-workflow.md` 3장).
- Unity CLI(`unity` 명령)는 PC에 설치하는 실행 도구이고, `com.unity.pipeline`은 그 명령을 받는 프로젝트 패키지다. 버전은 서로 별개다.
  - 패키지는 `1.1.0`을 유지한다. `1.2.0`은 Unity `6000.3.9f1`에서 컴파일 오류가 난다.
  - CLI를 설치하지 않아도 프로젝트를 열고 개발할 수 있다. 게임 코드와 Prefab은 이 패키지를 쓰지 않는다.
- 패키지 설치는 확정 항목이어도 사용자 승인을 받는다. 위 표의 네트워크 패키지와 Unity Cloud 연결은 이미 들어 있다 (`docs/team-workflow.md` 3장). Firebase는 저장소에 넣지 않는다.

## 문서
| 정보 | 원본 |
|---|---|
| 게임 규칙·기획, 기능 완성 기준 | `docs/spec.md` |
| 팀 작업 방법 (브랜치·Scene) | `docs/team-workflow.md` |
| 현재 구현 | 소스코드 |
| Agent용 설계 문서 | `docs/agent/` (필요할 때만 만든다) |
| 할 일·일정·진행 상황 | GitHub Issue와 [프로젝트 보드](https://github.com/users/swchoi-dev/projects/3) (비공개) |
| 다이어그램 | `docs/diagrams/` (요청받았을 때만 만든다) |

일정, 마감, 작업 순서는 문서에 적지 않는다. Issue와 프로젝트 보드에서 관리한다.

문서는 최소한으로 둔다. 새 문서보다 `docs/spec.md` 갱신을 우선한다.

## Unity
| 항목 | 값 |
|---|---|
| Unity 프로젝트 위치 | 저장소 루트 (`Assets/`, `Packages/`, `ProjectSettings/`가 루트에 있다) |
| 콘텐츠 루트 | `Assets/_Project/` |
| 외부 에셋 | `Assets/Imports/` (수정 금지. `.gitignore` 대상이라 저장소에 올리지 않는다) |
| Blender 원본 | `ArtSource/` (저장소 루트, `Assets/` 밖) |

```text
Assets/_Project/
├── Art/{Characters,Items,Map,UI,Effects,Fonts}    # 모델·텍스처·머티리얼
├── Audio/{BGM,SFX}
├── Data/{Player,Chain,Capture,Items}      # 조절할 수치 (사슬 길이, 아이템 세기 등)
├── Prefabs/{Player,Chain,Capture,Items,Room,Network,Map,UI,Development}    # 기능 단위 Prefab. Main Scene에는 Prefab만 배치한다
├── Scenes/
│   ├── Main/       # Login, Lobby, Room, GameMain (담당자만 수정)
│   ├── JungSeungWon/
│   ├── ChoiSungWon/
│   ├── LeeDongHwi/
│   └── NohSeungHoon/
├── Scripts/{Network,Player,Chain,Items,Capture,Room,UI,Account,Development}    # 안쪽은 나누지 않는다. 스크립트 이름만 보고 역할을 알 수 있게 짓는다. `Development`는 개발·시험 전용이고 정식 게임 코드에서 쓰지 않는다
└── Settings/
```

### 작업자별 Test Scene 매핑 (`unity-guidelines.md` 7장)
| 이름 | GitHub 로그인 | Test Scene 폴더 |
|---|---|---|
| 정승원 | `jatdummy` | `JungSeungWon` |
| 최성원 | `swchoi-dev` | `ChoiSungWon` |
| 이동휘 | `ldgnl22-collab` | `LeeDongHwi` |
| 노승훈 | `Makom64` | `NohSeungHoon` |

GitHub 로그인이 "미정"이면 사용자에게 이름을 물어 폴더를 정하고, 이 표를 채우자고 제안한다.

### Main Scene 담당
| Scene | 담당 |
|---|---|
| `GameMain` (맵), `Login`, `Lobby` | 정승원 |
| `Room` | 이동휘 |

### 코드 담당
| 폴더 (`Scripts/`) | 담당 |
|---|---|
| `Player`, `Chain`, `Capture` | 노승훈 |
| `Network`, `Account` | 최성원 |
| `UI` | 정승원 |
| `Items`, `Room` | 이동휘 |

네트워크·세션은 최성원이 맡는다. 그중 플레이어블 룸, 레디, 게임 시작 조건만 이동휘가 맡는다. 네트워크 동작이 바뀌는 PR은 최성원이 확인하고, 최성원의 PR은 다른 팀원이 확인한다 (경계는 `project-network.md` 7장).

아트는 각자 맡은 기능의 것을 맡는다. 담당을 바꾸면 두 표를 고친다. 다른 사람 담당 코드를 고쳐야 하면 계획에 적고 승인받는다.
