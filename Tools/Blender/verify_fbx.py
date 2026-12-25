# -*- coding: utf-8 -*-
"""
Проверка FBX-персонажей без Unity: масштаб, ориентация, кости, клипы, работа анимации.

    python Tools/Blender/verify_fbx.py                       # все модели в Characters/
    blender --background --python Tools/Blender/verify_fbx.py -- --single fsb

Печатает по каждому файлу:
  * габариты (рост ~1.8 м, ноги на 0, лицо в −Y у Blender = +Z у Unity),
  * число костей и их имена, число групп вершин,
  * список клипов и число ключей,
  * контроль анимации: куда уходит кисть правой руки на кадре удара.
"""

import sys
from pathlib import Path

import bpy
from mathutils import Vector

ROOT = Path(__file__).resolve().parents[2]
CHARS = ROOT / "Assets" / "Resources" / "Models" / "Characters"

EXPECT_BONES = 21


def check(path: Path):
    print("=" * 78)
    print("FBX:", path.name, "(%.0f KB)" % (path.stat().st_size / 1024.0))
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))

    objs = list(bpy.context.scene.objects)
    mesh = next((o for o in objs if o.type == "MESH"), None)
    arm = next((o for o in objs if o.type == "ARMATURE"), None)
    if mesh is None or arm is None:
        print("  !! нет меша или арматуры")
        return False

    dg = bpy.context.evaluated_depsgraph_get()
    me = mesh.evaluated_get(dg).to_mesh()
    mw = mesh.matrix_world
    co = [mw @ v.co for v in me.vertices]
    x0, x1 = min(c.x for c in co), max(c.x for c in co)
    y0, y1 = min(c.y for c in co), max(c.y for c in co)
    z0, z1 = min(c.z for c in co), max(c.z for c in co)
    tris = sum(len(p.vertices) - 2 for p in me.polygons)
    mesh.evaluated_get(dg).to_mesh_clear()
    print("  меш: verts=%d tris=%d  X %.3f..%.3f  Y %.3f..%.3f  Z %.3f..%.3f"
          % (len(co), tris, x0, x1, y0, y1, z0, z1))
    ok = True
    h = z1 - z0
    if not (1.70 <= h <= 1.90):
        print("  !! подозрительный рост: %.3f м" % h)
        ok = False
    if abs(z0) > 0.02:
        print("  !! ноги не на нуле: z0=%.3f" % z0)
        ok = False
    if not (y1 - y0) < (x1 - x0):
        print("  ?? глубина больше ширины — проверь ориентацию")
    print("  группы вершин: %d" % len(mesh.vertex_groups))
    print("  кости: %d %s" % (len(arm.data.bones), "OK" if len(arm.data.bones) == EXPECT_BONES else "!! ожидалось %d" % EXPECT_BONES))
    names = sorted(b.name for b in arm.data.bones)
    print("    " + ", ".join(names))

    clips = sorted(a.name for a in bpy.data.actions)
    print("  клипы: %s" % ", ".join(clips) if clips else "  клипы: НЕТ")
    for need in ("Idle", "Walk", "Run", "Punch", "Arrest", "Sit"):
        if not any(need in c for c in clips):
            print("  !! нет клипа", need)
            ok = False

    # контроль деформации: клип Punch, кадр 6 — правая кисть должна уйти вперёд (-Y)
    punch = next((a for a in bpy.data.actions if "Punch" in a.name), None)
    if punch is not None and arm.animation_data is not None:
        arm.animation_data.action = punch
        try:
            if len(punch.slots):
                arm.animation_data.action_slot = punch.slots[0]
        except Exception:
            pass
        bpy.context.scene.frame_set(6)
        bpy.context.view_layer.update()
        ev = arm.evaluated_get(bpy.context.evaluated_depsgraph_get())
        hand = ev.pose.bones.get("Hand.Right") or ev.pose.bones.get("Hand.R")
        head = ev.pose.bones.get("Head")
        if hand is not None:
            p = hand.head
            print("  Punch @6: Hand right head = (%.2f, %.2f, %.2f)" % (p.x, p.y, p.z))
            if p.y > -0.30:
                print("  !! кисть не выброшена вперёд — проверь анимацию/веса")
                ok = False
        if head is not None:
            dg2 = bpy.context.evaluated_depsgraph_get()
            me2 = mesh.evaluated_get(dg2).to_mesh()
            zs = [(mesh.matrix_world @ v.co).z for v in me2.vertices]
            mesh.evaluated_get(dg2).to_mesh_clear()
            print("  Punch @6: рост деформированного меша %.3f м" % (max(zs) - min(zs)))
    print("  ИТОГ:", "OK" if ok else "ЕСТЬ ЗАМЕЧАНИЯ")
    return ok


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    single = None
    if "--single" in argv:
        single = argv[argv.index("--single") + 1]
    files = sorted(CHARS.glob("*.fbx")) if single is None else [CHARS / ("%s.fbx" % single)]
    good = 0
    for f in files:
        if check(f):
            good += 1
    print("=" * 78)
    print("Проверено: %d/%d без замечаний" % (good, len(files)))


if __name__ == "__main__":
    main()
