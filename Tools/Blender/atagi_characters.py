# -*- coding: utf-8 -*-
"""
Atagi / «Атагинск» — генератор персонажей (Blender 3.6 / 4.x / 5.x, bpy).

Создаёт 4 низкополигональных гуманоида с ригом (Humanoid-совместимый скелет) и 6
анимациями: Idle, Walk, Run, Punch, Arrest, Sit.

    citizen      — гражданский (худи, джинсы, кроссовки)
    taxi_driver  — водитель такси (жилет со светоотражающими полосами, кепка)
    bus_driver   — водитель автобуса (форменный китель, галстук, фуражка)
    fsb          — боец ФСБ (балаклава, белая маска, бронежилет, наколенники)

Запуск:

    blender --background --python Tools/Blender/atagi_characters.py -- --mode all
    python Tools/Blender/atagi_characters.py --mode all          # если установлен модуль bpy

Параметры (после "--"):
    --mode   all | models | render | poses | qa      (по умолчанию all)
    --only   citizen,taxi_driver,bus_driver,fsb
    --no-render

Результат:
    Assets/Resources/Models/character.fbx                  ← гражданский (ТЗ п.3)
    Assets/Resources/Models/Characters/<slug>.fbx          ← все 4 персонажа
    Docs/Characters/renders/<slug>_front.png               ← вид спереди (студия)
    Docs/Characters/renders/<slug>_3q.png                  ← три четверти
    Docs/Characters/renders/<slug>_pose_*.png              ← Idle/Walk/Punch/Sit

Оси (важно для Unity):
    Blender: Z — вверх, персонаж смотрит в -Y, ноги на Z=0, рост ~1.79 м.
    Экспорт axis_forward='-Z', axis_up='Y' → Unity: Y вверх, персонаж смотрит в +Z,
    масштаб 1.0 (никаких 0.01 — модель уже в метрах).
"""

import math
import sys
from pathlib import Path

import bpy
from mathutils import Euler, Vector

# --------------------------------------------------------------------------------------
# Пути и константы
# --------------------------------------------------------------------------------------

ROOT = Path(__file__).resolve().parents[2]
MODELS_DIR = ROOT / "Assets" / "Resources" / "Models"
CHARS_DIR = MODELS_DIR / "Characters"
RENDER_DIR = ROOT / "Docs" / "Characters" / "renders"

FPS = 24
HEAD_C = (0.0, 0.0, 1.648)         # центр головы (~7.2 головы на 1.8 м)
HEAD_S = (0.186, 0.206, 0.252)     # габариты головы (ширина, глубина, высота)
ARM_X = 0.220                      # ось рук
LEG_X = 0.094                      # ось ног

# --------------------------------------------------------------------------------------
# Цвета
# --------------------------------------------------------------------------------------


def srgb_to_linear(c: float) -> float:
    return c / 12.92 if c <= 0.04045 else ((c + 0.055) / 1.055) ** 2.4


def rgb(hex_color: str):
    h = hex_color.lstrip("#")
    return (
        srgb_to_linear(int(h[0:2], 16) / 255.0),
        srgb_to_linear(int(h[2:4], 16) / 255.0),
        srgb_to_linear(int(h[4:6], 16) / 255.0),
        1.0,
    )


#           имя            hex        roughness  metallic
PALETTE = {
    "Skin": ("#c99a75", 0.62, 0.0),
    "SkinDark": ("#ab7f5e", 0.62, 0.0),
    "Hair": ("#2b1e16", 0.78, 0.0),
    "HairDark": ("#191310", 0.8, 0.0),
    "Eye": ("#15161a", 0.32, 0.0),
    "Mouth": ("#8b5449", 0.6, 0.0),

    "Hoodie": ("#39465f", 0.85, 0.0),
    "HoodieDark": ("#2b3648", 0.88, 0.0),
    "Jeans": ("#41506b", 0.9, 0.0),
    "JeansDark": ("#364259", 0.9, 0.0),
    "Sneaker": ("#e2e3e7", 0.7, 0.0),
    "SneakerSole": ("#b4b8c1", 0.82, 0.0),

    "TaxiShirt": ("#c8d1de", 0.82, 0.0),
    "TaxiVest": ("#1b2028", 0.78, 0.0),
    "TaxiStripe": ("#dcbe45", 0.5, 0.0),
    "TaxiCap": ("#14171d", 0.82, 0.0),
    "TaxiPants": ("#242935", 0.9, 0.0),
    "ShoeBlack": ("#101116", 0.55, 0.0),
    "ShoeBlackSole": ("#08090b", 0.85, 0.0),

    "BusJacket": ("#1a2a4c", 0.82, 0.0),
    "BusJacketDark": ("#14203b", 0.85, 0.0),
    "BusShirt": ("#becfe4", 0.82, 0.0),
    "BusTie": ("#1d2431", 0.7, 0.0),
    "BusGold": ("#b8952a", 0.32, 0.85),
    "BusPants": ("#232a38", 0.9, 0.0),

    "FsbBlack": ("#15181d", 0.74, 0.0),
    "FsbFabric": ("#1c2029", 0.86, 0.0),
    "FsbArmor": ("#23282f", 0.7, 0.0),
    "FsbMask": ("#e9ecf0", 0.26, 0.0),
    "FsbRubber": ("#0a0b0d", 0.48, 0.0),
    "FsbMetal": ("#5d626b", 0.34, 0.9),
    "FsbPatch": ("#20356b", 0.62, 0.0),
}

MAT_ORDER = list(PALETTE.keys())

# --------------------------------------------------------------------------------------
# Построитель меша
# --------------------------------------------------------------------------------------


class Builder:
    """Собирает тело из примитивов; каждый примитив жёстко привязан к одной кости."""

    def __init__(self):
        self.objs = []
        self._mats = {}

    # -- материалы ---------------------------------------------------------------
    def mat(self, key):
        if key in self._mats:
            return self._mats[key]
        hexc, rough, metal = PALETTE[key]
        m = bpy.data.materials.new(key)
        m.use_nodes = True
        bsdf = m.node_tree.nodes.get("Principled BSDF")
        col = rgb(hexc)
        bsdf.inputs["Base Color"].default_value = col
        bsdf.inputs["Roughness"].default_value = rough
        bsdf.inputs["Metallic"].default_value = metal
        m.diffuse_color = col
        m.roughness = rough
        m.metallic = metal
        self._mats[key] = m
        return m

    # -- служебное ---------------------------------------------------------------
    def _register(self, ob, bone, matkey, smooth=False):
        ob.data.materials.append(self.mat(matkey))
        if smooth:
            for p in ob.data.polygons:
                p.use_smooth = True
        vg = ob.vertex_groups.new(name=bone)
        vg.add(list(range(len(ob.data.vertices))), 1.0, "REPLACE")
        ob.name = "%s_%s" % (bone.replace(".", "_"), matkey)
        ob.select_set(False)
        self.objs.append(ob)
        return ob

    @staticmethod
    def _activate(ob):
        bpy.context.view_layer.objects.active = ob

    @staticmethod
    def _bevel(ob, width, segments=2):
        if width <= 0.0:
            return
        bpy.context.view_layer.objects.active = ob
        mod = ob.modifiers.new("bev", "BEVEL")
        mod.width = width
        mod.segments = segments
        mod.limit_method = "ANGLE"
        mod.angle_limit = math.radians(35.0)
        bpy.ops.object.modifier_apply(modifier=mod.name)

    # -- примитивы ---------------------------------------------------------------
    def box(self, bone, matkey, center, size, bevel=0.012, rot=(0.0, 0.0, 0.0)):
        bpy.ops.mesh.primitive_cube_add(size=1.0, location=center)
        ob = bpy.context.object
        ob.scale = Vector(size)
        ob.rotation_euler = Euler([math.radians(a) for a in rot], "XYZ")
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        self._bevel(ob, min(bevel, 0.4 * min(size)))
        return self._register(ob, bone, matkey, smooth=False)

    def ball(self, bone, matkey, center, size, segs=18, rings=12):
        bpy.ops.mesh.primitive_uv_sphere_add(
            segments=segs, ring_count=rings, radius=0.5, location=center
        )
        ob = bpy.context.object
        ob.scale = Vector(size)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        return self._register(ob, bone, matkey, smooth=True)

    def limb(self, bone, matkey, p1, p2, r1, r2=None, verts=14, depth=1.0):
        """Конус/цилиндр между двумя точками; depth — сжатие по Y (эллипс)."""
        p1, p2 = Vector(p1), Vector(p2)
        d = p2 - p1
        bpy.ops.mesh.primitive_cone_add(
            vertices=verts, radius1=r1, radius2=(r1 if r2 is None else r2), depth=d.length
        )
        ob = bpy.context.object
        ob.scale = (1.0, depth, 1.0)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        ob.rotation_mode = "QUATERNION"
        ob.rotation_quaternion = d.to_track_quat("Z", "Y")
        ob.location = (p1 + p2) * 0.5
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        return self._register(ob, bone, matkey, smooth=True)

    def taper(self, bone, matkey, z0, z1, r0, r1, depth=0.7, verts=18, y=0.0):
        """Тело вращения по оси Z (эллиптическое сечение) — торс, бёдра."""
        return self.limb(bone, matkey, (0, y, z0), (0, y, z1), r0, r1, verts=verts, depth=depth)

    def ring(self, bone, matkey, center, major, minor, rot=(0.0, 0.0, 0.0), segs=20, depth=1.0):
        bpy.ops.mesh.primitive_torus_add(
            location=(0, 0, 0),
            major_radius=major,
            minor_radius=minor,
            major_segments=segs,
            minor_segments=8,
        )
        ob = bpy.context.object
        ob.scale = (1.0, depth, 1.0)
        ob.rotation_euler = Euler([math.radians(a) for a in rot], "XYZ")
        ob.location = center
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        return self._register(ob, bone, matkey, smooth=True)

    # -- сборка ------------------------------------------------------------------
    def join(self, name):
        for ob in self.objs:
            ob.select_set(True)
        bpy.context.view_layer.objects.active = self.objs[0]
        bpy.ops.object.join()
        body = bpy.context.object
        body.name = name
        body.data.name = name + "_mesh"
        body.select_set(False)
        return body


# --------------------------------------------------------------------------------------
# Базовое тело
# --------------------------------------------------------------------------------------


def build_body(
    b,
    *,
    top,
    pants,
    shoes,
    sole,
    skin="Skin",
    hands=None,
    sleeve=None,
    hair="Hair",
    hair_style="short",
    face=True,
    eye="Eye",
    brow=None,
):
    """Торс, руки, ноги, обувь, голова, причёска. Всё уже в метрах, ноги на Z=0."""
    hands = hands or skin
    sleeve = sleeve or top
    brow = brow or hair

    # --- торс (эллиптические тела вращения → силуэт человека, а не ящик)
    b.taper("Hips", pants, 0.890, 1.058, 0.150, 0.165, depth=0.78)
    b.taper("Spine", top, 1.040, 1.215, 0.140, 0.152, depth=0.74)
    b.taper("Chest", top, 1.200, 1.505, 0.170, 0.200, depth=0.66)

    # --- шея и голова
    b.limb("Neck", skin, (0, 0, 1.450), (0, 0, 1.570), 0.064, 0.058, verts=14)
    b.ball("Head", skin, HEAD_C, HEAD_S, segs=28, rings=16)
    b.box("Head", skin, (0, -0.016, 1.564), (0.146, 0.180, 0.080), bevel=0.034)

    if hair_style == "short":
        b.ball("Head", hair, (0, 0.022, 1.712), (0.200, 0.222, 0.200), segs=22, rings=14)
        b.box("Head", hair, (0, -0.094, 1.722), (0.186, 0.064, 0.062), bevel=0.024)
    elif hair_style == "cap_hair":
        b.ball("Head", hair, (0, 0.034, 1.680), (0.188, 0.188, 0.184), segs=18, rings=12)

    if face:
        for s in (-1, 1):
            b.box("Head", eye, (s * 0.042, -0.110, 1.646), (0.030, 0.018, 0.020), bevel=0.005)
            b.box("Head", brow, (s * 0.043, -0.112, 1.672), (0.046, 0.016, 0.011), bevel=0.004)
            b.box("Head", "SkinDark", (s * 0.094, 0.004, 1.634), (0.018, 0.034, 0.052), bevel=0.008)
        b.box("Head", skin, (0, -0.116, 1.616), (0.030, 0.048, 0.050), bevel=0.012)
        b.box("Head", "Mouth", (0, -0.104, 1.566), (0.050, 0.016, 0.011), bevel=0.004)

    # --- руки и ноги
    for s, side in ((1.0, "Left"), (-1.0, "Right")):
        b.ball("Shoulder.%s" % side, top, (s * 0.178, 0, 1.443), (0.134, 0.148, 0.140))
        b.limb(
            "UpperArm.%s" % side, sleeve,
            (s * 0.220, 0, 1.448), (s * 0.224, 0, 1.215), 0.061, 0.047, verts=14,
        )
        b.ball("UpperArm.%s" % side, sleeve, (s * 0.224, 0, 1.214), (0.098, 0.100, 0.098))
        b.limb(
            "LowerArm.%s" % side, sleeve,
            (s * 0.224, 0, 1.214), (s * 0.232, 0, 0.988), 0.048, 0.036, verts=14,
        )
        b.box("Hand.%s" % side, hands, (s * 0.234, -0.006, 0.925), (0.072, 0.096, 0.110), bevel=0.024)
        b.box("Hand.%s" % side, hands, (s * 0.204, -0.032, 0.950), (0.030, 0.052, 0.048), bevel=0.012)

        b.limb(
            "UpperLeg.%s" % side, pants,
            (s * 0.094, 0, 0.950), (s * 0.098, 0, 0.505), 0.099, 0.072, verts=16, depth=0.94,
        )
        b.ball("LowerLeg.%s" % side, pants, (s * 0.098, 0, 0.505), (0.104, 0.104, 0.102))
        b.limb(
            "LowerLeg.%s" % side, pants,
            (s * 0.098, 0, 0.502), (s * 0.100, 0, 0.118), 0.072, 0.046, verts=16, depth=0.92,
        )
        b.ball("LowerLeg.%s" % side, pants, (s * 0.100, 0.030, 0.372), (0.086, 0.098, 0.170))

        b.box("Foot.%s" % side, shoes, (s * 0.100, -0.048, 0.058), (0.120, 0.245, 0.090), bevel=0.030)
        b.box("Foot.%s" % side, sole, (s * 0.100, -0.048, 0.015), (0.128, 0.256, 0.030), bevel=0.012)
        b.box("Toes.%s" % side, shoes, (s * 0.100, -0.165, 0.050), (0.110, 0.082, 0.078), bevel=0.028)
    return b


# --------------------------------------------------------------------------------------
# Персонажи
# --------------------------------------------------------------------------------------


def build_citizen(b):
    """Гражданский: худи, джинсы, кроссовки."""
    build_body(
        b,
        top="Hoodie",
        pants="Jeans",
        shoes="Sneaker",
        sole="SneakerSole",
        hair="Hair",
        hair_style="short",
    )
    # капюшон сзади и валик у шеи
    b.box("Chest", "HoodieDark", (0, 0.116, 1.398), (0.240, 0.064, 0.152), bevel=0.028)
    b.ring("Chest", "HoodieDark", (0, 0.030, 1.474), 0.106, 0.042, depth=0.86)
    # молния и карман-кенгуру
    b.box("Chest", "HoodieDark", (0, -0.128, 1.310), (0.015, 0.016, 0.300), bevel=0.004)
    b.box("Spine", "HoodieDark", (0, -0.112, 1.118), (0.172, 0.026, 0.102), bevel=0.012)
    # резинка по низу и манжеты
    b.ring("Spine", "HoodieDark", (0, 0, 1.046), 0.152, 0.020, depth=0.74, segs=28)
    for s, side in ((1.0, "Left"), (-1.0, "Right")):
        b.ring("LowerArm.%s" % side, "HoodieDark", (s * 0.232, 0, 0.998), 0.038, 0.013, segs=14)
        b.ring("LowerLeg.%s" % side, "JeansDark", (s * 0.100, 0, 0.172), 0.050, 0.015, segs=14)
        # кроссовки: язычок и задник
        b.box("Foot.%s" % side, "SneakerSole", (s * 0.100, -0.096, 0.098), (0.088, 0.072, 0.026), bevel=0.010)
        b.box("Foot.%s" % side, "Sneaker", (s * 0.100, 0.032, 0.076), (0.096, 0.042, 0.062), bevel=0.016)
    return b


def build_taxi_driver(b):
    """Водитель такси: рубашка, чёрный жилет со светоотражателями, кепка."""
    build_body(
        b,
        top="TaxiShirt",
        pants="TaxiPants",
        shoes="ShoeBlack",
        sole="ShoeBlackSole",
        hair="Hair",
        hair_style="cap_hair",
    )
    # жилет: спинка, полочки, боковины
    b.box("Chest", "TaxiVest", (0, 0.118, 1.360), (0.340, 0.042, 0.290), bevel=0.026)
    for s in (-1, 1):
        b.box("Chest", "TaxiVest", (s * 0.106, -0.116, 1.358), (0.146, 0.040, 0.286), bevel=0.026, rot=(0, 0, s * -4))
        b.box("Chest", "TaxiVest", (s * 0.196, 0.000, 1.358), (0.038, 0.200, 0.276), bevel=0.018)
    # светоотражающие полосы
    for z in (1.280, 1.436):
        for s in (-1, 1):
            b.box("Chest", "TaxiStripe", (s * 0.106, -0.140, z), (0.130, 0.014, 0.032), bevel=0.004)
        b.box("Chest", "TaxiStripe", (0, 0.142, z), (0.306, 0.014, 0.032), bevel=0.004)
    # бейдж
    b.box("Chest", "TaxiStripe", (-0.106, -0.140, 1.392), (0.054, 0.012, 0.038), bevel=0.004)
    # кепка
    b.limb("Head", "TaxiCap", (0, 0.004, 1.726), (0, 0.004, 1.800), 0.106, 0.094, verts=22)
    b.box("Head", "TaxiCap", (0, -0.118, 1.736), (0.200, 0.138, 0.022), bevel=0.008, rot=(-7, 0, 0))
    b.box("Head", "TaxiStripe", (0, -0.090, 1.772), (0.052, 0.014, 0.024), bevel=0.004)
    # усы и ремень
    b.box("Head", "Hair", (0, -0.116, 1.584), (0.074, 0.022, 0.016), bevel=0.006)
    b.ring("Hips", "ShoeBlack", (0, 0, 1.046), 0.168, 0.020, depth=0.76)
    return b


def build_bus_driver(b):
    """Водитель автобуса: китель, рубашка с галстуком, погоны, фуражка."""
    build_body(
        b,
        top="BusJacket",
        pants="BusPants",
        shoes="ShoeBlack",
        sole="ShoeBlackSole",
        hair="Hair",
        hair_style="cap_hair",
    )
    # рубашка в вырезе, галстук, лацканы
    b.box("Chest", "BusShirt", (0, -0.126, 1.400), (0.150, 0.030, 0.230), bevel=0.016)
    b.box("Chest", "BusTie", (0, -0.144, 1.352), (0.040, 0.018, 0.190), bevel=0.008)
    b.box("Chest", "BusTie", (0, -0.142, 1.452), (0.046, 0.022, 0.038), bevel=0.010)
    for s in (-1, 1):
        b.box("Chest", "BusJacketDark", (s * 0.098, -0.138, 1.386), (0.074, 0.024, 0.246), bevel=0.012, rot=(0, 0, s * 7))
        # погоны
        b.box("Chest", "BusJacket", (s * 0.148, 0.004, 1.480), (0.132, 0.086, 0.026), bevel=0.010)
        b.box("Chest", "BusGold", (s * 0.148, 0.004, 1.496), (0.106, 0.034, 0.008), bevel=0.003)
        # пуговицы
        for z in (1.296, 1.360, 1.424):
            b.ball("Chest", "BusGold", (s * 0.038, -0.146, z), (0.024, 0.012, 0.024), segs=10, rings=6)
    # нагрудный знак
    b.box("Chest", "BusGold", (-0.108, -0.144, 1.318), (0.066, 0.010, 0.026), bevel=0.004)
    # фуражка
    b.limb("Head", "BusJacket", (0, 0.004, 1.718), (0, 0.004, 1.822), 0.112, 0.102, verts=24)
    b.ring("Head", "BusJacketDark", (0, 0.004, 1.722), 0.114, 0.013, segs=26)
    b.box("Head", "TaxiCap", (0, -0.126, 1.738), (0.208, 0.148, 0.022), bevel=0.008, rot=(-8, 0, 0))
    b.box("Head", "BusGold", (0, -0.104, 1.774), (0.054, 0.016, 0.028), bevel=0.006)
    # ремень с бляхой
    b.ring("Hips", "ShoeBlack", (0, 0, 1.046), 0.168, 0.020, depth=0.76)
    b.box("Hips", "BusGold", (0, -0.126, 1.046), (0.050, 0.014, 0.034), bevel=0.006)
    return b


def build_fsb(b):
    """Боец ФСБ: балаклава, белая маска, бронежилет, наколенники, перчатки."""
    build_body(
        b,
        top="FsbFabric",
        pants="FsbBlack",
        shoes="FsbRubber",
        sole="FsbRubber",
        skin="FsbRubber",
        hands="FsbBlack",
        hair="FsbBlack",
        hair_style="bald",
        face=False,
    )
    # --- балаклава и воротник
    b.ball("Head", "FsbBlack", (0, 0.006, 1.650), (0.196, 0.216, 0.260), segs=22, rings=14)
    b.limb("Neck", "FsbBlack", (0, 0, 1.442), (0, 0, 1.590), 0.074, 0.066, verts=16)
    # --- белая маска
    b.box("Head", "FsbMask", (0, -0.098, 1.634), (0.152, 0.058, 0.186), bevel=0.032)
    for s in (-1, 1):
        b.box("Head", "FsbRubber", (s * 0.040, -0.130, 1.664), (0.048, 0.014, 0.024), bevel=0.006)
        b.box("Head", "FsbBlack", (s * 0.090, -0.006, 1.646), (0.026, 0.180, 0.028), bevel=0.006)
    b.box("Head", "FsbRubber", (0, -0.130, 1.584), (0.054, 0.014, 0.014), bevel=0.004)
    b.box("Head", "FsbRubber", (0, -0.114, 1.560), (0.030, 0.030, 0.036), bevel=0.008)

    # --- бронежилет
    b.taper("Chest", "FsbArmor", 1.190, 1.492, 0.194, 0.212, depth=0.70)
    b.box("Chest", "FsbArmor", (0, -0.146, 1.348), (0.296, 0.048, 0.258), bevel=0.024)
    b.box("Chest", "FsbArmor", (0, 0.146, 1.348), (0.296, 0.048, 0.244), bevel=0.024)
    b.taper("Spine", "FsbArmor", 1.028, 1.200, 0.164, 0.184, depth=0.74)
    for s in (-1, 1):
        b.box("Chest", "FsbBlack", (s * 0.124, 0.004, 1.452), (0.078, 0.250, 0.028), bevel=0.008, rot=(0, s * 5, 0))
        b.box("Chest", "FsbPatch", (s * 0.128, -0.162, 1.392), (0.058, 0.008, 0.044), bevel=0.004)
    # рация и антенна
    b.box("Chest", "FsbBlack", (-0.170, -0.120, 1.448), (0.054, 0.060, 0.084), bevel=0.010)
    b.limb("Chest", "FsbRubber", (-0.170, -0.098, 1.488), (-0.170, -0.094, 1.582), 0.008, 0.006, verts=8)
    # подсумки и ремень
    for x in (-0.106, 0.0, 0.106):
        b.box("Spine", "FsbArmor", (x, -0.132, 1.104), (0.086, 0.064, 0.100), bevel=0.014)
    b.ring("Hips", "FsbRubber", (0, 0, 1.040), 0.170, 0.022, depth=0.76)
    b.box("Hips", "FsbMetal", (0, -0.130, 1.040), (0.048, 0.014, 0.032), bevel=0.006)

    # --- наколенники, налокотники, кобура, ботинки
    for s, side in ((1.0, "Left"), (-1.0, "Right")):
        b.ball("UpperLeg.%s" % side, "FsbArmor", (s * 0.100, -0.036, 0.546), (0.142, 0.104, 0.150), segs=18, rings=10)
        b.ball("UpperArm.%s" % side, "FsbArmor", (s * 0.224, 0.022, 1.220), (0.108, 0.114, 0.106), segs=14, rings=9)
        b.ring("LowerArm.%s" % side, "FsbBlack", (s * 0.232, 0, 1.006), 0.038, 0.014, segs=14)
        b.limb("LowerLeg.%s" % side, "FsbRubber", (s * 0.100, 0, 0.266), (s * 0.100, 0, 0.108), 0.076, 0.072, verts=16)
        b.box("Foot.%s" % side, "FsbRubber", (s * 0.100, -0.052, 0.017), (0.134, 0.268, 0.034), bevel=0.010)
    b.box("UpperLeg.Right", "FsbArmor", (-0.170, -0.018, 0.706), (0.058, 0.086, 0.168), bevel=0.014)
    b.box("UpperLeg.Right", "FsbRubber", (-0.170, -0.018, 0.800), (0.046, 0.048, 0.056), bevel=0.010)
    return b


CHARACTERS = {
    "citizen": {"build": build_citizen, "ru": "Гражданин", "title": "CITIZEN"},
    "taxi_driver": {"build": build_taxi_driver, "ru": "Водитель такси", "title": "TAXI DRIVER"},
    "bus_driver": {"build": build_bus_driver, "ru": "Водитель автобуса", "title": "BUS DRIVER"},
    "fsb": {"build": build_fsb, "ru": "Боец ФСБ", "title": "FSB OPERATOR"},
}

# --------------------------------------------------------------------------------------
# Скелет (имена совместимы с Unity Humanoid auto-map)
# --------------------------------------------------------------------------------------

BONES = [
    ("Hips", (0, 0, 0.945), (0, 0, 1.058), None, (0, -1, 0)),
    ("Spine", (0, 0, 1.058), (0, 0, 1.215), "Hips", (0, -1, 0)),
    ("Chest", (0, 0, 1.215), (0, 0, 1.455), "Spine", (0, -1, 0)),
    ("Neck", (0, 0, 1.455), (0, 0, 1.560), "Chest", (0, -1, 0)),
    ("Head", (0, 0, 1.560), (0, 0, 1.778), "Neck", (0, -1, 0)),
    ("Shoulder.Left", (0.035, 0, 1.418), (0.178, 0, 1.440), "Chest", (0, 0, 1)),
    ("UpperArm.Left", (ARM_X, 0, 1.448), (0.224, 0, 1.214), "Shoulder.Left", (0, -1, 0)),
    ("LowerArm.Left", (0.224, 0, 1.214), (0.232, 0, 0.988), "UpperArm.Left", (0, -1, 0)),
    ("Hand.Left", (0.232, 0, 0.988), (0.234, 0, 0.870), "LowerArm.Left", (0, -1, 0)),
    ("UpperLeg.Left", (LEG_X, 0, 0.950), (0.098, 0, 0.505), "Hips", (0, -1, 0)),
    ("LowerLeg.Left", (0.098, 0, 0.505), (0.100, 0, 0.118), "UpperLeg.Left", (0, -1, 0)),
    ("Foot.Left", (0.100, 0, 0.118), (0.100, -0.128, 0.020), "LowerLeg.Left", (0, 0, 1)),
    ("Toes.Left", (0.100, -0.128, 0.020), (0.100, -0.205, 0.020), "Foot.Left", (0, 0, 1)),
]


def _mirror(name):
    return name[: -len(".Left")] + ".Right" if name.endswith(".Left") else name


def _mirror_vec(v):
    return (-v[0], v[1], v[2])


def build_rig():
    arm_data = bpy.data.armatures.new("Armature")
    rig = bpy.data.objects.new("Armature", arm_data)
    bpy.context.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    spec = []
    for name, head, tail, parent, roll in BONES:
        spec.append((name, head, tail, parent, roll))
        if name.endswith(".Left"):
            par = parent
            if par and par.endswith(".Left"):
                par = _mirror(par)
            spec.append((_mirror(name), _mirror_vec(head), _mirror_vec(tail), par, _mirror_vec(roll)))

    for name, head, tail, parent, roll in spec:
        eb = arm_data.edit_bones.new(name)
        eb.head = Vector(head)
        eb.tail = Vector(tail)
        eb.align_roll(Vector(roll))
        eb.use_deform = True
    for name, head, tail, parent, roll in spec:
        if parent:
            arm_data.edit_bones[name].parent = arm_data.edit_bones[parent]
            arm_data.edit_bones[name].use_connect = False

    bpy.ops.object.mode_set(mode="OBJECT")
    for pb in rig.pose.bones:
        pb.rotation_mode = "XYZ"
    rig.select_set(False)
    return rig


def skin_mesh(body, rig):
    mod = body.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    mod.use_vertex_groups = True
    mod.use_bone_envelopes = False
    body.parent = rig
    body.matrix_parent_inverse = rig.matrix_world.inverted()
    return body


# --------------------------------------------------------------------------------------
# Позы и анимации
# --------------------------------------------------------------------------------------


def P(
    lean=0.0, twist=0.0, head=0.0, head_yaw=0.0,
    swing_l=0.0, swing_r=0.0, abduct_l=0.0, abduct_r=0.0,
    elbow_l=0.0, elbow_r=0.0, twist_arm_l=0.0, twist_arm_r=0.0,
    legf_l=0.0, legf_r=0.0, legout_l=0.0, legout_r=0.0,
    knee_l=0.0, knee_r=0.0, ankle_l=0.0, ankle_r=0.0, toes_l=0.0, toes_r=0.0,
    hips_up=0.0, hips_fwd=0.0, hips_x=0.0, hips_turn=0.0, hips_roll=0.0,
):
    """Поза по «человеческим» параметрам (градусы, метры).

    После align_roll у всех костей: +X локально = вперёд (для позвоночника вперёд = -X),
    +Z локально = отведение наружу для левой стороны (для правой знак зеркалится).
    """
    d = {}
    d["Hips"] = {"r": (-lean * 0.25 + hips_roll, hips_turn, 0.0), "l": (hips_x, hips_up, hips_fwd)}
    d["Spine"] = {"r": (-lean * 0.40, twist * 0.45, 0.0)}
    d["Chest"] = {"r": (-lean * 0.45, twist * 0.55, 0.0)}
    d["Neck"] = {"r": (lean * 0.35, 0.0, 0.0)}
    d["Head"] = {"r": (head, head_yaw, 0.0)}
    for side, s, sw, ab, el, tw in (
        ("Left", 1.0, swing_l, abduct_l, elbow_l, twist_arm_l),
        ("Right", -1.0, swing_r, abduct_r, elbow_r, twist_arm_r),
    ):
        d["Shoulder.%s" % side] = {"r": (0.0, 0.0, 0.0)}
        d["UpperArm.%s" % side] = {"r": (sw, tw, s * ab)}
        d["LowerArm.%s" % side] = {"r": (el, 0.0, 0.0)}
        d["Hand.%s" % side] = {"r": (0.0, 0.0, 0.0)}
    for side, s, lf, lo, kn, an, to in (
        ("Left", 1.0, legf_l, legout_l, knee_l, ankle_l, toes_l),
        ("Right", -1.0, legf_r, legout_r, knee_r, ankle_r, toes_r),
    ):
        d["UpperLeg.%s" % side] = {"r": (lf, 0.0, s * lo)}
        d["LowerLeg.%s" % side] = {"r": (-kn, 0.0, 0.0)}
        d["Foot.%s" % side] = {"r": (an, 0.0, 0.0)}
        d["Toes.%s" % side] = {"r": (to, 0.0, 0.0)}
    return d


def _mirror_pose(kw):
    out = dict(kw)
    for a, bb in (
        ("swing_l", "swing_r"), ("abduct_l", "abduct_r"), ("elbow_l", "elbow_r"),
        ("twist_arm_l", "twist_arm_r"), ("legf_l", "legf_r"), ("legout_l", "legout_r"),
        ("knee_l", "knee_r"), ("ankle_l", "ankle_r"), ("toes_l", "toes_r"),
    ):
        out[a] = kw.get(bb, 0.0)
        out[bb] = kw.get(a, 0.0)
    out["twist"] = -kw.get("twist", 0.0)
    out["hips_turn"] = -kw.get("hips_turn", 0.0)
    out["head_yaw"] = -kw.get("head_yaw", 0.0)
    return out


def _assign_action(rig, act):
    ad = rig.animation_data or rig.animation_data_create()
    ad.action = act
    # Blender 4.4+/5.x: слотовые экшены — нужно явно включить слот, иначе поза не применяется
    if hasattr(ad, "action_slot"):
        try:
            if act is not None and len(act.slots):
                ad.action_slot = act.slots[0]
        except Exception:
            pass
    return ad


def build_action(rig, name, keys, frame_end):
    act = bpy.data.actions.new(name)
    act.use_fake_user = True
    _assign_action(rig, act)
    for frame, kw in keys:
        pose = P(**kw)
        for bone, tr in pose.items():
            pb = rig.pose.bones[bone]
            pb.rotation_euler = Euler([math.radians(a) for a in tr["r"]], "XYZ")
            pb.keyframe_insert("rotation_euler", frame=frame)
            pb.location = Vector(tr.get("l", (0.0, 0.0, 0.0)))
            pb.keyframe_insert("location", frame=frame)
    act["atagi_end"] = frame_end
    return act


REST = dict(swing_l=2.0, swing_r=2.0, abduct_l=3.0, abduct_r=3.0, elbow_l=8.0, elbow_r=8.0)


def anim_idle():
    a = dict(REST, lean=1.0)
    b = dict(REST, lean=2.2, elbow_l=12, elbow_r=12, hips_up=0.006, head=1.5, twist=1.2)
    c = dict(REST, lean=1.2, elbow_l=9, elbow_r=9, hips_up=-0.003, head=-0.6, twist=-0.8)
    return [(1, a), (32, b), (64, c), (96, a)], 96


def anim_walk():
    contact = dict(
        lean=3.0, legf_l=26, knee_l=6, ankle_l=8, legf_r=-22, knee_r=16, ankle_r=-12,
        toes_r=-18, swing_l=-24, swing_r=26, elbow_l=16, elbow_r=28, hips_turn=5, twist=-5,
        hips_up=-0.068, head=1.0,
    )
    passing = dict(
        lean=2.0, legf_l=2, knee_l=4, legf_r=12, knee_r=52, ankle_r=-14,
        swing_l=-8, swing_r=10, elbow_l=14, elbow_r=18, hips_up=0.004,
    )
    return [
        (1, contact), (5, _mirror_pose(contact)),
        (9, passing), (13, _mirror_pose(passing)),
        (17, contact), (21, _mirror_pose(contact)),
        (25, passing), (29, _mirror_pose(passing)),
        (33, contact),
    ], 32


def anim_run():
    contact = dict(
        lean=13.0, legf_l=44, knee_l=22, ankle_l=6, legf_r=-32, knee_r=66, ankle_r=-16,
        swing_l=-52, swing_r=54, elbow_l=72, elbow_r=80, hips_turn=7, twist=-8,
        hips_up=-0.155, head=3.0,
    )
    flight = dict(
        lean=12.0, legf_l=8, knee_l=88, legf_r=32, knee_r=44, ankle_r=-10,
        swing_l=-22, swing_r=24, elbow_l=84, elbow_r=88, hips_up=0.030, head=2.0,
    )
    return [
        (1, contact), (6, flight), (11, _mirror_pose(contact)),
        (16, _mirror_pose(flight)), (21, contact),
    ], 20


def anim_punch():
    rest = dict(REST, lean=1.0)
    wind = dict(REST, lean=-2.0, twist=-22, swing_r=-44, elbow_r=98, abduct_r=14,
                swing_l=16, elbow_l=34, legf_r=-6, knee_r=12, hips_turn=-8, head=-2)
    hit = dict(REST, lean=9.0, twist=26, swing_r=84, elbow_r=6, abduct_r=2,
               swing_l=-26, elbow_l=28, hips_fwd=0.055, legf_l=6, knee_l=8,
               hips_up=-0.012, hips_turn=10, head=4)
    hold = dict(REST, lean=8.0, twist=22, swing_r=74, elbow_r=14, swing_l=-22,
                elbow_l=26, hips_fwd=0.045, hips_turn=9, head=3)
    return [(1, rest), (4, wind), (6, hit), (9, hold), (16, rest)], 16


def anim_arrest():
    rest = dict(REST, lean=1.0)
    step = dict(REST, lean=7.0, legf_r=24, knee_r=20, legf_l=-10, knee_l=8,
                swing_l=34, swing_r=40, elbow_l=48, elbow_r=42, hips_fwd=0.03,
                hips_up=-0.052, head=4)
    grab = dict(REST, lean=16.0, legf_r=28, knee_r=26, legf_l=-14, knee_l=10,
                hips_fwd=0.11, hips_up=-0.078, swing_l=88, swing_r=92, elbow_l=14,
                elbow_r=12, abduct_l=6, abduct_r=6, head=7)
    pull = dict(REST, lean=-6.0, legf_r=14, knee_r=30, legf_l=-6, knee_l=14,
                hips_up=-0.105, swing_l=54, swing_r=58, elbow_l=86, elbow_r=90, head=-3)
    return [(1, rest), (8, step), (16, grab), (24, pull), (34, pull), (44, rest)], 44


def anim_sit():
    base = dict(
        lean=5.0, hips_up=-0.480, hips_fwd=0.020,
        legf_l=80, legf_r=80, knee_l=78, knee_r=78, ankle_l=-6, ankle_r=-6,
        swing_l=44, swing_r=44, elbow_l=52, elbow_r=52, abduct_l=7, abduct_r=7,
    )
    b = dict(base, lean=7.0, elbow_l=56, elbow_r=56, head=2.0, hips_up=-0.474)
    return [(1, base), (48, b), (96, base)], 96


ANIMATIONS = {
    "Idle": anim_idle,
    "Walk": anim_walk,
    "Run": anim_run,
    "Punch": anim_punch,
    "Arrest": anim_arrest,
    "Sit": anim_sit,
}


KEY_CACHE = {}


def anim_keys(name):
    """Ключи анимации (с кэшем) — нужны и для экшенов, и для превью-поз."""
    if name not in KEY_CACHE:
        KEY_CACHE[name] = ANIMATIONS[name]()
    return KEY_CACHE[name]


def preview_pose(rig, name, key_index=0):
    """Поставить позу «как в кадре анимации» напрямую в кости (без экшенов)."""
    if rig.animation_data:
        for tr in rig.animation_data.nla_tracks:
            tr.mute = True
        rig.animation_data.action = None
    for pb in rig.pose.bones:
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
    keys = anim_keys(name)[0]
    kwargs = keys[max(0, min(key_index, len(keys) - 1))][1]
    for bone, tr in P(**kwargs).items():
        pb = rig.pose.bones[bone]
        pb.rotation_euler = Euler([math.radians(a) for a in tr["r"]], "XYZ")
        pb.location = Vector(tr.get("l", (0.0, 0.0, 0.0)))
    bpy.context.view_layer.update()


def push_nla(rig, actions):
    ad = rig.animation_data
    ad.action = None
    for act in actions:
        tr = ad.nla_tracks.new()
        tr.name = act.name
        strip = tr.strips.new(act.name, 1, act)
        strip.name = act.name
        try:
            strip.action_slot = act.slots[0]
        except Exception:
            pass
        strip.frame_start = 1
        strip.frame_end = max(2, act["atagi_end"])


def reset_to_rest(rig):
    """Снять NLA/экшен и вернуть позу покоя (превью; бинд-поза в Unity берётся из меша)."""
    ad = rig.animation_data
    if ad:
        for tr in ad.nla_tracks:
            tr.mute = True
        ad.action = None
    for pb in rig.pose.bones:
        pb.rotation_mode = "XYZ"
        pb.rotation_euler = (0.0, 0.0, 0.0)
        pb.location = (0.0, 0.0, 0.0)
        pb.scale = (1.0, 1.0, 1.0)
    bpy.context.view_layer.update()


def apply_pose(rig, action_name, frame):
    ad = rig.animation_data
    for tr in ad.nla_tracks:
        tr.mute = True
    _assign_action(rig, bpy.data.actions[action_name])
    bpy.context.scene.frame_set(frame)
    bpy.context.view_layer.update()


# --------------------------------------------------------------------------------------
# Сцена / сборка персонажа
# --------------------------------------------------------------------------------------


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.fps = FPS
    sc.unit_settings.system = "METRIC"
    sc.unit_settings.scale_length = 1.0
    sc.frame_start = 1
    sc.frame_end = 96


def make_character(slug):
    info = CHARACTERS[slug]
    b = Builder()
    info["build"](b)
    body = b.join(slug.capitalize())
    rig = build_rig()
    skin_mesh(body, rig)
    actions = []
    for name in ANIMATIONS:
        keys, end = anim_keys(name)
        actions.append(build_action(rig, name, keys, end))
    push_nla(rig, actions)
    return rig, body, actions


# --------------------------------------------------------------------------------------
# Экспорт
# --------------------------------------------------------------------------------------


def export_fbx(path):
    path.parent.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=str(path),
        use_selection=False,
        object_types={"ARMATURE", "MESH"},
        global_scale=1.0,
        apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS",
        axis_forward="-Z",
        axis_up="Y",
        bake_space_transform=False,
        use_mesh_modifiers=True,
        use_mesh_modifiers_render=False,
        mesh_smooth_type="FACE",
        use_tspace=True,
        use_triangles=True,
        use_custom_props=False,
        add_leaf_bones=False,
        primary_bone_axis="Y",
        secondary_bone_axis="X",
        use_armature_deform_only=True,
        path_mode="AUTO",
        embed_textures=False,
        bake_anim=True,
        bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=True,
        bake_anim_use_all_actions=False,
        bake_anim_force_startend_keying=True,
        bake_anim_step=1.0,
        bake_anim_simplify_factor=0.0,
    )


# --------------------------------------------------------------------------------------
# Студия и рендер
# --------------------------------------------------------------------------------------


def studio(res=(860, 1180), samples=48, transparent=False):
    sc = bpy.context.scene
    sc.render.engine = "CYCLES"
    sc.cycles.device = "CPU"
    sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    sc.cycles.max_bounces = 6
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = transparent
    sc.render.image_settings.file_format = "PNG"
    sc.view_settings.view_transform = "Standard"
    sc.view_settings.look = "None"

    world = bpy.data.worlds.new("StudioWorld")
    world.use_nodes = True
    bg = world.node_tree.nodes.get("Background")
    bg.inputs[0].default_value = rgb("#2f3742")
    bg.inputs[1].default_value = 0.55
    sc.world = world

    bpy.ops.mesh.primitive_plane_add(size=30, location=(0, 0, 0))
    floor = bpy.context.object
    floor.name = "StudioFloor"
    fm = bpy.data.materials.new("FloorMat")
    fm.use_nodes = True
    fb = fm.node_tree.nodes.get("Principled BSDF")
    fb.inputs["Base Color"].default_value = rgb("#545c6a")
    fb.inputs["Roughness"].default_value = 0.8
    floor.data.materials.append(fm)
    floor.select_set(False)

    def area(loc, rot, energy, size, color):
        bpy.ops.object.light_add(type="AREA", location=loc, rotation=[math.radians(a) for a in rot])
        lamp = bpy.context.object
        lamp.name = "Key" if energy > 600 else "Fill"
        lamp.data.energy = energy
        lamp.data.size = size
        lamp.data.color = rgb(color)[:3]
        lamp.select_set(False)

    area((-2.4, -3.2, 3.2), (44, 0, -36), 780, 3.2, "#fff3e2")
    area((2.8, -2.6, 2.0), (64, 0, 46), 300, 2.8, "#cfe0ff")
    area((0.6, 3.4, 3.2), (56, 0, 172), 520, 2.6, "#ffe3c0")

    bpy.ops.object.camera_add(location=(0.0, -6.5, 0.90), rotation=(math.radians(90), 0, 0))
    cam_front = bpy.context.object
    cam_front.name = "CamFront"
    cam_front.data.type = "ORTHO"
    cam_front.data.ortho_scale = 2.05

    bpy.ops.object.camera_add(location=(2.35, -5.6, 1.62),
                              rotation=(math.radians(83), 0, math.radians(22.5)))
    cam_3q = bpy.context.object
    cam_3q.name = "Cam3Q"
    cam_3q.data.type = "PERSP"
    cam_3q.data.lens = 85.0
    sc.camera = cam_front
    return {"front": cam_front, "3q": cam_3q}


def render_to(path, frame=1, cam=None):
    sc = bpy.context.scene
    if cam is not None:
        sc.camera = cam
    sc.frame_set(frame)
    path = Path(path)
    path.parent.mkdir(parents=True, exist_ok=True)
    sc.render.filepath = str(path)
    bpy.ops.render.render(write_still=True)
    print("   render ->", path.name)


# --------------------------------------------------------------------------------------
# main
# --------------------------------------------------------------------------------------


def parse_args():
    argv = sys.argv
    argv = argv[argv.index("--") + 1:] if "--" in argv else argv[1:]
    opts = {"mode": "all", "only": None, "render": True}
    i = 0
    while i < len(argv):
        a = argv[i]
        if a == "--mode" and i + 1 < len(argv):
            opts["mode"] = argv[i + 1]
            i += 2
        elif a == "--only" and i + 1 < len(argv):
            opts["only"] = [s.strip() for s in argv[i + 1].split(",") if s.strip()]
            i += 2
        elif a == "--no-render":
            opts["render"] = False
            i += 1
        else:
            i += 1
    return opts


POSE_SHOTS = [("Idle", 0), ("Walk", 0), ("Punch", 2), ("Sit", 0)]


def main():
    opts = parse_args()
    slugs = opts["only"] or list(CHARACTERS.keys())
    mode = opts["mode"]
    MODELS_DIR.mkdir(parents=True, exist_ok=True)
    CHARS_DIR.mkdir(parents=True, exist_ok=True)

    for slug in slugs:
        print("=" * 72)
        print("BUILD", slug)
        reset_scene()
        rig, body, actions = make_character(slug)
        mw = body.matrix_world
        co = [mw @ v.co for v in body.data.vertices]
        xs = [v.x for v in co]
        ys = [v.y for v in co]
        zs = [v.z for v in co]
        tri = sum(len(p.vertices) - 2 for p in body.data.polygons)
        print("  verts=%d tris=%d height=%.3f width=%.3f depth=%.3f bones=%d actions=%s" % (
            len(body.data.vertices), tri, max(zs) - min(zs), max(xs) - min(xs),
            max(ys) - min(ys), len(rig.data.bones), ",".join(a.name for a in actions)))

        if mode in ("all", "models"):
            out = CHARS_DIR / ("%s.fbx" % slug)
            export_fbx(out)
            if slug == "citizen":
                export_fbx(MODELS_DIR / "character.fbx")
            print("  -> %s (%.0f KB)" % (out.relative_to(ROOT), out.stat().st_size / 1024.0))

        if opts["render"] and mode in ("all", "render", "poses", "qa"):
            reset_to_rest(rig)
            if mode == "qa":
                studio(res=(430, 600), samples=16)
                render_to(Path("/tmp") / ("qa_%s_front.png" % slug), cam=bpy.context.scene.camera)
                render_to(Path("/tmp") / ("qa_%s_3q.png" % slug), cam=bpy.context.scene.objects["Cam3Q"])
                for name, key in POSE_SHOTS:
                    preview_pose(rig, name, key)
                    render_to(Path("/tmp") / ("qa_%s_%s.png" % (slug, name.lower())),
                              frame=1, cam=bpy.context.scene.objects["Cam3Q"])
            else:
                cams = studio()
                if mode != "poses":
                    render_to(RENDER_DIR / ("%s_front.png" % slug), cam=cams["front"])
                    render_to(RENDER_DIR / ("%s_3q.png" % slug), cam=cams["3q"])
                for name, key in POSE_SHOTS:
                    preview_pose(rig, name, key)
                    cam = cams["front"]
                    if name == "Sit":
                        cam.location = (0.0, -6.5, 0.78)
                        cam.data.ortho_scale = 1.92
                    else:
                        cam.location = (0.0, -6.5, 0.90)
                        cam.data.ortho_scale = 2.05
                    render_to(RENDER_DIR / ("%s_pose_%s.png" % (slug, name.lower())),
                              frame=1, cam=cam)

    print("=" * 72)
    print("DONE", len(slugs), "character(s)")


if __name__ == "__main__":
    main()
