"""Quita la malla (piel) de los FBX de animación de Mixamo y deja solo esqueleto + animación.

Uso (Blender en modo consola):
  blender -b --factory-startup --python Tools/quitar_piel_clips.py -- CARPETA_ENTRADA CARPETA_SALIDA

Para cada *.fbx de la entrada: importa, borra las mallas, comprueba que queda una armadura con una
acción y exporta a la salida con el mismo nombre (con huesos hoja como el original de Mixamo, para no perder la cabeza ni las puntas al reimportar; animación horneada sin simplificar).
Los clips de Mixamo descargados «With Skin» pesan ≈4 MB; sin piel, una fracción. Unity crea el avatar
Humanoid desde el propio archivo, así que no necesita la malla.
"""
import glob
import os
import sys

import bpy


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if len(argv) != 2:
        print("PIEL_ERROR uso: -- CARPETA_ENTRADA CARPETA_SALIDA")
        sys.exit(1)
    source, target = (os.path.abspath(a) for a in argv)
    os.makedirs(target, exist_ok=True)
    files = sorted(glob.glob(os.path.join(source, "*.fbx")))
    if not files:
        print("PIEL_ERROR no hay FBX en " + source)
        sys.exit(1)
    failed = 0
    for path in files:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=path, automatic_bone_orientation=False, ignore_leaf_bones=True)
        armatures = [o for o in bpy.data.objects if o.type == "ARMATURE"]
        action = armatures[0].animation_data.action if armatures and armatures[0].animation_data else None
        if len(armatures) != 1 or action is None:
            print(f"PIEL_ERROR {os.path.basename(path)}: se esperaba una armadura con animación")
            failed += 1
            continue
        for o in [o for o in bpy.data.objects if o.type != "ARMATURE"]:
            bpy.data.objects.remove(o, do_unlink=True)
        start, end = (int(round(f)) for f in action.frame_range)
        bpy.context.scene.frame_start, bpy.context.scene.frame_end = start, end
        out = os.path.join(target, os.path.basename(path))
        bpy.ops.export_scene.fbx(filepath=out, object_types={"ARMATURE"}, add_leaf_bones=True,
                                 bake_anim=True, bake_anim_use_all_actions=False, bake_anim_use_nla_strips=False,
                                 bake_anim_simplify_factor=0.0, bake_anim_force_startend_keying=True,
                                 apply_scale_options="FBX_SCALE_NONE")
        print(f"PIEL_OK {os.path.basename(path)}: {end - start + 1} fotogramas, "
              f"{os.path.getsize(path) // 1024} KB -> {os.path.getsize(out) // 1024} KB")
    sys.exit(1 if failed else 0)


main()
