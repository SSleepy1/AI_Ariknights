from pathlib import Path
import json
import math
import bpy
import mathutils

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
    "EmissionCyan": (0.02, 0.65, 0.88, 1.0),
    "Black": (0.025, 0.03, 0.035, 1.0),
}


def clear_scene():
    for obj in list(bpy.data.objects):
        bpy.data.objects.remove(obj, do_unlink=True)
    for block in list(bpy.data.meshes):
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
    cursor_location = bpy.context.scene.cursor.location.copy()
    bpy.context.scene.cursor.location = (0.0, 0.0, 0.0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR", center="MEDIAN")
    bpy.context.scene.cursor.location = cursor_location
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


def build_environment_asset(name):
    ground = material("MAT_Ground", COLORS["Ground"])
    road = material("MAT_Road", COLORS["Road"])
    high = material("MAT_HighGround", COLORS["HighGround"])
    black = material("MAT_Black", COLORS["Black"])
    cyan = material("MAT_EmissionCyan", COLORS["EmissionCyan"], emission=2.0)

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


def build_agent(name, role):
    role_mat = material(f"MAT_{role}", COLORS[role])
    black = material("MAT_Black", COLORS["Black"])
    cyan = material("MAT_EmissionCyan", COLORS["EmissionCyan"], emission=2.0)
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


def build_enemy(name, kind):
    light = material("MAT_EnemyLight", COLORS["EnemyLight"])
    heavy = material("MAT_EnemyHeavy", COLORS["EnemyHeavy"])
    black = material("MAT_Black", COLORS["Black"])
    cyan = material("MAT_EmissionCyan", COLORS["EmissionCyan"], emission=2.0)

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
    try:
        scene.render.engine = "BLENDER_EEVEE_NEXT"
    except TypeError:
        scene.render.engine = "BLENDER_EEVEE"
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
    main()
