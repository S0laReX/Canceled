"""Pone en Blender un esqueleto con nombres de Mixamo a un modelo estático de Meshy, sin Mixamo ni créditos.

Uso (Blender en modo consola):
  blender -b --factory-startup --python Tools/rig_automatico.py -- ENTRADA.fbx SALIDA_CRUDA.fbx [--vista PNG]

Después se pasa SALIDA_CRUDA.fbx por Tools/limpiar_rig_mixamo.py (altura 1,78 m, pesos ≤ 4 por vértice,
exportación para Unity) y el resultado va a Art/Rigs/<id>/<id>_Rig.fbx, que el juego importa como Humanoid
y anima con los clips compartidos de The_Dapper_Tycoon.

Qué hace:
  1. Importa el FBX, une las mallas, aplica transformaciones, pies en z = 0, centrado, 1,78 m.
  2. Estima las articulaciones por la silueta (misma idea que BrawlAutoRig.cs), en pose A o en pose T.
  3. Crea la armadura de Mixamo (Hips, Spine, Spine1, Spine2, Neck, Head, hombros, brazos, piernas, pies).
  4. Pesos automáticos de Blender; los vértices que queden sin peso toman el hueso más cercano.
"""
import math
import os
import sys

import bpy
from mathutils import Vector

H = 1.78


def fail(message):
    print("RIGAUTO_ERROR " + message)
    sys.exit(1)


def args():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if len(argv) < 2:
        fail("uso: -- ENTRADA.fbx SALIDA.fbx [--vista PNG]")
    view = argv[argv.index("--vista") + 1] if "--vista" in argv else None
    return os.path.abspath(argv[0]), os.path.abspath(argv[1]), view


def import_mesh(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    for o in [o for o in bpy.data.objects if o.type != "MESH"]:
        bpy.data.objects.remove(o, do_unlink=True)
    meshes = [o for o in bpy.data.objects if o.type == "MESH"]
    if not meshes:
        fail("sin malla")
    bpy.ops.object.select_all(action="DESELECT")
    for o in meshes:
        o.select_set(True)
    bpy.context.view_layer.objects.active = meshes[0]
    if len(meshes) > 1:
        bpy.ops.object.join()
    mesh = bpy.context.view_layer.objects.active
    mesh.parent = None
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    verts = [v.co for v in mesh.data.vertices]
    lo = Vector((min(v.x for v in verts), min(v.y for v in verts), min(v.z for v in verts)))
    hi = Vector((max(v.x for v in verts), max(v.y for v in verts), max(v.z for v in verts)))
    s = H / max(1e-6, hi.z - lo.z)
    shift = Vector((-(lo.x + hi.x) / 2, -(lo.y + hi.y) / 2, -lo.z))
    for v in mesh.data.vertices:
        v.co = (v.co + shift) * s
    mesh.data.update()
    return mesh


def estimate(mesh):
    P = [v.co.copy() for v in mesh.data.vertices]
    # Hacia dónde mira: las punteras sobresalen por delante de los tobillos.
    feet = [p for p in P if p.z < .04 * H]
    ankles = [p for p in P if .06 * H < p.z < .1 * H]
    fwd = -1.0
    if feet and ankles:
        fy = sorted(p.y for p in feet)
        ay = sum(p.y for p in ankles) / len(ankles)
        # La puntera es el extremo que más se aleja del tobillo.
        guess = -1.0 if (ay - fy[0]) > (fy[-1] - ay) else 1.0
        if guess > 0:
            # Tacones y abrigos engañan a la detección; los modelos de Meshy salen siempre mirando a -Y.
            print("RIGAUTO_AVISO la silueta de los pies sugiere +Y; se mantiene -Y (convención de Meshy)")

    band = [p for p in P if .25 * H < p.z < .85 * H]
    maxL = max((p.x for p in band if p.x > 0), default=.3 * H)   # +X
    maxR = max((-p.x for p in band if p.x < 0), default=.3 * H)  # -X
    handA = [p for p in band if p.x > maxL * .85]
    handB = [p for p in band if p.x < -maxR * .85]
    hA = sum(handA, Vector()) / len(handA) if handA else Vector((.3 * H, 0, .45 * H))
    hB = sum(handB, Vector()) / len(handB) if handB else Vector((-.3 * H, 0, .45 * H))
    tpose = (hA.z + hB.z) / 2 > .58 * H

    shoulderZ = .7 * H
    if tpose:
        torso = sorted(abs(p.x) for p in P if .5 * H < p.z < .58 * H)
        half = torso[int(len(torso) * .95)] if torso else .12 * H
        shoulderX = half * .9
        shoulderZ = (hA.z + hB.z) / 2
    else:
        outer = max((abs(p.x) for p in P if .64 * H <= p.z <= .68 * H), default=.15 * H)
        shoulderX = ((abs(hA.x) + abs(hB.x)) / 2 * .62 + outer * .78) / 2
    sA = Vector((shoulderX, hA.y * .5, shoulderZ))
    sB = Vector((-shoulderX, hB.y * .5, shoulderZ))
    wA, wB = hA.lerp(sA, .08), hB.lerp(sB, .08)
    eA, eB = sA.lerp(wA, .5), sB.lerp(wB, .5)
    eA.y += -fwd * .01 * H; eB.y += -fwd * .01 * H  # codo un poco hacia atrás

    def near_arm(p):
        s, w = (sA, wA) if p.x > 0 else (sB, wB)
        d = w - s
        t = max(0, min(1, (p - s).dot(d) / max(1e-9, d.length_squared)))
        return (p - (s + d * t)).length < .05 * H

    bands = 60
    occ = [False] * bands
    legx = []
    for p in P:
        h = p.z / H
        if .2 < h < .62 and abs(p.x) < .025 * H and not near_arm(p):
            occ[min(bands - 1, max(0, int((h - .2) / .42 * bands)))] = True
        if .12 < h < .24:
            legx.append(abs(p.x))
    crotch = .45
    for b in range(bands):
        if occ[b] and (b + 1 >= bands or occ[b + 1]):
            crotch = .2 + (b + .5) / bands * .42
            break
    crotch = min(.55, max(.36, crotch))
    lx = min(.12 * H, max(.04 * H, sum(legx) / len(legx))) if legx else .07 * H
    return dict(fwd=fwd, sA=sA, sB=sB, eA=eA, eB=eB, wA=wA, wB=wB, hA=hA, hB=hB, crotch=crotch * H, lx=lx, tpose=tpose)


def build_armature(mesh, j):
    fwd = j["fwd"]
    # El personaje mira a fwd·Y; su izquierda es +X si mira a -Y.
    left = 1.0 if fwd < 0 else -1.0
    arm_data = bpy.data.armatures.new("Armature")
    arm = bpy.data.objects.new("Armature", arm_data)
    bpy.context.scene.collection.objects.link(arm)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    eb = arm_data.edit_bones

    def bone(name, head, tail, parent=None):
        b = eb.new("mixamorig:" + name)
        b.head, b.tail = Vector(head), Vector(tail)
        if parent:
            b.parent = eb["mixamorig:" + parent]
            b.use_connect = False
        return b

    hips = j["crotch"] + .05 * H
    chest = .6 * H
    neck = (j["sA"].z if j["tpose"] else .7 * H) + .01 * H
    bone("Hips", (0, 0, hips), (0, 0, hips + .05 * H))
    bone("Spine", (0, 0, hips + .05 * H), (0, 0, hips + (chest - hips) * .45))
    bone("Spine1", (0, 0, hips + (chest - hips) * .45), (0, 0, chest), "Spine")
    eb["mixamorig:Spine"].parent = eb["mixamorig:Hips"]
    bone("Spine2", (0, 0, chest), (0, 0, neck), "Spine1")
    bone("Neck", (0, 0, neck), (0, 0, .755 * H), "Spine2")
    bone("Head", (0, 0, .755 * H), (0, 0, .95 * H), "Neck")
    bone("HeadTop_End", (0, 0, .95 * H), (0, 0, H), "Head")
    plus = tuple(j[k] for k in ("sA", "eA", "wA"))    # brazo en +X
    minus = tuple(j[k] for k in ("sB", "eB", "wB"))   # brazo en -X
    for side, (s, e, w) in (("Left", plus if left > 0 else minus), ("Right", minus if left > 0 else plus)):
        root = Vector((math.copysign(.03 * H, s.x), 0, neck - .01 * H))
        bone(side + "Shoulder", root, s, "Spine2")
        bone(side + "Arm", s, e, side + "Shoulder")
        bone(side + "ForeArm", e, w, side + "Arm")
        tip = w + (w - e).normalized() * .07 * H
        bone(side + "Hand", w, tip, side + "ForeArm")
        # Un dedo hoja: el importador FBX descarta los huesos finales y la mano debe sobrevivir (Unity la exige).
        bone(side + "HandIndex1", tip, tip + (w - e).normalized() * .03 * H, side + "Hand")
    for side, x in (("Left", left * j["lx"]), ("Right", -left * j["lx"])):
        top = Vector((x, 0, j["crotch"] + .02 * H))
        knee = Vector((x, fwd * .01 * H, j["crotch"] * .56))
        ankle = Vector((x, 0, .06 * H))
        toe = Vector((x, fwd * .09 * H, .015 * H))
        bone(side + "UpLeg", top, knee, "Hips")
        bone(side + "Leg", knee, ankle, side + "UpLeg")
        bone(side + "Foot", ankle, toe, side + "Leg")
        bone(side + "ToeBase", toe, toe + Vector((0, fwd * .04 * H, 0)), side + "Foot")
        bone(side + "Toe_End", toe + Vector((0, fwd * .04 * H, 0)), toe + Vector((0, fwd * .06 * H, 0)), side + "ToeBase")
    bpy.ops.object.mode_set(mode="OBJECT")
    return arm


def segment_distance(p, a, b):
    d = b - a
    t = max(0, min(1, (p - a).dot(d) / max(1e-9, d.length_squared)))
    return (p - (a + d * t)).length


def skin(mesh, arm):
    bpy.ops.object.select_all(action="DESELECT")
    mesh.select_set(True)
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type="ARMATURE_AUTO")
    deform = [b for b in arm.data.bones if not b.name.endswith("_End") and not b.name.endswith("HandIndex1")]
    groups = {g.name: g for g in mesh.vertex_groups}
    for b in deform:
        if b.name not in groups:
            groups[b.name] = mesh.vertex_groups.new(name=b.name)
    unweighted = [v for v in mesh.data.vertices if sum(g.weight for g in v.groups) <= 1e-4]
    if len(unweighted) > len(mesh.data.vertices) * .3:
        # El calor de Blender falla en mallas con piezas sueltas: pesos suaves por distancia a cada hueso.
        print(f"RIGAUTO_AVISO pesos automáticos fallidos ({len(unweighted)} sin peso); se usan pesos por distancia")
        for v in mesh.data.vertices:
            d = sorted(((segment_distance(v.co, b.head_local, b.tail_local), b.name) for b in deform))
            near = [(dist, name) for dist, name in d[:3] if dist <= d[0][0] * 1.5 + .01]
            ws = [1 / (dist + .005) ** 3 for dist, _ in near]
            total = sum(ws)
            for (dist, name), w in zip(near, ws):
                groups[name].add([v.index], w / total, "REPLACE")
    filled = 0
    for v in mesh.data.vertices:
        if sum(g.weight for g in v.groups) > 1e-4:
            continue
        best = min(deform, key=lambda b: segment_distance(v.co, b.head_local, b.tail_local))
        groups[best.name].add([v.index], 1.0, "REPLACE")
        filled += 1
    print(f"RIGAUTO vértices sin peso rellenados con el hueso más cercano: {filled} de {len(mesh.data.vertices)}")


def render_view(path):
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.render.resolution_x, scene.render.resolution_y = 600, 700
    scene.display.shading.show_xray = True
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam"))
    cam.data.type = "ORTHO"; cam.data.ortho_scale = H * 1.3
    scene.collection.objects.link(cam); scene.camera = cam
    cam.location = (0, -6, H / 2); cam.rotation_euler = (math.radians(90), 0, 0)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)


def main():
    source, target, view = args()
    mesh = import_mesh(source)
    j = estimate(mesh)
    print(f"RIGAUTO mira a {'-Y' if j['fwd'] < 0 else '+Y'}, pose {'T' if j['tpose'] else 'A'}, entrepierna {j['crotch']:.3f} m")
    arm = build_armature(mesh, j)
    skin(mesh, arm)
    if view:
        render_view(os.path.abspath(view))
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.export_scene.fbx(filepath=target, use_selection=True, add_leaf_bones=False, bake_anim=False,
                             path_mode="COPY", embed_textures=True)
    print("RIGAUTO_OK " + target)


main()
