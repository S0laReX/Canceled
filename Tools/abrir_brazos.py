"""Separa los brazos del cuerpo (pose en A) en un OBJ preparado para Mixamo, cuando el auto-rig falla con los brazos pegados.

Uso (Blender en modo consola):
  blender -b --factory-startup --python Tools/abrir_brazos.py -- CARPETA NOMBRE HOMBRO_X,Z CODO_X,Z MUNECA_X,Z PUNTA_X,Z [GRADOS]

CARPETA contiene NOMBRE.obj, .mtl y _Albedo.png (salida de Tools/preparar_mixamo.py). Las articulaciones son las del
brazo que queda a la izquierda en la vista de frente (X negativa), en metros con el modelo a 1,78 m; el otro lado se
refleja. Crea un esqueleto temporal (columna, cabeza y brazos), pesa la malla con pesos automáticos, gira cada brazo
GRADOS (35 por defecto) hacia fuera desde el hombro, aplica la deformación, borra el esqueleto y reescribe NOMBRE.obj,
NOMBRE_OBJ.zip y la vista NOMBRE_frente_abierto.png. El OBJ original se guarda como NOMBRE_original.obj.
"""
import math
import os
import shutil
import sys
import zipfile

import bpy
from mathutils import Matrix, Vector


def parse(pair):
    x, z = (float(v) for v in pair.split(","))
    return x, z


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if len(argv) not in (6, 7):
        print("BRAZOS_ERROR uso: -- CARPETA NOMBRE HOMBRO_X,Z CODO_X,Z MUNECA_X,Z PUNTA_X,Z [GRADOS]")
        sys.exit(1)
    folder, name = argv[0], argv[1]
    joints = [parse(a) for a in argv[2:6]]
    degrees = float(argv[6]) if len(argv) == 7 else 35.0
    obj_path = os.path.join(folder, name + ".obj")
    original = os.path.join(folder, name + "_original.obj")
    if not os.path.exists(original):
        shutil.copyfile(obj_path, original)

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.obj_import(filepath=original, forward_axis="NEGATIVE_Z", up_axis="Y")
    mesh = [o for o in bpy.data.objects if o.type == "MESH"][0]
    verts = [mesh.matrix_world @ v.co for v in mesh.data.vertices]

    def depth(x, z, radius=.06):
        near = [v.y for v in verts if (v.x - x) ** 2 + (v.z - z) ** 2 < radius ** 2]
        return sum(near) / len(near) if near else 0.0

    top = max(v.z for v in verts)
    arm = bpy.data.armatures.new("Temporal")
    rig = bpy.data.objects.new("Temporal", arm)
    bpy.context.scene.collection.objects.link(rig)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")

    def bone(bname, head, tail, parent=None):
        b = arm.edit_bones.new(bname)
        b.head, b.tail = Vector(head), Vector(tail)
        if parent:
            b.parent = arm.edit_bones[parent]
            b.use_connect = (b.parent.tail - b.head).length < 1e-4
        return b

    sx, sz = joints[0]
    bone("Hips", (0, depth(0, .9), .45), (0, depth(0, .9), .95))
    bone("Spine", (0, depth(0, .9), .95), (0, depth(0, sz), sz), "Hips")
    bone("Head", (0, depth(0, sz), sz), (0, depth(0, top - .1), top), "Spine")
    bone("LegL", (-.1, depth(-.1, .45), .45), (-.1, depth(-.1, .05), .05), "Hips")
    bone("LegR", (.1, depth(.1, .45), .45), (.1, depth(.1, .05), .05), "Hips")
    for side, sign in (("L", 1), ("R", -1)):
        pts = [(x * sign, depth(x * sign, z), z) for x, z in joints]
        bone("Shoulder" + side, (0, pts[0][1], sz), pts[0], "Spine")
        bone("Arm" + side, pts[0], pts[1], "Shoulder" + side)
        bone("ForeArm" + side, pts[1], pts[2], "Arm" + side)
        bone("Hand" + side, pts[2], pts[3], "ForeArm" + side)
    bpy.ops.object.mode_set(mode="OBJECT")

    for o in bpy.data.objects:
        o.select_set(o in (mesh, rig))
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    weighted = sum(1 for v in mesh.data.vertices if len(v.groups) > 0)
    if weighted < len(mesh.data.vertices) * .95:
        print(f"BRAZOS_AVISO pesos automáticos solo en {weighted}/{len(mesh.data.vertices)} vértices; se usan envolventes")
        mesh.parent = None
        for m in list(mesh.modifiers):
            mesh.modifiers.remove(m)
        mesh.vertex_groups.clear()
        bpy.ops.object.parent_set(type="ARMATURE_ENVELOPE")

    bpy.ops.object.mode_set(mode="POSE")
    for side, sign in (("L", 1), ("R", -1)):
        pb = rig.pose.bones["Arm" + side]
        head = pb.head.copy()
        wrist_before = rig.pose.bones["Hand" + side].head.x
        # Rotate about the front-back axis through the shoulder; pick the sign that moves the wrist away from the body.
        for direction in (1, -1):
            rot = Matrix.Translation(head) @ Matrix.Rotation(math.radians(degrees) * direction, 4, "Y") @ Matrix.Translation(-head)
            saved = pb.matrix.copy()
            pb.matrix = rot @ saved
            bpy.context.view_layer.update()
            if abs(rig.pose.bones["Hand" + side].head.x) > abs(wrist_before):
                break
            pb.matrix = saved
            bpy.context.view_layer.update()
    bpy.ops.object.mode_set(mode="OBJECT")

    bpy.context.view_layer.objects.active = mesh
    for o in bpy.data.objects:
        o.select_set(o == mesh)
    mod = [m for m in mesh.modifiers if m.type == "ARMATURE"][0]
    bpy.ops.object.modifier_apply(modifier=mod.name)
    mesh.parent = None
    bpy.data.objects.remove(rig, do_unlink=True)
    mesh.vertex_groups.clear()

    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.color_type = "TEXTURE"
    sc.render.resolution_x, sc.render.resolution_y = 400, 500
    cam_data = bpy.data.cameras.new("frente")
    cam_data.type = "ORTHO"
    cam_data.ortho_scale = 2.3
    cam = bpy.data.objects.new("frente", cam_data)
    sc.collection.objects.link(cam)
    cam.location = (0, -6, .89)
    cam.rotation_euler = (math.radians(90), 0, 0)
    sc.camera = cam
    sc.render.filepath = os.path.join(folder, name + "_frente_abierto.png")
    bpy.ops.render.render(write_still=True)

    for o in bpy.data.objects:
        o.select_set(o == mesh)
    bpy.ops.wm.obj_export(filepath=obj_path, export_selected_objects=True, forward_axis="NEGATIVE_Z", up_axis="Y",
                          export_materials=True, path_mode="STRIP", export_normals=True, export_uv=True)
    mtl, png = os.path.join(folder, name + ".mtl"), os.path.join(folder, name + "_Albedo.png")
    with open(mtl, encoding="utf-8") as fh:
        lines = fh.read().splitlines()
    if not any(line.startswith("map_Kd") for line in lines):
        lines.append("map_Kd " + os.path.basename(png))
    with open(mtl, "w", encoding="utf-8") as fh:
        fh.write("\n".join(("map_Kd " + os.path.basename(png)) if line.startswith("map_Kd") else line for line in lines) + "\n")
    with zipfile.ZipFile(os.path.join(folder, name + "_OBJ.zip"), "w", zipfile.ZIP_DEFLATED) as z:
        for path in (obj_path, mtl, png):
            z.write(path, os.path.basename(path))
    print("BRAZOS_OK", name, f"{degrees:.0f} grados")


main()
