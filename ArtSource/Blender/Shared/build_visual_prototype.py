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
