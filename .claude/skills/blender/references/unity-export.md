# Blender → Unity: 좌표계·단위·Export·Import

`blender` 스킬 3장 5~6단계에서 읽는다. 값은 기본 권장값이며 프로젝트가 다르게 정하면 그 값을 따른다. Blender·Unity 버전에 따라 옵션 이름이 다를 수 있으므로, 결과는 항상 Unity에서 확인한다 (확인하지 못했으면 미검증으로 보고).

## 1. 좌표계와 단위
| 항목 | Blender | Unity |
|---|---|---|
| 위쪽 축 | +Z | +Y |
| 손 방향 | 오른손 좌표계 | 왼손 좌표계 |
| 앞쪽 (관례) | 모델 정면이 **-Y**를 향하게 (Front 뷰에서 보이는 면) | 정면이 **+Z** (`transform.forward`) |
| 단위 | 1 BU = 1 m (Metric, Unit Scale 1.0) | 1 Unit = 1 m |

- Blender 장면 설정: Scene Properties → Units → Unit System `Metric`, Unit Scale `1.0`, Length `Meters`. Unit Scale이 1이 아니면 Export 크기가 달라진다 .
- 정면 방향: 모델 정면을 Blender -Y로 두고 아래 FBX 설정(Forward `-Z`, Up `Y`)으로 Export하면 Unity에서 정면이 +Z를 향한다.
- 실제 크기로 만든다. 참고 치수(프로젝트 기준이 우선): 성인 캐릭터 1.7~1.8 m, 문 2.0~2.2 m × 0.9~1.0 m, 계단 한 단 0.15~0.2 m, 천장 2.5~3.0 m.

## 2. Export 전 정리
1. 대상 오브젝트만 선택한다 (Camera·Light·참조용 오브젝트 제외).
2. Transform 적용: Rotation·Scale을 적용해 Rotation (0,0,0), Scale (1,1,1)로 만든다 (`Ctrl+A` → Rotation & Scale, `bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)`). **파괴적 작업이므로 원본 보호 원칙(SKILL.md 1장)을 따른다.**
   - 음수 Scale은 적용 후 Normal을 다시 계산한다 (`Mesh → Normals → Recalculate Outside`).
   - Armature는 Skinning 전에 Armature 오브젝트 Scale을 1로 적용해야 한다. Skinning 후 적용하면 Weight·Pose가 틀어질 수 있으므로 사용자에게 확인한다.
3. Location은 Pivot 정책에 따라 원점(0,0,0)에 둔다 (단일 에셋 Export 시).
4. Modifier: FBX 기본 설정(`Apply Modifiers`)은 Export 시 Modifier를 적용한 결과를 내보내며 원본은 바뀌지 않는다. Armature Modifier는 적용하지 않는다.
5. Normal Map을 Bake했다면 Bake 때와 같은 삼각화를 쓰도록 Triangulate Modifier를 유지하거나 Export 전에 삼각화한다.

## 3. FBX Export 설정 (기본 권장)
| 옵션 (Blender UI) | Python 인자 | 정적 메시 | Rig·Animation |
|---|---|---|---|
| Limit to: Selected Objects | `use_selection` | ✔ | ✔ |
| Object Types | `object_types` | Mesh, Empty | Mesh, Armature, Empty |
| Scale | `global_scale` | 1.0 | 1.0 |
| Apply Scalings | `apply_scale_options` | `FBX Units Scale` | `FBX Units Scale` |
| Forward / Up | `axis_forward` / `axis_up` | `-Z` / `Y` | `-Z` / `Y` |
| Apply Unit | `apply_unit_scale` | ✔ | ✔ |
| Use Space Transform | `use_space_transform` | ✔ | ✔ |
| Apply Transform (실험적) | `bake_space_transform` | ✔ | ✘ (아래 참고) |
| Apply Modifiers | `use_mesh_modifiers` | ✔ | ✔ |
| Smoothing | `mesh_smooth_type` | `Face` | `Face` |
| Tangent Space | `use_tspace` | Normal Map 사용 시 ✔ | 동일 |
| Add Leaf Bones | `add_leaf_bones` | — | ✘ |
| Only Deform Bones | `use_armature_deform_only` | — | ✔ (제어용 뼈 제외) |
| Primary / Secondary Bone Axis | `primary_bone_axis` / `secondary_bone_axis` | — | `Y` / `X` |
| Bake Animation | `bake_anim` | ✘ | ✔ |
| NLA Strips / All Actions | `bake_anim_use_nla_strips` / `bake_anim_use_all_actions` | — | 프로젝트 방식에 맞게 (아래 참고) |
| Path Mode / Embed Textures | `path_mode` / `embed_textures` | `Auto` / ✘ | `Auto` / ✘ |

- **Apply Transform(`bake_space_transform`)**: 정적 메시는 켜면 Unity에서 Rotation (0,0,0)·Scale (1,1,1)로 들어온다. Armature·Animation이 있으면 뼈 방향·애니메이션이 틀어질 수 있어 끈다. 끄면 Unity에서 Root에 X -90° 회전이 생길 수 있는데, Unity Model Import Settings의 **Bake Axis Conversion**을 켜서 보정한다.
- **Animation 분리**: Action 하나 = Unity Clip 하나가 기본이다. `All Actions`는 파일의 모든 Action을 내보내므로 불필요한 Action이 없는지 먼저 확인한다. Unity에서 Clip 이름은 `<Armature 이름>|<Action 이름>` 형태로 들어올 수 있다.
- Texture는 FBX에 포함하지 않고 Unity 프로젝트에 별도 파일로 둔다.

## 4. glTF (GLB) Export
- PBR Material 정보가 FBX보다 잘 보존된다. 단, Unity에서 glTF를 Import하려면 glTF 패키지(예: glTFast)가 필요하다. **패키지 추가는 승인 사항**이므로 프로젝트가 이미 쓰고 있을 때만 기본 형식으로 쓴다.
- 설정: Format `glTF Binary (.glb)`, Include `Selected Objects`, Transform `+Y Up` ✔, Data → Mesh `Apply Modifiers` ✔, Animation 필요 시 ✔ (`bpy.ops.export_scene.gltf(export_format='GLB', use_selection=True, export_yup=True, export_apply=True)`).

## 5. Unity Import Settings 확인 항목
Model Import Settings (Inspector)에서 확인한다. 기존 에셋의 설정을 바꾸면 Prefab·Animator 참조에 영향이 있을 수 있으므로 변경은 승인 후 한다.

| 탭 | 항목 | 기본 권장 |
|---|---|---|
| Model | Scale Factor | 1 |
| Model | Convert Units | ✔ (Blender 설정 3장과 함께 Scale 1 결과 확인) |
| Model | Bake Axis Conversion | Rig 에셋에서 Root 회전이 남을 때 ✔ |
| Model | Import Cameras / Lights | ✘ |
| Model | Read/Write | 런타임 메시 접근이 필요할 때만 ✔ |
| Model | Mesh Compression / Optimize Mesh | 프로젝트 기준 |
| Model | Normals / Tangents | Import / Calculate Mikktspace |
| Model | Generate Lightmap UVs | Lightmap 대상이고 UV1을 만들지 않았을 때 ✔ |
| Rig | Animation Type | 정적 None, 일반 Rig Generic, 사람형 리타게팅 Humanoid |
| Animation | Import Animation | 애니메이션이 있을 때만 ✔. Clip 이름·Loop Time 확인 |
| Materials | Material Creation / Location | 프로젝트 방식 (Material은 Unity에서 관리하는 것을 기본으로) |

**Import 후 확인:** Scene에 배치했을 때 Transform이 Rotation (0,0,0)·Scale (1,1,1), 정면이 +Z, 크기가 Unity 기본 Cube(1 m)와 비교해 맞는지, Normal·UV·Material 슬롯, LOD Group 생성, Avatar 설정 오류가 없는지 확인한다. Unity MCP 등으로 직접 확인할 수 없으면 이 목록을 사용자에게 확인 항목으로 제시한다.
