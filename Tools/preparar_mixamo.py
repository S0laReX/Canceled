"""Prepara un modelo de Meshy (FBX estático) para el auto-rig de Mixamo.

Uso (Blender en modo consola):
  blender -b --factory-startup --python Tools/preparar_mixamo.py -- MODELO.fbx ALBEDO.png CARPETA_SALIDA NOMBRE

Mixamo rechaza los FBX de Meshy («unable to map your existing skeleton»), así que se sube un ZIP con OBJ +
MTL + albedo. El modelo queda de pie (Y arriba en el OBJ), mirando al frente, a 1,78 m con los pies en 0 y
centrado. Escribe NOMBRE_OBJ.zip y dos vistas (frente y perfil) para comprobar la orientación antes de subirlo.
"""
import math
import os
import shutil
import sys
import zipfile

import bpy
from mathutils import Vector


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if len(argv) != 4:
        print("MIXAMO_ERROR uso: -- MODELO.fbx ALBEDO.png CARPETA_SALIDA NOMBRE")
        sys.exit(1)
    src, albedo, outdir, name = argv
    os.makedirs(outdir, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=src)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if len(meshes) != 1:
        print(f"MIXAMO_ERROR se esperaba una malla, hay {len(meshes)}")
        sys.exit(1)
    o = meshes[0]
    for x in bpy.data.objects:
        x.select_set(x == o)
    bpy.context.view_layer.objects.active = o
    o.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

    vs = [o.matrix_world @ v.co for v in o.data.vertices]
    lo = Vector([min(v[i] for v in vs) for i in range(3)])
    hi = Vector([max(v[i] for v in vs) for i in range(3)])
    f = 1.78 / (hi.z - lo.z)
    o.location = -Vector(((lo.x + hi.x) / 2 * f, (lo.y + hi.y) / 2 * f, lo.z * f))
    o.scale = (f, f, f)
    bpy.ops.object.transform_apply(location=True, scale=True)
    print("MIXAMO_DIMS", tuple(round(d, 3) for d in o.dimensions))

    # Albedo on the material so the previews (and Mixamo, via the MTL) show the texture.
    mat = bpy.data.materials.new(name + "_Mat")
    mat.use_nodes = True
    tex = mat.node_tree.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(albedo)
    bsdf = mat.node_tree.nodes["Principled BSDF"]
    mat.node_tree.links.new(tex.outputs["Color"], bsdf.inputs["Base Color"])
    o.data.materials.clear()
    o.data.materials.append(mat)

    sc = bpy.context.scene
    sc.render.engine = "BLENDER_WORKBENCH"
    sc.display.shading.color_type = "TEXTURE"
    sc.render.resolution_x, sc.render.resolution_y = 400, 500
    for view, loc, rot in [("frente", (0, -6, .89), (90, 0, 0)), ("perfil", (6, 0, .89), (90, 0, 90))]:
        cam_data = bpy.data.cameras.new(view)
        cam_data.type = "ORTHO"
        cam_data.ortho_scale = 2.3
        cam = bpy.data.objects.new(view, cam_data)
        sc.collection.objects.link(cam)
        cam.location = loc
        cam.rotation_euler = [math.radians(r) for r in rot]
        sc.camera = cam
        sc.render.filepath = os.path.join(outdir, f"{name}_{view}.png")
        bpy.ops.render.render(write_still=True)

    obj = os.path.join(outdir, name + ".obj")
    bpy.ops.wm.obj_export(filepath=obj, export_selected_objects=True, forward_axis="NEGATIVE_Z", up_axis="Y",
                          export_materials=True, path_mode="STRIP", export_normals=True, export_uv=True)
    png = os.path.join(outdir, name + "_Albedo.png")
    shutil.copyfile(albedo, png)
    mtl = os.path.join(outdir, name + ".mtl")
    with open(mtl, encoding="utf-8") as fh:
        text = fh.read()
    with open(mtl, "w", encoding="utf-8") as fh:
        fh.write("\n".join(("map_Kd " + os.path.basename(png)) if line.startswith("map_Kd") else line
                           for line in text.splitlines()) + "\n")
    with zipfile.ZipFile(os.path.join(outdir, name + "_OBJ.zip"), "w", zipfile.ZIP_DEFLATED) as z:
        for path in (obj, mtl, png):
            z.write(path, os.path.basename(path))
    print("MIXAMO_OK", name)


main()
