"""Limpia en Blender un personaje con rig de Mixamo y lo deja listo para Unity (Humanoid).

Uso (Blender en modo consola, sin interfaz):
  blender -b --factory-startup --python Tools/limpiar_rig_mixamo.py -- ENTRADA.fbx SALIDA.fbx [--poses CARPETA]

Qué hace:
  1. Importa el FBX de Mixamo (con piel) y comprueba que tenga armadura y malla con pesos.
  2. Aplica rotación y escala, lleva los pies a y = 0 y el centro a x = z = 0, y escala a 1,78 m
     (BrawlAutoRig.TargetHeight, la misma altura que usa el juego hoy).
  3. Recalcula normales hacia fuera y une vértices duplicados por distancia (0,1 mm).
  4. Pesos: borra influencias < 0,01, deja como máximo 4 huesos por vértice (lo que usa Unity)
     y normaliza. Informa de vértices sin peso.
  5. Exporta FBX para Unity: Y arriba, -Z adelante, sin huesos hoja, sin animación, textura incrustada.
  6. Con --poses, renderiza poses extremas (brazos arriba y cruzados, rodilla alta, zancada, torso
     torcido) de frente y de perfil para revisar hombros, codos y caderas.

Solo lee la entrada y escribe la salida; no toca Assets/.
"""
import math
import os
import sys

import bpy
from mathutils import Euler, Quaternion, Vector

TARGET_HEIGHT = 1.78
MIN_WEIGHT = 0.01
MAX_INFLUENCES = 4

# Poses extremas: hueso de Mixamo (sin prefijo) -> lista de (eje del mundo, grados), en el espacio ya
# limpio: Z arriba, el personaje mira a -Y y su izquierda es +X. Cada giro se aplica sobre el eje
# indicado en la posición de reposo del hueso, así no depende de cómo orienta Mixamo cada hueso.
# Los ángulos de los brazos parten del reposo del modelo, la pose A de Meshy (brazos hacia abajo y
# afuera, ≈57° bajo la horizontal); la T-pose de la descarga es una pista de animación que se quita.
EXTREME_POSES = {
    "brazos_arriba": {"LeftArm": [("Y", -140)], "RightArm": [("Y", 140)],
                      "LeftForeArm": [("Y", -25)], "RightForeArm": [("Y", 25)]},
    "brazos_cruzados": {"LeftArm": [("X", -80)], "RightArm": [("X", -80)],
                        "LeftForeArm": [("Z", -90)], "RightForeArm": [("Z", 90)]},
    "rodilla_alta": {"LeftUpLeg": [("X", -100)], "LeftLeg": [("X", 120)], "Spine": [("X", 10)]},
    "zancada": {"LeftUpLeg": [("X", -60)], "LeftLeg": [("X", 40)], "RightUpLeg": [("X", 45)], "RightLeg": [("X", 60)]},
    "torso_torcido": {"Spine": [("Z", 35)], "Spine1": [("Z", 25)], "Spine2": [("X", 15)], "LeftArm": [("Y", -50)]},
}


def fail(message):
    print("LIMPIEZA_ERROR " + message)
    sys.exit(1)


def args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if len(argv) < 2:
        fail("uso: -- ENTRADA.fbx SALIDA.fbx [--poses CARPETA]")
    poses = None
    if "--poses" in argv:
        i = argv.index("--poses")
        if i + 1 >= len(argv):
            fail("--poses necesita una carpeta")
        poses = os.path.abspath(argv[i + 1])
    return os.path.abspath(argv[0]), os.path.abspath(argv[1]), poses


def bone(armature, short):
    for b in armature.pose.bones:
        if b.name == short or b.name.endswith(":" + short) or b.name.endswith("_" + short):
            return b
    return None


def world_bounds(objects):
    """Límites en el mundo de la malla ya deformada por la armadura (no de la malla en bruto)."""
    bpy.context.view_layer.update()
    depsgraph = bpy.context.evaluated_depsgraph_get()
    lo = Vector((math.inf,) * 3)
    hi = Vector((-math.inf,) * 3)
    for o in objects:
        evaluated = o.evaluated_get(depsgraph)
        mesh = evaluated.to_mesh()
        for v in mesh.vertices:
            p = evaluated.matrix_world @ v.co
            lo = Vector(map(min, lo, p))
            hi = Vector(map(max, hi, p))
        evaluated.to_mesh_clear()
    return lo, hi


def apply_to_all(armature, meshes, **kwargs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in [armature, *meshes]:
        o.select_set(True)
    bpy.context.view_layer.objects.active = armature
    bpy.ops.object.transform_apply(**kwargs)


def clean_weights(mesh):
    removed = 0
    trimmed = 0
    unweighted = 0
    names = {g.index: g for g in mesh.vertex_groups}
    for v in mesh.data.vertices:
        entries = sorted(((g.weight, g.group) for g in v.groups), reverse=True)
        for w, gi in entries:
            if w < MIN_WEIGHT:
                names[gi].remove([v.index])
                removed += 1
        entries = [(w, gi) for w, gi in entries if w >= MIN_WEIGHT]
        for w, gi in entries[MAX_INFLUENCES:]:
            names[gi].remove([v.index])
            trimmed += 1
        kept = entries[:MAX_INFLUENCES]
        total = sum(w for w, _ in kept)
        if total <= 0:
            unweighted += 1
            continue
        for w, gi in kept:
            names[gi].add([v.index], w / total, "REPLACE")
    return removed, trimmed, unweighted


def render_poses(armature, meshes, folder):
    os.makedirs(folder, exist_ok=True)
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x = 640
    scene.render.resolution_y = 720
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    cam_data = bpy.data.cameras.new("RevisionCam")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = TARGET_HEIGHT * 1.35
    cam = bpy.data.objects.new("RevisionCam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam
    views = {"frente": (Vector((0, -6, TARGET_HEIGHT / 2)), Euler((math.radians(90), 0, 0))),
             "perfil": (Vector((6, 0, TARGET_HEIGHT / 2)), Euler((math.radians(90), 0, math.radians(90))))}
    # El FBX de Mixamo trae una pista con la T-pose que pisaría cualquier pose puesta a mano.
    armature.animation_data_clear()
    missing = set()
    for name, rotations in {"reposo": {}, **EXTREME_POSES}.items():
        for pb in armature.pose.bones:
            pb.rotation_mode = "QUATERNION"
            pb.rotation_quaternion = (1, 0, 0, 0)
        for short, turns in rotations.items():
            pb = bone(armature, short)
            if pb is None:
                missing.add(short)
                continue
            # Giro sobre un eje del mundo, pasado al espacio local de reposo del hueso.
            rest = (armature.matrix_world.to_3x3() @ pb.bone.matrix_local.to_3x3()).to_quaternion()
            world = Quaternion()
            for axis, degrees in turns:
                world = Quaternion(Vector({"X": (1, 0, 0), "Y": (0, 1, 0), "Z": (0, 0, 1)}[axis]),
                                   math.radians(degrees)) @ world
            pb.rotation_quaternion = rest.inverted() @ world @ rest
        bpy.context.view_layer.update()
        for view, (loc, rot) in views.items():
            cam.location = loc
            cam.rotation_euler = rot
            scene.render.filepath = os.path.join(folder, f"pose_{name}_{view}.png")
            bpy.ops.render.render(write_still=True)
    for pb in armature.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0)
    if missing:
        print("LIMPIEZA_AVISO huesos no encontrados para poses: " + ", ".join(sorted(missing)))
    print(f"LIMPIEZA poses en {folder}")


def main():
    source, target, poses = args()
    if not os.path.isfile(source):
        fail("no existe " + source)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=source, automatic_bone_orientation=False, ignore_leaf_bones=True)

    armatures = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if len(armatures) != 1:
        fail(f"se esperaba una armadura y hay {len(armatures)} (¿se descargó «With Skin»?)")
    if not meshes or not any(m.vertex_groups for m in meshes):
        fail("la malla no tiene pesos: el FBX no viene con piel de Mixamo")
    armature = armatures[0]

    # 0. Rig de Meshy con plantilla «Mixamo»: mismos huesos pero la columna va numerada al revés
    #    (Spine02 es la de abajo) y el cuello en minúscula. Se pasa a los nombres de Mixamo para que el
    #    avatar Humanoid de Unity mapee columna, pecho y cuello en su sitio.
    if "Spine02" in armature.data.bones and "Spine1" not in armature.data.bones:
        renames = {"Spine": "Spine2", "Spine01": "Spine1", "Spine02": "Spine", "neck": "Neck", "head_end": "HeadTop_End"}
        for old in ("Spine", "Spine01", "Spine02"):  # por pasos para no chocar con nombres que ya existen
            armature.data.bones[old].name = old + "_meshy"
        for old, new in renames.items():
            b = armature.data.bones.get(old + "_meshy") or armature.data.bones.get(old)
            if b is not None:
                b.name = new
        print("LIMPIEZA huesos de Meshy renombrados a la nomenclatura de Mixamo")

    # 1. Rotación y escala aplicadas a todo (Mixamo suele traer la armadura girada 90° y a escala 0,01).
    apply_to_all(armature, meshes, location=False, rotation=True, scale=True)

    # 2. Altura objetivo, pies en el suelo, centrado. Mixamo puede tomar metros por centímetros, así
    #    que la altura de llegada no se da por buena: siempre se reescala a TARGET_HEIGHT.
    lo, hi = world_bounds(meshes)
    height = hi.z - lo.z
    if height <= 0:
        fail("altura nula")
    print(f"LIMPIEZA altura de llegada {height:.4f} (unidades de Blender); factor {TARGET_HEIGHT / height:.3f}")
    armature.scale = (TARGET_HEIGHT / height,) * 3
    apply_to_all(armature, meshes, location=False, rotation=False, scale=True)
    lo, hi = world_bounds(meshes)
    armature.location -= Vector(((lo.x + hi.x) / 2, (lo.y + hi.y) / 2, lo.z))
    apply_to_all(armature, meshes, location=True, rotation=False, scale=False)

    # 3 y 4. Normales, duplicados y pesos.
    report = []
    for mesh in meshes:
        bpy.ops.object.select_all(action="DESELECT")
        mesh.select_set(True)
        bpy.context.view_layer.objects.active = mesh
        before = len(mesh.data.vertices)
        bpy.ops.object.mode_set(mode="EDIT")
        bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.mesh.remove_doubles(threshold=0.0001)
        bpy.ops.mesh.normals_make_consistent(inside=False)
        bpy.ops.object.mode_set(mode="OBJECT")
        merged = before - len(mesh.data.vertices)
        removed, trimmed, unweighted = clean_weights(mesh)
        tris = sum(len(p.vertices) - 2 for p in mesh.data.polygons)
        report.append(f"{mesh.name}: {len(mesh.data.vertices)} vértices, {tris} triángulos, {merged} unidos, "
                      f"{removed} pesos < {MIN_WEIGHT} borrados, {trimmed} recortados a {MAX_INFLUENCES}, {unweighted} sin peso")

    lo, hi = world_bounds(meshes)
    print(f"LIMPIEZA armadura {armature.name}: {len(armature.data.bones)} huesos; altura {hi.z - lo.z:.3f} m, "
          f"pies en {lo.z:.4f}")
    for line in report:
        print("LIMPIEZA " + line)
    missing = [b for b in ("Hips", "Spine", "Head", "LeftArm", "LeftForeArm", "LeftHand", "RightArm", "RightForeArm",
                           "RightHand", "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot")
               if bone(armature, b) is None]
    if missing:
        print("LIMPIEZA_AVISO faltan huesos que Unity Humanoid necesita: " + ", ".join(missing))

    if poses:
        render_poses(armature, meshes, poses)

    # 5. Exportar para Unity.
    os.makedirs(os.path.dirname(target), exist_ok=True)
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=target, use_selection=True, object_types={"ARMATURE", "MESH"},
                             apply_scale_options="FBX_SCALE_ALL", axis_forward="-Z", axis_up="Y",
                             add_leaf_bones=False, bake_anim=False, path_mode="COPY", embed_textures=True,
                             mesh_smooth_type="FACE")
    print("LIMPIEZA_OK " + target)


main()
