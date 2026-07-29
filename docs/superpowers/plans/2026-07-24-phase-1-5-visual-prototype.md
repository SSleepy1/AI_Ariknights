# 阶段 1.5：第一天快速视觉原型 Implementation Plan

> **面向自动化执行者：**必须使用 `superpowers:subagent-driven-development`（推荐）或 `superpowers:executing-plans`，按任务逐项执行。步骤使用复选框追踪，不得跳过验证或本地提交。

**目标：**在 4-6 小时内生成一个可重复构建的低模工业塔防视觉原型，包括 8×6 地图、6 名可辨识 Agent、6 类敌人、正式斜俯视相机、基础 URP 材质和固定验收截图。

**架构：**Blender Python 脚本负责生成源模型、保存主 `.blend`、导出独立 FBX 和渲染资产总览；Unity Editor Builder 负责创建共享材质、导入后的模型验收、组装 `ArtReview.unity` 和保存固定游戏视角。灰盒只进入 Prefab 的 `VisualRoot`，不承载战斗规则，后续最终模型可以无代码替换。

**技术栈：**Blender + `bpy`、Blender MCP `localhost:9876`、Unity 2022.3.57f1c2、URP 14、Unity Editor API、UnitySkills REST、Git 本地提交。

---

## 0. 前置条件与范围

执行本计划前必须完成阶段 1：`Bastion.Core`、`Bastion.Gameplay`、`Bastion.Runtime`、Bootstrap 场景和固定 Tick 已存在且编译通过。

本阶段只做视觉原型，不实现：

- 骨骼、蒙皮和最终动画。
- UV 精修、独立角色贴图或复杂 Shader Graph。
- 战斗部署、索敌、攻击、阻挡或技能逻辑。
- 第三方模型、动画、音频或许可下载。
- 最终 Prefab 战斗组件。
- 三套独立关卡环境。

本阶段模型属于自制资产，不需要第三方署名，但仍要在来源清单中标记为 `Original`。

## 1. 文件结构

```text
ArtSource/
  .gitignore
  Blender/
    Shared/build_visual_prototype.py
    Shared/VisualPrototype.blend
    Shared/visual-prototype-build.json
  Licenses/asset-sources.json

Assets/Bastion/Art/
  Models/Environment/Prototype/
    ENV_Tile_Ground.fbx
    ENV_Tile_Road.fbx
    ENV_Tile_HighGround.fbx
    ENV_Wall.fbx
    ENV_Entry.fbx
    ENV_Goal.fbx
  Models/Characters/Prototype/
    CHR_Pathfinder.fbx
    CHR_Reclaimer.fbx
    CHR_Bulwark.fbx
    CHR_Skywatch.fbx
    CHR_Arcweaver.fbx
    CHR_Lifeline.fbx
  Models/Enemies/Prototype/
    ENM_Drifter.fbx
    ENM_Rusher.fbx
    ENM_Ironhide.fbx
    ENM_Wasp.fbx
    ENM_Bombardier.fbx
    ENM_Siegebreaker.fbx
  Materials/Prototype/
  Prefabs/Prototype/

Assets/Bastion/Editor/
  Bastion.Editor.asmdef
  Art/VisualPrototypeCatalog.cs
  Art/VisualPrototypeBuilder.cs

Assets/Bastion/Runtime/Art/
  PrototypeHover.cs

Assets/Bastion/Scenes/ArtReview.unity

docs/progress/images/
  phase-1-5-blender-overview.png
  phase-1-5-unity-game-view.png
```

## 2. 固定命名与颜色

Unity Builder 和 Blender 脚本共享以下稳定 ID，不得在一侧单独改名：

| ID | Unity 颜色（线性输入前的 RGB 0-1） |
|---|---|
| `Pathfinder` | `(0.95, 0.42, 0.12)` |
| `Reclaimer` | `(0.78, 0.58, 0.18)` |
| `Bulwark` | `(0.20, 0.34, 0.48)` |
| `Skywatch` | `(0.68, 0.82, 0.92)` |
| `Arcweaver` | `(0.08, 0.72, 0.88)` |
| `Lifeline` | `(0.12, 0.72, 0.52)` |
| `EnemyLight` | `(0.48, 0.10, 0.12)` |
| `EnemyHeavy` | `(0.24, 0.07, 0.09)` |
| `Ground` | `(0.18, 0.21, 0.24)` |
| `Road` | `(0.25, 0.27, 0.29)` |
| `HighGround` | `(0.13, 0.17, 0.21)` |
| `EmissionCyan` | `(0.02, 0.65, 0.88)` |

## 3. 任务清单

### 任务 1：准备美术目录、忽略规则和来源清单

**文件：**

- 创建：`ArtSource/.gitignore`
- 创建：`ArtSource/Licenses/asset-sources.json`
- 创建：`ArtSource/Blender/Shared/build_visual_prototype.py`

- [ ] **步骤 1：创建 ArtSource 局部忽略规则**

创建 `ArtSource/.gitignore`：

```gitignore
# Blender temporary files
*.blend1
*.blend2
*.blend@
*.blend@*
__pycache__/
```

不要修改根 `.gitignore`。当前根文件已有不属于本计划的工作区差异，局部忽略文件可以避免混入该差异。

- [ ] **步骤 2：创建原创资产来源清单**

```json
{
  "schemaVersion": 1,
  "assets": [
    {
      "id": "visual-prototype-2026-07-24",
      "name": "Project Bastion Visual Prototype",
      "author": "Project Bastion Team",
      "sourceUrl": null,
      "license": "Original",
      "licenseUrl": null,
      "downloadedAt": null,
      "modified": false,
      "modifications": "Generated from project-owned Blender Python source.",
      "paths": [
        "ArtSource/Blender/Shared/VisualPrototype.blend",
        "Assets/Bastion/Art/Models/Environment/Prototype",
        "Assets/Bastion/Art/Models/Characters/Prototype",
        "Assets/Bastion/Art/Models/Enemies/Prototype"
      ]
    }
  ]
}
```

- [ ] **步骤 3：创建 Blender 构建脚本文件头与路径约束**

创建 `ArtSource/Blender/Shared/build_visual_prototype.py`，先写入：

```python
from pathlib import Path
import json
import math
import bpy

PROJECT_ROOT = Path(__file__).resolve().parents[3]
SOURCE_BLEND = PROJECT_ROOT / "ArtSource/Blender/Shared/VisualPrototype.blend"
BUILD_INFO = PROJECT_ROOT / "ArtSource/Blender/Shared/visual-prototype-build.json"
EXPORT_ROOT = PROJECT_ROOT / "Assets/Bastion/Art/Models"
BLENDER_PREVIEW = PROJECT_ROOT / "docs/progress/images/phase-1-5-blender-overview.png"

ENV_DIR = EXPORT_ROOT / "Environment/Prototype"
CHAR_DIR = EXPORT_ROOT / "Characters/Prototype"
ENEMY_DIR = EXPORT_ROOT / "Enemies/Prototype"

for folder in (SOURCE_BLEND.parent, ENV_DIR, CHAR_DIR, ENEMY_DIR, BLENDER_PREVIEW.parent):
    folder.mkdir(parents=True, exist_ok=True)
```

`PROJECT_ROOT` 从脚本位置推导，工程移动后不需要修改路径。

- [ ] **步骤 4：验证 JSON 和脚本语法**

```powershell
Get-Content -Raw -Encoding UTF8 "ArtSource/Licenses/asset-sources.json" | ConvertFrom-Json | Out-Null
python -m py_compile "ArtSource/Blender/Shared/build_visual_prototype.py"
```

预期：两个命令均退出 0。当前脚本只有路径初始化，尚不执行 Blender API。

- [ ] **步骤 5：本地提交**

```powershell
git add ArtSource/.gitignore ArtSource/Licenses/asset-sources.json ArtSource/Blender/Shared/build_visual_prototype.py
git commit -m "chore: establish visual prototype asset pipeline"
```

不得暂存 `.gitattributes`、`Packages/manifest.json` 或 `ProjectSettings/ProjectVersion.txt` 的既有差异，不得推送。

### 任务 2：实现 Blender 低模生成工具

**文件：**

- 修改：`ArtSource/Blender/Shared/build_visual_prototype.py`

- [ ] **步骤 1：追加场景清理、材质和基础几何函数**

将以下代码追加到路径初始化之后：

```python
COLORS = {
    "Ground": (0.18, 0.21, 0.24, 1.0),
    "Road": (0.25, 0.27, 0.29, 1.0),
    "HighGround": (0.13, 0.17, 0.21, 1.0),
    "Pathfinder": (0.95, 0.42, 0.12, 1.0),
    "Reclaimer": (0.78, 0.58, 0.18, 1.0),
    "Bulwark": (0.20, 0.34, 0.48, 1.0),
    "Skywatch": (0.68, 0.82, 0.92, 1.0),
    "Arcweaver": (0.08, 0.72, 0.88, 1.0),
    "Lifeline": (0.12, 0.72, 0.52, 1.0),
    "EnemyLight": (0.48, 0.10, 0.12, 1.0),
    "EnemyHeavy": (0.24, 0.07, 0.09, 1.0),
    "Cyan": (0.02, 0.65, 0.88, 1.0),
    "Black": (0.025, 0.03, 0.035, 1.0),
}


def clear_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for block in bpy.data.meshes:
        if block.users == 0:
            bpy.data.meshes.remove(block)


def material(name, color, emission=0.0):
    mat = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    mat.diffuse_color = color
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
    bsdf.inputs["Base Color"].default_value = color
    bsdf.inputs["Roughness"].default_value = 0.72
    if emission > 0.0:
        emission_input = bsdf.inputs.get("Emission Color") or bsdf.inputs.get("Emission")
        strength_input = bsdf.inputs.get("Emission Strength")
        if emission_input:
            emission_input.default_value = color
        if strength_input:
            strength_input.default_value = emission
    return mat


def apply_material(obj, mat):
    obj.data.materials.clear()
    obj.data.materials.append(mat)


def add_box(name, location, scale, mat, bevel=0.05):
    bpy.ops.mesh.primitive_cube_add(location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    if bevel > 0.0:
        modifier = obj.modifiers.new("Bevel", "BEVEL")
        modifier.width = bevel
        modifier.segments = 1
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=modifier.name)
    apply_material(obj, mat)
    return obj


def add_cylinder(name, location, radius, depth, mat, vertices=8, rotation=(0.0, 0.0, 0.0)):
    bpy.ops.mesh.primitive_cylinder_add(
        vertices=vertices,
        radius=radius,
        depth=depth,
        location=location,
        rotation=rotation,
    )
    obj = bpy.context.object
    obj.name = name
    apply_material(obj, mat)
    return obj


def join_asset(name, parts):
    bpy.ops.object.select_all(action="DESELECT")
    for part in parts:
        part.select_set(True)
    bpy.context.view_layer.objects.active = parts[0]
    bpy.ops.object.join()
    asset = bpy.context.object
    asset.name = name
    asset.location = (0.0, 0.0, 0.0)
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    return asset


def export_fbx(obj, path):
    bpy.ops.object.select_all(action="DESELECT")
    obj.select_set(True)
    bpy.context.view_layer.objects.active = obj
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=True,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_ALL",
        axis_forward="-Z",
        axis_up="Y",
        add_leaf_bones=False,
        bake_anim=False,
        use_mesh_modifiers=True,
        path_mode="AUTO",
    )
```

- [ ] **步骤 2：追加环境模块生成函数**

```python
def build_environment_asset(name):
    ground = material("MAT_Ground", COLORS["Ground"])
    road = material("MAT_Road", COLORS["Road"])
    high = material("MAT_HighGround", COLORS["HighGround"])
    black = material("MAT_Black", COLORS["Black"])
    cyan = material("MAT_Cyan", COLORS["Cyan"], emission=2.0)

    if name == "ENV_Tile_Ground":
        return join_asset(name, [add_box(name, (0, 0, 0.10), (0.75, 0.75, 0.10), ground)])
    if name == "ENV_Tile_Road":
        return join_asset(name, [add_box(name, (0, 0, 0.08), (0.75, 0.75, 0.08), road)])
    if name == "ENV_Tile_HighGround":
        return join_asset(name, [
            add_box(name + "_Base", (0, 0, 0.375), (0.75, 0.75, 0.375), high),
            add_box(name + "_Top", (0, 0, 0.77), (0.68, 0.68, 0.03), ground, 0.02),
        ])
    if name == "ENV_Wall":
        return join_asset(name, [
            add_box(name + "_Body", (0, 0, 0.75), (0.75, 0.12, 0.75), high),
            add_box(name + "_Stripe", (0, -0.13, 0.55), (0.58, 0.02, 0.08), road, 0.01),
        ])
    if name == "ENV_Entry":
        return join_asset(name, [
            add_box(name + "_Left", (-0.58, 0, 0.75), (0.17, 0.22, 0.75), black),
            add_box(name + "_Right", (0.58, 0, 0.75), (0.17, 0.22, 0.75), black),
            add_box(name + "_Top", (0, 0, 1.42), (0.75, 0.22, 0.12), black),
            add_box(name + "_Glow", (0, -0.23, 0.32), (0.42, 0.02, 0.05), cyan, 0.01),
        ])
    if name == "ENV_Goal":
        return join_asset(name, [
            add_cylinder(name + "_Base", (0, 0, 0.18), 0.60, 0.36, high),
            add_cylinder(name + "_Core", (0, 0, 0.82), 0.28, 1.10, cyan),
            add_box(name + "_ArmA", (0.48, 0, 0.65), (0.18, 0.18, 0.55), black),
            add_box(name + "_ArmB", (-0.48, 0, 0.65), (0.18, 0.18, 0.55), black),
        ])
    raise ValueError(f"Unknown environment asset: {name}")
```

- [ ] **步骤 3：追加 Agent 生成函数**

```python
def build_agent(name, role):
    role_mat = material(f"MAT_{role}", COLORS[role])
    black = material("MAT_Black", COLORS["Black"])
    cyan = material("MAT_Cyan", COLORS["Cyan"], emission=2.0)
    parts = [
        add_cylinder(name + "_LegL", (-0.18, 0, 0.42), 0.11, 0.72, black),
        add_cylinder(name + "_LegR", (0.18, 0, 0.42), 0.11, 0.72, black),
        add_box(name + "_Torso", (0, 0, 1.08), (0.34, 0.22, 0.46), role_mat, 0.08),
        add_cylinder(name + "_Head", (0, 0, 1.68), 0.23, 0.34, role_mat, vertices=8),
        add_box(name + "_Visor", (0, -0.23, 1.69), (0.17, 0.025, 0.06), cyan, 0.01),
    ]

    if role == "Pathfinder":
        parts += [add_box(name + "_Beacon", (0, 0.24, 1.18), (0.18, 0.12, 0.32), role_mat),
                  add_box(name + "_Blade", (0.42, -0.05, 0.95), (0.08, 0.08, 0.42), black)]
    elif role == "Reclaimer":
        parts += [add_box(name + "_Container", (0, 0.29, 1.02), (0.28, 0.13, 0.30), role_mat),
                  add_box(name + "_Cutter", (0.45, -0.12, 1.00), (0.10, 0.06, 0.50), black)]
    elif role == "Bulwark":
        parts += [add_box(name + "_ShoulderL", (-0.42, 0, 1.36), (0.18, 0.28, 0.18), role_mat),
                  add_box(name + "_ShoulderR", (0.42, 0, 1.36), (0.18, 0.28, 0.18), role_mat),
                  add_box(name + "_Shield", (-0.52, -0.20, 1.00), (0.12, 0.38, 0.62), role_mat)]
    elif role == "Skywatch":
        parts += [add_box(name + "_Rifle", (0.38, -0.32, 1.12), (0.07, 0.60, 0.08), black),
                  add_cylinder(name + "_Scope", (0.38, -0.28, 1.25), 0.05, 0.18, cyan, rotation=(math.pi / 2, 0, 0))]
    elif role == "Arcweaver":
        parts += [add_cylinder(name + "_Coil", (0, 0.30, 1.20), 0.25, 0.12, cyan, rotation=(math.pi / 2, 0, 0)),
                  add_cylinder(name + "_Emitter", (0.42, -0.08, 1.08), 0.08, 0.82, role_mat)]
    elif role == "Lifeline":
        parts += [add_box(name + "_MedicalPack", (0, 0.30, 1.15), (0.28, 0.13, 0.35), role_mat),
                  add_box(name + "_Injector", (0.40, -0.20, 1.10), (0.07, 0.34, 0.08), cyan)]
    else:
        raise ValueError(f"Unknown role: {role}")

    return join_asset(name, parts)
```

- [ ] **步骤 4：追加敌人生成函数**

```python
def build_enemy(name, kind):
    light = material("MAT_EnemyLight", COLORS["EnemyLight"])
    heavy = material("MAT_EnemyHeavy", COLORS["EnemyHeavy"])
    black = material("MAT_Black", COLORS["Black"])
    cyan = material("MAT_Cyan", COLORS["Cyan"], emission=2.0)

    if kind == "Wasp":
        return join_asset(name, [
            add_cylinder(name + "_Core", (0, 0, 0.95), 0.28, 0.48, light, vertices=8, rotation=(math.pi / 2, 0, 0)),
            add_box(name + "_WingL", (-0.52, 0, 0.98), (0.36, 0.12, 0.05), black),
            add_box(name + "_WingR", (0.52, 0, 0.98), (0.36, 0.12, 0.05), black),
            add_cylinder(name + "_Eye", (0, -0.26, 0.98), 0.09, 0.05, cyan, vertices=8, rotation=(math.pi / 2, 0, 0)),
        ])

    scale = {
        "Drifter": (0.30, 0.22, 0.42),
        "Rusher": (0.25, 0.18, 0.35),
        "Ironhide": (0.42, 0.31, 0.50),
        "Bombardier": (0.31, 0.23, 0.43),
        "Siegebreaker": (0.60, 0.46, 0.70),
    }[kind]
    mat = heavy if kind in ("Ironhide", "Siegebreaker") else light
    height_scale = 1.35 if kind == "Siegebreaker" else (0.85 if kind == "Rusher" else 1.0)
    parts = [
        add_cylinder(name + "_LegL", (-0.17 * height_scale, 0, 0.38 * height_scale), 0.12 * height_scale, 0.65 * height_scale, black),
        add_cylinder(name + "_LegR", (0.17 * height_scale, 0, 0.38 * height_scale), 0.12 * height_scale, 0.65 * height_scale, black),
        add_box(name + "_Torso", (0, 0, 1.00 * height_scale), scale, mat, 0.08),
        add_cylinder(name + "_Head", (0, 0, 1.55 * height_scale), 0.22 * height_scale, 0.32 * height_scale, mat, vertices=8),
        add_box(name + "_Eye", (0, -0.23 * height_scale, 1.56 * height_scale), (0.15 * height_scale, 0.025, 0.05 * height_scale), cyan, 0.01),
    ]
    if kind == "Rusher":
        parts.append(add_box(name + "_BackFin", (0, 0.25, 1.08), (0.18, 0.08, 0.32), light))
    elif kind == "Ironhide":
        parts += [add_box(name + "_ArmorL", (-0.40, 0, 1.18), (0.18, 0.30, 0.20), heavy),
                  add_box(name + "_ArmorR", (0.40, 0, 1.18), (0.18, 0.30, 0.20), heavy)]
    elif kind == "Bombardier":
        parts += [add_box(name + "_Launcher", (0.42, -0.28, 1.08), (0.11, 0.48, 0.11), black),
                  add_box(name + "_Ammo", (0, 0.28, 1.04), (0.25, 0.12, 0.28), mat)]
    elif kind == "Siegebreaker":
        parts += [add_box(name + "_Ram", (0, -0.58, 1.15), (0.34, 0.46, 0.22), heavy),
                  add_box(name + "_ShoulderL", (-0.60, 0, 1.55), (0.24, 0.40, 0.24), heavy),
                  add_box(name + "_ShoulderR", (0.60, 0, 1.55), (0.24, 0.40, 0.24), heavy)]
    return join_asset(name, parts)
```

- [ ] **步骤 5：追加导出、总览场景和主入口**

```python
def duplicate_for_showcase(obj, location):
    duplicate = obj.copy()
    duplicate.data = obj.data.copy()
    bpy.context.collection.objects.link(duplicate)
    duplicate.location = location
    return duplicate


def triangle_count(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def setup_showcase_camera():
    bpy.ops.object.light_add(type="AREA", location=(2.5, -4.0, 7.0))
    key = bpy.context.object
    key.data.energy = 1800
    key.data.shape = "DISK"
    key.data.size = 5.0
    key.rotation_euler = (math.radians(28), 0, math.radians(28))

    bpy.ops.object.camera_add(location=(12.5, -17.0, 13.5))
    camera = bpy.context.object
    bpy.context.scene.camera = camera
    direction = mathutils.Vector((0, 1.8, 1.0)) - camera.location
    camera.rotation_euler = direction.to_track_quat("-Z", "Y").to_euler()
    camera.data.lens = 52

    scene = bpy.context.scene
    scene.render.engine = "BLENDER_EEVEE_NEXT"
    scene.render.resolution_x = 1600
    scene.render.resolution_y = 900
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = str(BLENDER_PREVIEW)
    scene.world.color = (0.025, 0.032, 0.045)


def main():
    clear_scene()

    environment_names = [
        "ENV_Tile_Ground", "ENV_Tile_Road", "ENV_Tile_HighGround",
        "ENV_Wall", "ENV_Entry", "ENV_Goal",
    ]
    agent_roles = ["Pathfinder", "Reclaimer", "Bulwark", "Skywatch", "Arcweaver", "Lifeline"]
    enemy_kinds = ["Drifter", "Rusher", "Ironhide", "Wasp", "Bombardier", "Siegebreaker"]

    assets = []
    triangle_counts = {}
    for index, name in enumerate(environment_names):
        obj = build_environment_asset(name)
        triangle_counts[name] = triangle_count(obj)
        export_fbx(obj, ENV_DIR / f"{name}.fbx")
        assets.append((obj, (-5.0 + index * 2.0, 4.5, 0.0)))

    for index, role in enumerate(agent_roles):
        name = f"CHR_{role}"
        obj = build_agent(name, role)
        triangle_counts[name] = triangle_count(obj)
        export_fbx(obj, CHAR_DIR / f"{name}.fbx")
        assets.append((obj, (-5.0 + index * 2.0, 1.5, 0.0)))

    for index, kind in enumerate(enemy_kinds):
        name = f"ENM_{kind}"
        obj = build_enemy(name, kind)
        triangle_counts[name] = triangle_count(obj)
        export_fbx(obj, ENEMY_DIR / f"{name}.fbx")
        assets.append((obj, (-5.0 + index * 2.0, -2.0, 0.0)))

    for original, location in assets:
        duplicate_for_showcase(original, location)
        original.hide_render = True
        original.hide_viewport = True

    setup_showcase_camera()
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE_BLEND))
    bpy.ops.render.render(write_still=True)
    generated_count = len(environment_names) + len(agent_roles) + len(enemy_kinds)
    BUILD_INFO.write_text(json.dumps({
        "blenderVersion": bpy.app.version_string,
        "generatedAssets": generated_count,
        "environmentAssets": len(environment_names),
        "agentAssets": len(agent_roles),
        "enemyAssets": len(enemy_kinds),
        "triangleCounts": triangle_counts,
        "maxTriangleAsset": max(triangle_counts, key=triangle_counts.get),
        "maxTriangleCount": max(triangle_counts.values()),
    }, indent=2), encoding="utf-8")
    print(f"Generated {generated_count} prototype assets")


if __name__ == "__main__":
    import mathutils
    main()
```

- [ ] **步骤 6：检查完整脚本语法**

```powershell
python -m py_compile "ArtSource/Blender/Shared/build_visual_prototype.py"
```

预期：退出 0。该命令不执行 `bpy`，只验证 Python 语法。

- [ ] **步骤 7：本地提交生成脚本**

```powershell
git add ArtSource/Blender/Shared/build_visual_prototype.py
git commit -m "feat: generate low-poly prototype assets in Blender"
```

### 任务 3：通过 Blender MCP 生成并验收 FBX

**文件：**

- 创建：`ArtSource/Blender/Shared/VisualPrototype.blend`
- 创建：`ArtSource/Blender/Shared/visual-prototype-build.json`
- 创建：`Assets/Bastion/Art/Models/**/Prototype/*.fbx`
- 创建：`docs/progress/images/phase-1-5-blender-overview.png`

- [ ] **步骤 1：执行 Blender 构建脚本**

使用 `blender-mcp_execute_blender_code` 执行：

```python
import runpy
runpy.run_path(r"E:\Unity\Ariknights\ArtSource\Blender\Shared\build_visual_prototype.py", run_name="__main__")
```

预期输出包含：`Generated 18 prototype assets`。

- [ ] **步骤 2：检查 Blender 场景**

调用 `blender-mcp_get_scene_info`。

预期：场景存在 Camera、Area Light、18 个隐藏导出源对象和 18 个总览副本；对象数不少于 38。若对象数更少，先检查生成脚本异常，不手工补对象。

- [ ] **步骤 3：检查产物清单**

```powershell
$fbx = @(Get-ChildItem -Path "Assets\Bastion\Art\Models" -Recurse -Filter "*.fbx")
if ($fbx.Count -ne 18) { throw "Expected 18 FBX files, found $($fbx.Count)" }
if (-not (Test-Path "ArtSource\Blender\Shared\VisualPrototype.blend")) { throw "Missing VisualPrototype.blend" }
if (-not (Test-Path "ArtSource\Blender\Shared\visual-prototype-build.json")) { throw "Missing build info" }
if (-not (Test-Path "docs\progress\images\phase-1-5-blender-overview.png")) { throw "Missing Blender preview" }
$fbx | Select-Object Name, Length
```

预期：18 个 FBX 均大于 0 字节，`.blend` 和 PNG 存在。

- [ ] **步骤 4：检查单个对象尺寸**

通过 Blender MCP 分别查询 `CHR_Pathfinder`、`ENM_Wasp`、`ENM_Siegebreaker`：

- `CHR_Pathfinder` 高度应在 1.5-2.0 m。
- `ENM_Wasp` 宽度应明显大于高度，模型中心离地。
- `ENM_Siegebreaker` 高度应在 2.1-3.0 m，宽度明显大于普通敌人。

尺寸不符时只修改生成脚本并重新整体生成，禁止在 `.blend` 中留下不可复现的手工修补。

- [ ] **步骤 5：本地提交二进制产物**

```powershell
git add ArtSource/Blender/Shared/VisualPrototype.blend ArtSource/Blender/Shared/visual-prototype-build.json Assets/Bastion/Art/Models docs/progress/images/phase-1-5-blender-overview.png
git commit -m "art: add generated visual prototype models"
```

### 任务 4：创建 Unity Editor 程序集与悬浮表现

**文件：**

- 创建：`Assets/Bastion/Editor/Bastion.Editor.asmdef`
- 创建：`Assets/Bastion/Runtime/Art/PrototypeHover.cs`

- [ ] **步骤 1：创建 Editor 程序集**

```json
{
  "name": "Bastion.Editor",
  "rootNamespace": "Bastion.Editor",
  "references": ["Bastion.Core", "Bastion.Gameplay", "Bastion.Runtime"],
  "includePlatforms": ["Editor"],
  "excludePlatforms": [],
  "allowUnsafeCode": false,
  "overrideReferences": false,
  "precompiledReferences": [],
  "autoReferenced": false,
  "defineConstraints": [],
  "versionDefines": [],
  "noEngineReferences": false
}
```

- [ ] **步骤 2：创建 Wasp 原型悬浮组件**

```csharp
using UnityEngine;

namespace Bastion.Runtime.Art
{
    public sealed class PrototypeHover : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float amplitude = 0.12f;
        [SerializeField, Min(0f)] private float frequency = 1.4f;

        private Vector3 _origin;

        private void OnEnable()
        {
            _origin = transform.localPosition;
        }

        private void Update()
        {
            transform.localPosition = _origin + Vector3.up * (Mathf.Sin(Time.time * frequency) * amplitude);
        }

        private void OnDisable()
        {
            transform.localPosition = _origin;
        }
    }
}
```

该组件只用于原型表现，不读取战斗状态。最终飞行 View 接入领域位置后应删除或改为子节点视觉偏移。

- [ ] **步骤 3：检查 Unity 编译**

等待 Domain Reload，读取 `/compile/status`。

预期：`errorCount = 0`、`warningCount = 0`。

- [ ] **步骤 4：本地提交**

```powershell
git add Assets/Bastion/Editor/Bastion.Editor.asmdef Assets/Bastion/Runtime/Art/PrototypeHover.cs
git commit -m "feat: add prototype art editor boundary"
```

### 任务 5：实现 Unity 视觉原型目录与场景 Builder

**文件：**

- 创建：`Assets/Bastion/Editor/Art/VisualPrototypeCatalog.cs`
- 创建：`Assets/Bastion/Editor/Art/VisualPrototypeBuilder.cs`

- [ ] **步骤 1：创建稳定资产目录**

```csharp
namespace Bastion.Editor.Art
{
    internal static class VisualPrototypeCatalog
    {
        internal static readonly string[] Agents =
        {
            "Pathfinder", "Reclaimer", "Bulwark", "Skywatch", "Arcweaver", "Lifeline"
        };

        internal static readonly string[] Enemies =
        {
            "Drifter", "Rusher", "Ironhide", "Wasp", "Bombardier", "Siegebreaker"
        };

        internal const string EnvironmentRoot = "Assets/Bastion/Art/Models/Environment/Prototype";
        internal const string CharacterRoot = "Assets/Bastion/Art/Models/Characters/Prototype";
        internal const string EnemyRoot = "Assets/Bastion/Art/Models/Enemies/Prototype";
        internal const string MaterialRoot = "Assets/Bastion/Art/Materials/Prototype";
        internal const string PrefabRoot = "Assets/Bastion/Art/Prefabs/Prototype";
        internal const string ScenePath = "Assets/Bastion/Scenes/ArtReview.unity";
    }
}
```

- [ ] **步骤 2：创建 Builder 的入口、目录和共享材质**

```csharp
using System;
using System.Collections.Generic;
using Bastion.Runtime.Art;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Bastion.Editor.Art
{
    internal static class VisualPrototypeBuilder
    {
        private static readonly Dictionary<string, Color> Colors = new()
        {
            ["Pathfinder"] = new Color(0.95f, 0.42f, 0.12f),
            ["Reclaimer"] = new Color(0.78f, 0.58f, 0.18f),
            ["Bulwark"] = new Color(0.20f, 0.34f, 0.48f),
            ["Skywatch"] = new Color(0.68f, 0.82f, 0.92f),
            ["Arcweaver"] = new Color(0.08f, 0.72f, 0.88f),
            ["Lifeline"] = new Color(0.12f, 0.72f, 0.52f),
            ["EnemyLight"] = new Color(0.48f, 0.10f, 0.12f),
            ["EnemyHeavy"] = new Color(0.24f, 0.07f, 0.09f),
            ["Ground"] = new Color(0.18f, 0.21f, 0.24f),
            ["Road"] = new Color(0.25f, 0.27f, 0.29f),
            ["HighGround"] = new Color(0.13f, 0.17f, 0.21f),
            ["EmissionCyan"] = new Color(0.02f, 0.65f, 0.88f),
        };

        [MenuItem("Bastion/Art/Rebuild Visual Prototype")]
        private static void Rebuild()
        {
            EnsureFolder(VisualPrototypeCatalog.MaterialRoot);
            EnsureFolder(VisualPrototypeCatalog.PrefabRoot);
            Dictionary<string, Material> materials = CreateMaterials();
            CreatePrefabs(materials);
            BuildArtReviewScene(materials);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Visual prototype rebuilt successfully.");
        }

        private static void EnsureFolder(string path)
        {
            string[] segments = path.Split('/');
            string current = segments[0];
            for (int i = 1; i < segments.Length; i++)
            {
                string next = current + "/" + segments[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, segments[i]);
                current = next;
            }
        }

        private static Dictionary<string, Material> CreateMaterials()
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("URP/Lit shader is unavailable.");

            var result = new Dictionary<string, Material>();
            foreach (KeyValuePair<string, Color> pair in Colors)
            {
                string id = pair.Key;
                Color color = pair.Value;
                string path = $"{VisualPrototypeCatalog.MaterialRoot}/MAT_{id}.mat";
                Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader) { name = $"MAT_{id}" };
                    AssetDatabase.CreateAsset(material, path);
                }
                material.shader = shader;
                material.SetColor("_BaseColor", color);
                material.SetFloat("_Smoothness", 0.12f);
                if (id == "EmissionCyan")
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", color * 2.0f);
                }
                EditorUtility.SetDirty(material);
                result[id] = material;
            }
            return result;
        }
```

- [ ] **步骤 3：在同一 Builder 类中追加 Prefab 创建方法**

```csharp
        private static void CreatePrefabs(IReadOnlyDictionary<string, Material> materials)
        {
            foreach (string agent in VisualPrototypeCatalog.Agents)
            {
                string modelPath = $"{VisualPrototypeCatalog.CharacterRoot}/CHR_{agent}.fbx";
                CreateVisualPrefab($"PFB_Agent_{agent}", modelPath, materials[agent], addHover: false);
            }

            foreach (string enemy in VisualPrototypeCatalog.Enemies)
            {
                string modelPath = $"{VisualPrototypeCatalog.EnemyRoot}/ENM_{enemy}.fbx";
                bool isHeavy = enemy == "Ironhide" || enemy == "Siegebreaker";
                Material material = materials[isHeavy ? "EnemyHeavy" : "EnemyLight"];
                CreateVisualPrefab($"PFB_Enemy_{enemy}", modelPath, material, addHover: enemy == "Wasp");
            }
        }

        private static void CreateVisualPrefab(string prefabName, string modelPath, Material material, bool addHover)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (model == null)
                throw new InvalidOperationException($"Missing model: {modelPath}");

            var root = new GameObject(prefabName);
            var gameplayRoot = new GameObject("GameplayRoot");
            var selectionRoot = new GameObject("SelectionRoot");
            var visualRoot = new GameObject("VisualRoot");
            var sockets = new GameObject("EffectSockets");
            gameplayRoot.transform.SetParent(root.transform, false);
            selectionRoot.transform.SetParent(root.transform, false);
            visualRoot.transform.SetParent(root.transform, false);
            sockets.transform.SetParent(root.transform, false);

            GameObject visual = (GameObject)PrefabUtility.InstantiatePrefab(model);
            visual.name = model.name;
            visual.transform.SetParent(visualRoot.transform, false);
            AssignMaterial(visual, material);
            if (addHover)
                visualRoot.AddComponent<PrototypeHover>();

            foreach (string socketName in new[] { "Socket_Muzzle", "Socket_Skill", "Socket_Head", "Socket_Foot" })
            {
                var socket = new GameObject(socketName);
                socket.transform.SetParent(sockets.transform, false);
            }

            string path = $"{VisualPrototypeCatalog.PrefabRoot}/{prefabName}.prefab";
            PrefabUtility.SaveAsPrefabAsset(root, path);
            UnityEngine.Object.DestroyImmediate(root);
        }

        private static void AssignMaterial(GameObject root, Material material)
        {
            foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var replacements = new Material[renderer.sharedMaterials.Length];
                for (int i = 0; i < replacements.Length; i++)
                    replacements[i] = material;
                renderer.sharedMaterials = replacements;
            }
        }
```

- [ ] **步骤 4：在同一 Builder 类中追加 ArtReview 场景构建**

```csharp
        private static void BuildArtReviewScene(IReadOnlyDictionary<string, Material> materials)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject environment = new GameObject("[Environment]");
            GameObject agents = new GameObject("[Agents]");
            GameObject enemies = new GameObject("[Enemies]");
            GameObject lighting = new GameObject("[Lighting]");
            GameObject cameraRoot = new GameObject("[Camera]");

            BuildGrid(environment.transform, materials);
            BuildAgentDisplay(agents.transform);
            BuildEnemyDisplay(enemies.transform);
            BuildLighting(lighting.transform);
            BuildCamera(cameraRoot.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, VisualPrototypeCatalog.ScenePath);
        }

        private static void BuildGrid(Transform parent, IReadOnlyDictionary<string, Material> materials)
        {
            GameObject groundModel = LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_Ground.fbx");
            GameObject roadModel = LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_Road.fbx");
            GameObject highModel = LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Tile_HighGround.fbx");

            for (int z = 0; z < 6; z++)
            {
                for (int x = 0; x < 8; x++)
                {
                    bool road = z == 2 || z == 3;
                    bool high = !road && (x == 2 || x == 5) && (z == 1 || z == 4);
                    GameObject source = high ? highModel : road ? roadModel : groundModel;
                    Material material = high ? materials["HighGround"] : road ? materials["Road"] : materials["Ground"];
                    GameObject tile = InstantiateModel(source, $"Tile_{x}_{z}", parent);
                    tile.transform.position = new Vector3((x - 3.5f) * 1.5f, 0f, (z - 2.5f) * 1.5f);
                    AssignMaterial(tile, material);
                }
            }

            GameObject entry = InstantiateModel(LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Entry.fbx"), "Entry", parent);
            entry.transform.position = new Vector3(-6.0f, 0f, 0f);
            GameObject goal = InstantiateModel(LoadModel($"{VisualPrototypeCatalog.EnvironmentRoot}/ENV_Goal.fbx"), "Goal", parent);
            goal.transform.position = new Vector3(6.0f, 0f, 0f);
        }

        private static void BuildAgentDisplay(Transform parent)
        {
            for (int i = 0; i < VisualPrototypeCatalog.Agents.Length; i++)
            {
                string id = VisualPrototypeCatalog.Agents[i];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualPrototypeCatalog.PrefabRoot}/PFB_Agent_{id}.prefab");
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = id;
                instance.transform.SetParent(parent, false);
                int row = i / 3;
                int column = i % 3;
                instance.transform.position = new Vector3(-3.0f + column * 3.0f, row == 0 ? 0.2f : 0.95f, row == 0 ? -0.75f : 2.25f);
                instance.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            }
        }

        private static void BuildEnemyDisplay(Transform parent)
        {
            for (int i = 0; i < VisualPrototypeCatalog.Enemies.Length; i++)
            {
                string id = VisualPrototypeCatalog.Enemies[i];
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{VisualPrototypeCatalog.PrefabRoot}/PFB_Enemy_{id}.prefab");
                GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                instance.name = id;
                instance.transform.SetParent(parent, false);
                instance.transform.position = new Vector3(-4.5f + i * 1.8f, id == "Wasp" ? 1.8f : 0.2f, 0.75f);
            }
        }

        private static void BuildLighting(Transform parent)
        {
            var lightObject = new GameObject("KeyLight");
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.35f;
            light.color = new Color(1.0f, 0.88f, 0.74f);
            light.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.22f, 0.30f);
        }

        private static void BuildCamera(Transform parent)
        {
            var cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(parent, false);
            cameraObject.transform.position = new Vector3(10.5f, 12.5f, -13.5f);
            cameraObject.transform.LookAt(Vector3.zero);
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 100f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.025f, 0.032f, 0.045f);
            cameraObject.AddComponent<AudioListener>();
        }

        private static GameObject LoadModel(string path)
        {
            GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (model == null)
                throw new InvalidOperationException($"Missing model: {path}");
            return model;
        }

        private static GameObject InstantiateModel(GameObject source, string name, Transform parent)
        {
            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(source);
            instance.name = name;
            instance.transform.SetParent(parent, false);
            return instance;
        }
    }
}
```

- [ ] **步骤 5：等待编译并修复仅限语法/API 的错误**

读取 `/compile/status`。

预期：0 错误、0 警告。不得为解决编译问题改变目录 ID、Prefab 层级或材质命名。

- [ ] **步骤 6：本地提交 Builder**

```powershell
git add Assets/Bastion/Editor/Art
git commit -m "feat: build reproducible Unity art review scene"
```

### 任务 6：配置模型导入并构建 ArtReview 场景

**文件：**

- 创建：`Assets/Bastion/Art/Materials/Prototype/*.mat`
- 创建：`Assets/Bastion/Art/Prefabs/Prototype/*.prefab`
- 创建：`Assets/Bastion/Scenes/ArtReview.unity`

- [ ] **步骤 1：批量设置静态环境模型导入**

使用 `model_set_settings_batch`，对 `Assets/Bastion/Art/Models/Environment/Prototype` 下 6 个 FBX 设置：

```json
{
  "globalScale": 1.0,
  "meshCompression": "Off",
  "isReadable": false,
  "generateSecondaryUV": true,
  "animationType": "None",
  "importAnimation": false,
  "importCameras": false,
  "importLights": false,
  "materialImportMode": "None"
}
```

先 dry-run，按 schema 使用批量参数。然后使用 `asset_reimport_batch` 重新导入该目录。

- [ ] **步骤 2：批量设置角色与敌人原型导入**

对 12 个角色/敌人 FBX 设置：

```json
{
  "globalScale": 1.0,
  "meshCompression": "Off",
  "isReadable": false,
  "generateSecondaryUV": false,
  "animationType": "None",
  "importAnimation": false,
  "importCameras": false,
  "importLights": false,
  "materialImportMode": "None"
}
```

这些是未绑定灰盒，因此阶段 1.5 使用 `None`，最终共享骨架阶段再切换为 `Generic`。设置后批量 Reimport。

- [ ] **步骤 3：执行 Unity Builder 菜单**

使用 `editor_execute_menu`，精确菜单路径：

```text
Bastion/Art/Rebuild Visual Prototype
```

预期 Console 出现 `Visual prototype rebuilt successfully.`，无异常。

- [ ] **步骤 4：验证生成资产数量**

使用 `asset_find` 检查：

- `t:Material` 且目录 `Assets/Bastion/Art/Materials/Prototype`：至少 12 个共享材质。
- `t:Prefab` 且目录 `Assets/Bastion/Art/Prefabs/Prototype`：12 个 Prefab。
- `ArtReview.unity` 存在。

每个 Prefab 必须有 `GameplayRoot`、`SelectionRoot`、`VisualRoot`、`EffectSockets` 和 4 个 Socket。

- [ ] **步骤 5：验证模型统计**

使用 `model_get_mesh_info` 检查全部 18 个模型：

- Agent 不超过 6k triangles。
- 普通敌人不超过 4k。
- Wasp 不超过 3k。
- Siegebreaker 不超过 7k。
- 环境模块不超过 3k。

若超预算，修改 Blender 生成脚本并从任务 3 重新整体生成。

- [ ] **步骤 6：验证 ArtReview 场景层级**

打开 `Assets/Bastion/Scenes/ArtReview.unity`，调用 `scene_get_hierarchy`。

预期根节点：

```text
[Environment]
[Agents]
[Enemies]
[Lighting]
[Camera]
```

预期 `[Agents]` 有 6 个实例，`[Enemies]` 有 6 个实例，场景只有一个启用的 Main Camera 和 AudioListener。

- [ ] **步骤 7：运行 5 秒 Play Mode 冒烟**

使用 `editor_play_capture` 运行 5 秒。

预期：无 Missing Script、Missing Shader、NullReferenceException；`Wasp` 的 `VisualRoot` 产生轻微悬浮，其他对象保持静态。执行后退出 Play Mode。

- [ ] **步骤 8：本地提交 Unity 产物**

```powershell
git add Assets/Bastion/Art/Materials Assets/Bastion/Art/Prefabs Assets/Bastion/Scenes/ArtReview.unity Assets/Bastion/Scenes/ArtReview.unity.meta
git commit -m "art: assemble first Unity visual prototype"
```

### 任务 7：截图、许可证文档和阶段验收

**文件：**

- 创建：`docs/progress/images/phase-1-5-unity-game-view.png`
- 创建或修改：`THIRD_PARTY_NOTICES.md`
- 创建：`docs/progress/2026-07-24-phase-1-5-visual-prototype.md`
- 修改：`README.md`

- [ ] **步骤 1：捕获固定 Unity 游戏视角**

使用 `camera_screenshot`：

```text
camera: Main Camera
savePath: docs/progress/images/phase-1-5-unity-game-view.png
width: 1920
height: 1080
```

如果该技能只允许 Assets 内路径，先保存到 `Assets/Screenshots/phase-1-5-unity-game-view.png`，再使用普通文件移动命令移动到 `docs/progress/images/`，并删除 Unity 自动生成的对应 `.meta` 资产。移动前验证目标父目录存在。

- [ ] **步骤 2：创建第三方说明文件**

```markdown
# Third-Party Notices

Project Bastion 的第三方资产必须使用允许公开再分发的 CC0 或 CC-BY 许可，并在此文件中记录作者、来源和许可。

## 当前资产

阶段 1.5 的角色、敌人和环境灰盒由项目自制，没有使用第三方模型、纹理、动画或音频。
```

- [ ] **步骤 3：用实际命令结果生成阶段记录**

运行以下 PowerShell。前置条件是模型统计、编译、测试和 Play Mode 检查均已通过；任一检查失败时不得生成“已完成”文档。

```powershell
$build = Get-Content -Raw -Encoding UTF8 "ArtSource\Blender\Shared\visual-prototype-build.json" | ConvertFrom-Json
$compile = Invoke-RestMethod -Uri "http://localhost:8090/compile/status" -Method Get
$testsBody = @{} | ConvertTo-Json
$tests = Invoke-RestMethod -Uri "http://localhost:8090/skill/test_get_last_result" -Method Post -ContentType "application/json" -Body $testsBody
$fbxCount = @(Get-ChildItem "Assets\Bastion\Art\Models" -Recurse -Filter "*.fbx").Count
$prefabCount = @(Get-ChildItem "Assets\Bastion\Art\Prefabs\Prototype" -Filter "*.prefab").Count
$commits = (git log --oneline -8) -join "`n"

if (-not $compile.lastCompilation.success) { throw "Compilation is not successful" }
if ($tests.failed -ne 0) { throw "EditMode tests are not green" }
if ($fbxCount -ne 18) { throw "Expected 18 FBX files" }
if ($prefabCount -ne 12) { throw "Expected 12 prefabs" }

$content = @"
# 阶段 1.5：第一天快速视觉原型

## 已完成

- Blender 可重复生成脚本
- 6 个环境模块
- 6 名 Agent 灰盒
- 6 类敌人灰盒
- 共享 URP 材质
- 12 个 VisualRoot Prefab
- ArtReview 场景
- Blender 与 Unity 固定截图

## 验证证据

- Blender 版本：$($build.blenderVersion)
- 生成 FBX：$fbxCount
- 最大三角面：$($build.maxTriangleAsset)，$($build.maxTriangleCount) triangles
- Unity 编译：$($compile.lastCompilation.errorCount) 错误，$($compile.lastCompilation.warningCount) 警告
- EditMode：$($tests.passed) 通过，$($tests.failed) 失败
- Play Mode：5 秒 ArtReview 冒烟通过，无运行时异常
- 截图：[Blender 总览](images/phase-1-5-blender-overview.png)、[Unity 游戏视角](images/phase-1-5-unity-game-view.png)

## 本地提交

    $commits

## 已知限制

- 模型尚未绑定骨架。
- 没有最终动画、UV 和独立贴图。
- ArtReview 只验证视觉，不包含战斗。
- Wasp 悬浮是临时程序表现。

## 下一阶段

敌人移动、状态机、基础索敌、攻击和伤害。
"@

[System.IO.File]::WriteAllText(
    (Join-Path (Get-Location) "docs\progress\2026-07-24-phase-1-5-visual-prototype.md"),
    $content,
    [System.Text.UTF8Encoding]::new($false)
)
```

- [ ] **步骤 4：更新 README 当前状态**

将当前状态改为：

```markdown
阶段 1.5 已完成：工程基础和第一天低模视觉原型已经通过验证。当前可查看 8×6 工业地图、6 名 Agent、6 类敌人和固定游戏视角；下一阶段是敌人移动与基础战斗。
```

并在文档区增加：

```markdown
- [阶段 1.5 视觉原型记录](docs/progress/2026-07-24-phase-1-5-visual-prototype.md)
```

- [ ] **步骤 5：执行最终验证**

```powershell
git diff --check
git status --short
@(Get-ChildItem "Assets\Bastion\Art\Models" -Recurse -Filter "*.fbx").Count
@(Get-ChildItem "Assets\Bastion\Art\Prefabs\Prototype" -Filter "*.prefab").Count
Test-Path "docs\progress\images\phase-1-5-blender-overview.png"
Test-Path "docs\progress\images\phase-1-5-unity-game-view.png"
```

预期：FBX 为 18，Prefab 为 12，两张截图均存在，`git diff --check` 无输出。

再次检查 `/compile/status`、全部 EditMode 测试和 5 秒 Play Mode 冒烟。预期编译 0 错误/0 警告，阶段 1 测试无回归，Play Mode 健康。

- [ ] **步骤 6：本地提交阶段文档**

```powershell
git add README.md THIRD_PARTY_NOTICES.md docs/progress ArtSource/Licenses/asset-sources.json
git commit -m "docs: record first visual prototype milestone"
```

- [ ] **步骤 7：确认本地状态**

```powershell
git status --short --branch
git log --oneline --decorate -15
```

预期：本阶段文件均已提交。执行前已经存在且不属于本阶段的工作区差异可以继续存在，但必须明确列出；不得将它们混入本阶段提交。不得执行 `git push`。

## 4. 完成定义

阶段 1.5 只有满足以下条件才完成：

- Blender 脚本可从空场景重复生成 18 个 FBX、主 `.blend` 和总览截图。
- Unity 导入后尺寸、朝向和原点满足原型规范。
- 6 名 Agent 在游戏距离下能通过轮廓和颜色区分。
- 6 类敌人能通过体型、附件、飞行方式或颜色区分。
- 8×6 工业地图、入口、目标、相机和灯光存在。
- 12 个 Prefab 都具备稳定 `VisualRoot` 和 Socket 层级。
- 模型不超原型三角面预算，材质使用 URP/Lit。
- ArtReview 5 秒 Play Mode 无异常，Wasp 有轻微悬浮。
- Blender 与 Unity 两张固定截图存在。
- 来源清单标记全部灰盒为原创，第三方说明无虚假署名。
- Unity 编译和阶段 1 EditMode 测试无回归。
- 改动形成小粒度本地提交，未推送 GitHub。

## 5. 时间盒

| 工作 | 最长时间 |
|---|---:|
| Blender 生成脚本与模型 | 2.5 小时 |
| FBX 导入与 Prefab Builder | 1.5 小时 |
| ArtReview、材质、相机与灯光 | 1 小时 |
| 验收、截图、修复和文档 | 1 小时 |

总计最多 6 小时。超过时间盒时按以下顺序降级：

1. 删除墙体装饰，只保留基础墙。
2. Agent 只保留主武器和单一附件。
3. 普通敌人进一步共用身体比例。
4. Blender 总览图减少布景，只保留资产排布。

不得删除 6×6 可辨识轮廓、8×6 地图、固定相机、两张截图或可重复生成脚本。
