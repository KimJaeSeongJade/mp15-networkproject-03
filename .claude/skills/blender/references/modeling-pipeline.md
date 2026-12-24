# 모델링·메시·UV·Rig·LOD 작업 기준 (Unity 대상)

`blender` 스킬 3장 4단계에서 해당 장만 읽는다. 프로젝트가 정한 값(이름 접두사, 텍셀 밀도, 폴리곤 예산, 그리드 크기)이 있으면 따른다. **표시된 파괴적 작업은 SKILL.md 1장의 확인 절차를 거친다.**

## 1. 메시 편집 공통
- 편집 전 오브젝트 구성(Modifier 스택, Shape Key, Vertex Group, UV, Material)을 확인한다. Shape Key·Vertex Group이 있는 메시는 정점 삭제·병합 시 데이터가 깨질 수 있으므로 알린다.
- 정리 작업: Merge by Distance(중복 정점), 비다양체·Loose 정점 확인, Normal 재계산. 결과 정점 수 변화를 보고한다.
- Ngon은 변형되는 부위(관절, 얼굴)에 두지 않는다. 정적 메시는 평면이면 허용한다 (Unity는 Import 시 삼각화한다).
- 보이지 않는 면(바닥에 붙는 아랫면, 벽에 묻힌 면)은 용도를 확인한 뒤 제거를 제안한다.

## 2. 메시 분리·병합 (파괴적)
| 작업 | 방법 | 주의 |
|---|---|---|
| 분리 | Edit Mode `P` → Selection / By Material / By Loose Parts (`bpy.ops.mesh.separate(type=...)`) | 분리된 오브젝트의 Origin은 원본 Origin을 그대로 쓴다 → 분리 후 각자 Origin 재설정 |
| 병합 | Object Mode `Ctrl+J` (`bpy.ops.object.join()`) | **활성 오브젝트**의 Origin·Transform·이름이 남는다. 병합 전에 각 오브젝트의 Transform을 적용한다. Material 슬롯이 합쳐지며 중복 Material이 생길 수 있다 |

- Unity에서 독립적으로 움직이거나(문, 바퀴), 켜고 끄거나, 다른 Material·LOD가 필요한 부분은 분리한다. 항상 같이 움직이는 정적 부분은 Draw Call을 줄이기 위해 병합을 검토한다.
- 분리·병합 결과의 오브젝트 이름은 Unity GameObject 이름이 된다. 이름 규칙을 지킨다 (6장).

## 3. Pivot / Origin
Unity의 Pivot = Blender 오브젝트 Origin이다. Unity에서 배치·회전하는 방식에 맞춘다.

| 에셋 | 권장 Origin |
|---|---|
| 캐릭터, 일반 Prop | 바닥 중앙 (발/바닥면이 Z=0) |
| Modular 벽·바닥 타일 | 프로젝트 그리드 기준점 (바닥 모서리 또는 바닥 중앙, **한 Kit 안에서 통일**) |
| 문, 뚜껑 | 경첩 축 |
| 바퀴, 회전체 | 회전 축 중심 |
| 무기·손에 드는 물체 | 쥐는 위치 (Hand 소켓과 맞출 기준) |

- 설정: 3D Cursor를 기준점에 두고 `Object → Set Origin → Origin to 3D Cursor` (`bpy.ops.object.origin_set(type='ORIGIN_CURSOR')`). 이후 오브젝트를 원점(0,0,0)에 둔다.

## 4. Transform·Scale 정규화 (파괴적)
- 목표: Rotation (0,0,0), Scale (1,1,1), 음수 Scale 없음, 실제 크기(m).
- 크기 조정은 Object Scale로 맞춘 뒤 적용한다. 적용 후 치수(`Dimensions`)를 다시 확인해 보고한다.
- 부모-자식 계층이 있으면 자식의 Transform도 확인한다. Parent의 Scale이 1이 아니면 자식이 Unity에서 다르게 보일 수 있다.
- Armature는 `unity-export.md` 2장의 주의를 따른다.

## 5. UV·Material
- **UV0 (UVMap 첫 번째)**: 텍스처용. **UV1 (두 번째)**: Lightmap용 (겹침 없음, 여백 확보). Lightmap UV를 만들지 않으면 Unity `Generate Lightmap UVs`를 쓴다.
- 텍셀 밀도를 Kit·장면 안에서 통일한다 (예: 환경 512 px/m — 프로젝트 기준 우선). 타일링 텍스처는 UV를 0~1 밖으로 확장할 수 있다.
- UV 재전개(Unwrap)는 기존 텍스처와 맞지 않게 되는 **파괴적 작업**이다. 기존 텍스처가 있으면 확인받는다.
- Material 슬롯 = Unity Material 슬롯(Submesh)이다. 슬롯 수는 Draw Call에 영향을 주므로 필요한 만큼만 둔다. 슬롯 이름을 Unity Material 이름과 맞춘다.
- Blender Principled BSDF 노드 구성은 FBX로 거의 전달되지 않는다. Unity에서 Material을 만들고 텍스처를 연결하는 것을 기본으로 한다.
- 텍스처 채널: Unity Normal Map은 OpenGL(Y+) 방식으로 Blender와 같다. Roughness는 Unity Smoothness(= 1 − Roughness)로 바꿔야 하며, 렌더 파이프라인에 따라 채널 묶음이 다르다 (Built-in/URP Lit: Metallic 맵 R=Metallic, A=Smoothness / HDRP: Mask Map R=Metallic, G=AO, B=Detail, A=Smoothness). 프로젝트 파이프라인을 확인한다 (`unity-guidelines.md` 3장).

## 6. 이름 규칙
- 영문·숫자·`_`만 쓴다. 공백·한글·특수문자를 쓰지 않는다 (Unity 경로·스크립트 참조 문제 방지).
- 프로젝트 접두사가 있으면 따른다 (예: `SM_` 정적 메시, `SK_` Skinned 메시, `A_` 애니메이션, `M_` Material, `T_` 텍스처). 없으면 의미가 드러나는 이름을 쓴다.
- 파일명과 주 오브젝트 이름을 일치시킨다 (`SM_Crate.fbx` ↔ `SM_Crate`).

## 7. Rigging·Animation
- Rig 전에 메시 Transform을 정규화하고 Armature는 원점, Scale 1에서 시작한다.
- 뼈 이름은 좌우 대칭 규칙(`.L`/`.R` 또는 `_L`/`_R`)을 통일한다. Unity Humanoid 자동 매핑이 잘 되도록 Hips → Spine → Chest → Neck → Head, UpperArm/LowerArm/Hand, UpperLeg/LowerLeg/Foot 계층을 지킨다.
- Humanoid를 쓸 캐릭터는 T-Pose 또는 A-Pose를 Rest Pose로 둔다.
- 제어용 뼈(IK 타깃, Pole)는 Deform을 끄고 Export에서 `Only Deform Bones`로 제외한다. 단, Deform 뼈가 제어용 뼈의 자식이면 계층이 끊기므로 확인한다.
- Weight 변경, 뼈 추가·삭제·이름 변경은 **파괴적 작업**이다 (기존 Animation·Unity Avatar 매핑에 영향).
- Animation: Action 하나 = Clip 하나. 이름은 동작을 나타내게 (`Idle`, `Run`, `Attack_01`). 프로젝트 프레임레이트(예: 30 fps)를 통일한다. Root Motion을 쓰면 Root 뼈 이동을 명확히 한다. 기존 Action을 덮어쓰지 않는다.
- Shape Key(Blend Shape)는 FBX로 전달된다. Unity Import에서 `Import BlendShapes`를 확인한다.

## 8. LOD·최적화
- Unity는 FBX 안의 메시 이름이 `_LOD0`, `_LOD1`, `_LOD2` … 로 끝나면 Import 시 LOD Group을 자동으로 만든다. 같은 부모 아래에 두고 같은 Origin을 쓴다.
- LOD 생성은 사본에서 한다 (Decimate Modifier, Collapse). 기본 목표: LOD1 ≈ 50%, LOD2 ≈ 25% 삼각형 (프로젝트 기준 우선). 실루엣과 UV 경계가 무너지지 않는지 확인한다.
- 최적화 순서: 보이지 않는 면 제거 → 불필요한 Edge Loop 제거 → Material 슬롯 통합(아틀라스) → Decimate. 각 단계 전후 삼각형 수를 보고한다.
- Decimate·Remesh 적용은 **파괴적 작업**이다. 원본 메시(LOD0)를 보존한다.

## 9. 에셋 유형별 기준
| 유형 | 핵심 기준 |
|---|---|
| 캐릭터 | 실제 키, 바닥 중앙 Origin, 정면 -Y, Rest Pose, 뼈 계층·이름, 폴리곤 예산, 얼굴·관절 토폴로지 |
| 환경 | 텍셀 밀도 통일, Lightmap UV, 보이지 않는 면 제거, 큰 메시는 분할(Culling), Static 배치 고려 |
| Modular Asset | 그리드 배수 치수(예: 1/2/4 m), Kit 안 Origin 통일, 이음새 정점 위치 일치, 스냅 테스트(인접 배치 시 틈·겹침 없음) |
| Prop | 바닥 중앙 Origin, 단순 Collider용 메시가 필요하면 `<이름>_Collider` 별도 메시 (Unity에서 MeshCollider/Primitive로 사용) |
