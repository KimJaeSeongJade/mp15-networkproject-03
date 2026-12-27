---
name: blender
description: Unity 게임용 3D 에셋을 Blender로 제작·수정·자동화할 때 사용한다. Blender Python(bpy) 스크립트 실행, Blender MCP 활용, 모델링·메시 편집·분리·병합, Pivot/Origin 설정, Transform·Scale·Rotation 정규화, 실제 크기·Unity Unit 관리, Blender↔Unity 좌표계 검증, UV·Material, Rigging·Animation, LOD·최적화, 캐릭터·환경·Modular Asset 제작, FBX·glTF Export와 Unity Import 호환성 검증을 포함한다.
argument-hint: "ArtSource/Props/Crate.blend"
disable-model-invocation: false
---

# Blender 에셋 작업 (Unity 대상)

> 경로·이름 규칙·스케일·폴리곤 예산 등 프로젝트가 정한 값이 `CLAUDE.md`·`.claude/project-config.md`에 있으면 따른다. 없으면 이 문서의 기본값을 쓰고, 경로처럼 판단이 필요한 값은 사용자에게 확인한다.
> 상세 규칙은 아래 "참조 파일"에 나눠 두었다. **해당 작업에 도달했을 때만** 읽는다.

## 1. 작업 원칙
- **Unity에서 어떻게 쓰일지 먼저 정한다:** 용도(캐릭터 / 환경 / Modular / Prop / FX), 배치 방식(Prefab, 타일 스냅, 런타임 생성), 애니메이션 여부, 대상 플랫폼과 폴리곤 예산. 모르면 질문한다.
- **원본을 보호한다:** 원본 `.blend`·텍스처·FBX를 임의로 삭제하거나 덮어쓰지 않는다. 수정은 사본(`<이름>_wip.blend` 또는 사용자가 정한 이름)에서 하거나, 저장 전에 사용자 확인을 받는다. Export 결과는 새 파일로 만들고 기존 파일을 바꿀 때는 확인을 받는다.
- **파괴적인 작업은 확인 후 실행한다:** Modifier 적용, Transform 적용, 메시 병합·분리 후 저장, Decimate·Remesh, 정점 삭제, UV 재전개, Armature·Weight 변경, 기존 Action 덮어쓰기, Unity `Assets/` 안의 기존 모델 교체. 실행 전에 대상·작업·되돌리는 방법을 한 번에 보여주고 승인받는다.
- **도구를 강제하지 않는다:** 현재 세션에서 실제로 사용 가능한 수단만 쓴다 (2장). 아무것도 없으면 사용자가 Blender에서 실행할 Python 스크립트와 절차를 제공한다. Agent가 Blender·MCP·Add-on을 설치하지 않는다.
- **외부 전송을 하지 않는다:** MCP가 제공하는 외부 에셋 검색·다운로드·AI 생성 기능(예: 에셋 라이브러리, 3D 생성 서비스)은 사용자 승인 없이 쓰지 않는다. 다운로드한 에셋은 라이선스를 확인하고 보고한다.
- **기본 단위와 축:** 1 Blender Unit = 1 m = 1 Unity Unit. Blender는 Z-up 오른손 좌표계, Unity는 Y-up 왼손 좌표계다. Export 설정으로 변환하고, 결과를 검증한다 (`references/unity-export.md`).

## 2. 도구 선택 (사용 가능한 것을 확인한 뒤)
| 순서 | 수단 | 확인 방법 | 적합한 작업 |
|---|---|---|---|
| 1 | **Blender MCP** (팀원이 개인 설치) | 세션 도구 목록에 `mcp__blender__*` 등 Blender 도구가 있는지 확인 | 열린 Blender 장면 조회, 대화형 모델링·편집, 스크린샷으로 확인 |
| 2 | **Blender CLI + Python** (background) | `blender --version` 또는 아래 기본 경로 | 일괄 검증·Export, 재현 가능한 자동화, CI 친화 |
| 3 | **스크립트 제공** | — | 위 수단이 없을 때. 사용자가 Blender Scripting 탭에서 실행 |

- MCP 도구가 임의 Python 실행(예: `execute_blender_code`)을 제공하면, 실행할 코드를 먼저 보여주고 파괴적 작업이면 승인받는다. 장면 조회처럼 읽기 전용 코드는 바로 실행해도 된다.
- CLI는 원본을 바꾸지 않도록 읽기 전용 검사나 "새 파일로 Export"에만 쓰고, 저장(`save_mainfile`)은 승인 후에만 한다.
  ```bash
  blender --background <file.blend> --python <script.py> -- <script args>
  ```
  Blender 실행 파일 기본 경로: Windows `C:\Program Files\Blender Foundation\Blender <버전>\blender.exe`, macOS `/Applications/Blender.app/Contents/MacOS/Blender`. 실행하지 못했으면 실행했다고 보고하지 않는다.

## 3. 기본 절차
1. **요구 확인:** 대상 에셋, 용도, 실제 크기(m), Pivot 위치, 애니메이션 여부, 출력 형식(FBX / glTF), 출력 위치를 정한다.
2. **원본 확인 (읽기 전용):** 파일 위치, 오브젝트 구성, 현재 치수·Transform·Modifier·Material·UV·Armature 상태를 조회한다.
3. **계획 제시:** 바꿀 내용, 파괴적 작업 여부, 저장 방식(사본/덮어쓰기), Export 설정을 짧게 보여준다. 파괴적 작업이 있으면 승인받는다.
4. **작업:** `references/modeling-pipeline.md`의 해당 장을 따른다.
5. **Export:** `references/unity-export.md`의 설정으로 새 파일에 Export한다.
6. **검증:** 아래 4장 체크리스트. Unity 쪽 확인이 가능하면(Unity MCP 등) Import 결과까지 확인하고, 아니면 사용자에게 확인 항목을 제시한다.
7. **보고:** 변경·생성 파일, 원본 보존 여부, Export 설정, 검증 결과(실행/미실행)를 최종 응답으로 보고한다. 작업 기록용 Markdown을 만들지 않는다.

## 4. 검증 체크리스트 (Export 전후)
- [ ] 치수가 의도한 실제 크기(m)와 일치한다 (예: 문 높이 2.0~2.2 m, 캐릭터 키 프로젝트 기준)
- [ ] 오브젝트 Scale이 (1, 1, 1), Rotation이 (0, 0, 0)으로 적용되어 있다 (Armature·의도한 회전 예외는 보고)
- [ ] 음수 Scale이 없다 (Normal 뒤집힘 원인)
- [ ] Origin(Pivot)이 Unity 배치 방식에 맞는 위치에 있다
- [ ] Normal이 바깥을 향하고, 불필요한 중복 정점·비다양체(non-manifold)가 없다
- [ ] UV0가 있고 텍스처가 필요한 메시는 UV가 겹치지 않거나 의도한 겹침이다. Lightmap이 필요하면 UV1 또는 Unity `Generate Lightmap UVs` 사용 여부를 정했다
- [ ] Material 슬롯 수와 이름이 의도와 같다 (Unity에서 Material로 매핑됨)
- [ ] 폴리곤 수가 예산 안에 있다. LOD가 있으면 `_LOD0`, `_LOD1` … 이름 규칙을 지켰다
- [ ] Rig가 있으면 뼈 이름·계층이 유지되고, Action 이름이 Unity Clip 이름으로 쓰일 수 있다
- [ ] Export 결과를 Unity에서 열었을 때 Transform이 Rotation (0,0,0)·Scale (1,1,1)이고, 앞쪽이 Unity +Z를 향한다 (확인 못 했으면 미검증)
- [ ] 원본 파일이 보존되었고, 덮어쓴 파일이 있다면 승인받은 것이다

## 5. 참조 파일
경로는 이 스킬 디렉터리(`.claude/skills/blender/`) 기준이다.

| 파일 | 읽는 시점 |
|---|---|
| `references/unity-export.md` | 좌표계·단위·스케일, FBX·glTF Export 설정, Unity Import Settings 확인 |
| `references/modeling-pipeline.md` | 메시 편집·분리·병합, Pivot, Transform 정규화, UV·Material, Rigging·Animation, LOD·최적화, 캐릭터·환경·Modular 기준 |

## 6. Unity 쪽 연계
- Export 결과를 Unity `Assets/` 아래 어디에 둘지는 프로젝트 폴더 구조(`unity-guidelines.md` 2장)를 따르고, 기존 모델을 교체하면 `.meta`(GUID)가 유지되도록 **같은 경로·같은 파일명으로 덮어쓰기**가 필요하다. 이 경우 반드시 승인받고, 교체 후 Prefab·Animator 참조가 유지되는지 확인한다 (`unity-guidelines.md` 3장).
- 원본 `.blend`를 `Assets/` 안에 두지 않는 것을 기본으로 한다 (Unity의 `.blend` 직접 Import는 모든 팀원·빌드 머신에 Blender 설치가 필요하다). 프로젝트가 다르게 정했으면 따른다.
- 대용량 바이너리(`.blend`, `.fbx`, `.glb`, 텍스처)는 `.gitattributes`에 따라 Git LFS로 저장된다. 용량을 아끼려면 큰 원본을 자주 커밋하지 않는다. `.gitattributes` 변경은 팀 승인 후에만 한다.
