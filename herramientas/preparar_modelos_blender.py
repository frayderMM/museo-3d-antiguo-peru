"""Prepara los modelos del museo para Unity (ejecutar con Blender 5.x en modo fondo).

    blender -b --factory-startup -P herramientas/preparar_modelos_blender.py

- Salón: reduce la malla, lo centra en la rotonda, lo lleva a escala real
  y agrega una tapa de techo (el modelo original tiene medio techo abierto).
- Piezas: escala a medida real (metros), base en z=0, centro en el origen,
  frente mirando a -Y de Blender; reduce mallas muy densas.
- Personaje: convierte el GLB animado a FBX.
Todo se exporta a MuseoUnity/Assets/Museo/ junto con las texturas.
Escribe además medidas_salon.json con las medidas del salón ya escalado.
"""
import json
import math
import os
from pathlib import Path

import bmesh
import bpy
from mathutils import Vector
from mathutils.bvhtree import BVHTree

RAIZ = Path(bpy.path.abspath("//")).resolve() if bpy.data.filepath else Path(__file__).resolve().parent.parent
REC = RAIZ / "recursos"
OUT = RAIZ / "MuseoUnity" / "Assets" / "Museo"

ESCALA_SALON = 18.0          # 1 unidad del modelo Tripo -> 18 m
DECIMAR_SALON = 0.30         # ~500k -> ~150k triángulos
MAX_TRIS_PIEZA = 80_000

# carpeta, nombre, eje de la medida ('h' alto, 'l' largo horizontal), medida (m), giro Z (grados)
PIEZAS = [
    ("01_cabeza_clava", "CabezaClava", "l", 0.78, -45),
    ("02_lanzon_monolitico", "Lanzon", "h", 4.54, 180),
    ("03_botella_nasca", "BotellaNasca", "h", 0.18, 90),
    ("04_botella_silbadora_doble_cuerpo", "BotellaSilbadora", "h", 0.20, 0),
    ("05_vasija_antropomorfa", "VasijaAntropomorfa", "h", 0.234, 0),
    ("06_vasija_jinete_llama", "VasijaJineteLlama", "h", 0.22, 0),
    ("07_cantaro_chimu_inca", "CantaroChimuInca", "h", 0.23, 0),
    ("08_aribalo_inca", "AribaloInca", "h", 0.22, 0),
]


def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def mallas():
    return [o for o in bpy.context.scene.objects if o.type == "MESH"]


def unir_y_aplicar():
    ms = mallas()
    bpy.ops.object.select_all(action="DESELECT")
    for o in ms:
        o.select_set(True)
    bpy.context.view_layer.objects.active = ms[0]
    if len(ms) > 1:
        bpy.ops.object.join()
    o = bpy.context.view_layer.objects.active
    # quitar padres (nodos vacíos del glTF) conservando la transformación
    bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    for x in list(bpy.context.scene.objects):
        if x.type != "MESH":
            bpy.data.objects.remove(x)
    return o


def tris(o):
    o.data.calc_loop_triangles()
    return len(o.data.loop_triangles)


def decimar(o, ratio):
    m = o.modifiers.new("dec", "DECIMATE")
    m.ratio = ratio
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.modifier_apply(modifier=m.name)


def limites(o):
    vs = [o.matrix_world @ v.co for v in o.data.vertices]
    mn = Vector((min(v.x for v in vs), min(v.y for v in vs), min(v.z for v in vs)))
    mx = Vector((max(v.x for v in vs), max(v.y for v in vs), max(v.z for v in vs)))
    return mn, mx


def guardar_texturas(o, carpeta, base):
    """Guarda color base / normal / rugosidad-metal del primer material."""
    rutas = {}
    mat = o.data.materials[0] if o.data.materials else None
    if not mat or not mat.use_nodes:
        return rutas
    bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)

    def imagen_de(socket):
        pila = [l.from_node for l in socket.links]
        while pila:
            n = pila.pop()
            if n.type == "TEX_IMAGE" and n.image:
                return n.image
            for inp in n.inputs:
                pila.extend(l.from_node for l in inp.links)
        return None

    color_conectado = bsdf is not None and imagen_de(bsdf.inputs["Base Color"]) is not None
    if not color_conectado:
        # material "unlit" de Sketchfab (imagen en emisión o sin BSDF): primera imagen = color
        img = next((n.image for n in mat.node_tree.nodes if n.type == "TEX_IMAGE" and n.image), None)
        if img:
            ext = ".jpg" if img.file_format == "JPEG" else ".png"
            destino = carpeta / f"{base}_albedo{ext}"
            img.filepath_raw = str(destino); img.file_format = "JPEG" if ext == ".jpg" else "PNG"; img.save()
            rutas["albedo"] = destino.name
        return rutas
    for rol, sock in (("albedo", "Base Color"), ("normal", "Normal"), ("mr", "Roughness")):
        img = imagen_de(bsdf.inputs[sock])
        if not img or rol in rutas.values():
            continue
        ext = ".png" if rol != "albedo" else (".jpg" if img.file_format == "JPEG" else ".png")
        destino = carpeta / f"{base}_{rol}{ext}"
        img.filepath_raw = str(destino)
        img.file_format = "JPEG" if ext == ".jpg" else "PNG"
        img.save()
        rutas[rol] = destino.name
    return rutas


def exportar_fbx(ruta, anim=False):
    bpy.ops.export_scene.fbx(
        filepath=str(ruta), use_selection=False, apply_unit_scale=True,
        apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True,
        axis_forward="-Z", axis_up="Y", path_mode="STRIP", embed_textures=False,
        mesh_smooth_type="FACE", add_leaf_bones=False,
        bake_anim=anim, bake_anim_use_all_actions=anim, bake_anim_use_nla_strips=False,
        object_types={"MESH", "ARMATURE"} if anim else {"MESH"},
    )


# ---------------------------------------------------------------- salón
def preparar_salon():
    limpiar()
    bpy.ops.import_scene.fbx(filepath=str(REC / "salon" / "ancient_stone_temple_3d_model.fbx"))
    o = unir_y_aplicar()
    o.name = "Salon"
    print("salon tris originales", tris(o))

    bvh = BVHTree.FromObject(o, bpy.context.evaluated_depsgraph_get())
    piso = bvh.ray_cast(Vector((0, 0.1, 0.1)), Vector((0, 0, -1)))[0].z

    # centro y radio interior de la rotonda: rayos horizontales a media altura
    z = piso + 0.15
    pts = []
    for i in range(72):
        a = math.radians(i * 5)
        d = Vector((math.cos(a), math.sin(a), 0))
        h = bvh.ray_cast(Vector((0, 0.1, z)), d, 2)[0]
        if h is not None and d.y > -0.3:  # descarta el lado de la entrada
            pts.append(h)
    # ajuste de círculo (Kasa)
    n = len(pts)
    sx = sum(p.x for p in pts); sy = sum(p.y for p in pts)
    sxx = sum(p.x * p.x for p in pts); syy = sum(p.y * p.y for p in pts); sxy = sum(p.x * p.y for p in pts)
    sxz = sum(p.x * (p.x ** 2 + p.y ** 2) for p in pts); syz = sum(p.y * (p.x ** 2 + p.y ** 2) for p in pts)
    sz = sum(p.x ** 2 + p.y ** 2 for p in pts)
    import numpy as np  # Blender trae numpy
    A = np.array([[sxx, sxy, sx], [sxy, syy, sy], [sx, sy, n]])
    b = np.array([sxz, syz, sz])
    a1, a2, a3 = np.linalg.solve(A, b)
    cx, cy = a1 / 2, a2 / 2
    r_int = math.sqrt(a3 + cx * cx + cy * cy)
    print(f"rotonda centro=({cx:.4f},{cy:.4f}) radio_int={r_int:.4f} piso={piso:.4f}")

    # óculo: rayos hacia arriba desde el centro, buscando el borde del hueco
    techo = bvh.ray_cast(Vector((cx, cy, piso + 0.01)), Vector((0, 0, 1)))[0]
    oculo_c = Vector((0, 0.16)); oculo_r = 0.11
    bordes = []
    for i in range(36):
        a = math.radians(i * 10)
        for k in range(1, 60):
            r = k * 0.004
            p = Vector((0 + r * math.cos(a), 0.16 + r * math.sin(a), piso + 0.01))
            h = bvh.ray_cast(p, Vector((0, 0, 1)))[0]
            if h is not None and h.z > piso + 0.2:
                bordes.append((p.x, p.y)); break
    if bordes:
        ox = sum(p[0] for p in bordes) / len(bordes); oy = sum(p[1] for p in bordes) / len(bordes)
        oculo_r = sum(math.hypot(p[0] - ox, p[1] - oy) for p in bordes) / len(bordes)
        oculo_c = Vector((ox, oy))
    print(f"oculo centro=({oculo_c.x:.4f},{oculo_c.y:.4f}) radio={oculo_r:.4f}")

    # puerta: altura del dintel y ancho
    dintel = bvh.ray_cast(Vector((0, -0.38, 0.06)), Vector((0, 0, 1)))[0].z
    umbral = bvh.ray_cast(Vector((0, -0.38, 0.2)), Vector((0, 0, -1)))[0].z
    izq = bvh.ray_cast(Vector((0, -0.38, 0.12)), Vector((-1, 0, 0)))[0].x
    der = bvh.ray_cast(Vector((0, -0.38, 0.12)), Vector((1, 0, 0)))[0].x
    # borde interior del vestíbulo (donde baja al piso del salón)
    y_borde = None
    for k in range(200):
        y = -0.36 + k * 0.001
        h = bvh.ray_cast(Vector((0, y, 0.2)), Vector((0, 0, -1)))[0]
        if h is not None and h.z < piso + 0.005:
            y_borde = y; break
    # altura del muro de la rotonda
    alto_muro = []
    for i in range(0, 360, 15):
        a = math.radians(i)
        p = Vector((cx + (r_int - 0.02) * math.cos(a), cy + (r_int - 0.02) * math.sin(a), piso + 0.01))
        h = bvh.ray_cast(p, Vector((0, 0, 1)))[0]
        if h is not None:
            alto_muro.append(h.z)

    decimar(o, DECIMAR_SALON)
    print("salon tris finales", tris(o))

    # mover: centro de la rotonda al origen y piso interior a z=0; escalar
    o.location = (-cx, -cy, -piso)
    bpy.ops.object.transform_apply(location=True)
    o.scale = (ESCALA_SALON,) * 3
    bpy.ops.object.transform_apply(scale=True)
    S = ESCALA_SALON
    mn, mx = limites(o)

    # textura
    carpeta = OUT / "Salon"
    carpeta.mkdir(parents=True, exist_ok=True)
    tex = guardar_texturas(o, carpeta, "Salon")

    # El modelo es un corte tipo "casa de muñecas": falta el muro y el techo del
    # cuadrante sureste. Se reconstruye un tramo de muro y una losa de techo.
    R_in = r_int * S
    # 1) losa de techo: disco con el hueco del óculo, a la altura del borde de los muros
    z_ini, z_fin = 7.60, 8.00
    R_ext = R_in + 1.1
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=96, radius1=R_ext, radius2=R_ext, depth=z_fin - z_ini)
    bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((0, 0, (z_ini + z_fin) / 2)))
    tapa_me = bpy.data.meshes.new("TechoLosa"); bm.to_mesh(tapa_me); bm.free()
    tapa = bpy.data.objects.new("TechoLosa", tapa_me); bpy.context.scene.collection.objects.link(tapa)
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, segments=64, radius1=oculo_r * S, radius2=oculo_r * S, depth=(z_fin - z_ini) + 2)
    hueco_me = bpy.data.meshes.new("hueco"); bm.to_mesh(hueco_me); bm.free()
    hueco = bpy.data.objects.new("hueco", hueco_me); bpy.context.scene.collection.objects.link(hueco)
    hueco.location = ((oculo_c.x - cx) * S, (oculo_c.y - cy) * S, (z_ini + z_fin) / 2)
    mod = tapa.modifiers.new("bool", "BOOLEAN"); mod.operation = "DIFFERENCE"; mod.object = hueco
    bpy.context.view_layer.objects.active = tapa
    bpy.ops.object.modifier_apply(modifier="bool")
    bpy.data.objects.remove(hueco)

    # 2) tramo de muro curvo donde falta (de 280° a 18°, medido desde el centro de la rotonda)
    a0, a1, segs = math.radians(280), math.radians(378), 48
    r0, r1, h0, h1 = R_in + 0.01, R_in + 0.60, -0.10, 7.75
    bm = bmesh.new()
    anillos = []
    for i in range(segs + 1):
        a = a0 + (a1 - a0) * i / segs
        c, s = math.cos(a), math.sin(a)
        anillos.append([bm.verts.new((r * c, r * s, h)) for r, h in ((r0, h0), (r0, h1), (r1, h1), (r1, h0))])
    for i in range(segs):
        A, B = anillos[i], anillos[i + 1]
        for k in range(4):
            bm.faces.new((A[k], B[k], B[(k + 1) % 4], A[(k + 1) % 4]))
    bm.faces.new(anillos[0][::-1]); bm.faces.new(anillos[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    muro_me = bpy.data.meshes.new("MuroReconstruido"); bm.to_mesh(muro_me); bm.free()
    muro = bpy.data.objects.new("MuroReconstruido", muro_me); bpy.context.scene.collection.objects.link(muro)

    # UV en metros para un material repetible
    for ob in (tapa, muro):
        bpy.ops.object.select_all(action="DESELECT"); ob.select_set(True)
        bpy.context.view_layer.objects.active = ob
        bpy.ops.object.mode_set(mode="EDIT"); bpy.ops.mesh.select_all(action="SELECT")
        bpy.ops.uv.cube_project(cube_size=4.0); bpy.ops.object.mode_set(mode="OBJECT")

    # exportar salón, losa y muro por separado
    for ob, nombre in ((o, "Salon"), (tapa, "TechoLosa"), (muro, "MuroReconstruido")):
        for x in bpy.context.scene.objects:
            x.hide_set(x is not ob); x.hide_viewport = x is not ob
        bpy.ops.export_scene.fbx(
            filepath=str(carpeta / f"{nombre}.fbx"), use_visible=True, apply_unit_scale=True,
            apply_scale_options="FBX_SCALE_UNITS", bake_space_transform=True,
            axis_forward="-Z", axis_up="Y", path_mode="STRIP", object_types={"MESH"},
            mesh_smooth_type="FACE")
    for x in bpy.context.scene.objects:
        x.hide_set(False); x.hide_viewport = False

    medidas = {
        "escala": S,
        "radio_interior_m": r_int * S,
        "altura_techo_rotonda_m": (techo.z - piso) * S if techo else None,
        "altura_muro_min_m": (min(alto_muro) - piso) * S if alto_muro else None,
        "losa_z_ini_m": z_ini, "losa_z_fin_m": z_fin, "losa_radio_m": R_ext,
        "muro_reconstruido_grados": [280, 378],
        "oculo_centro_m": [(oculo_c.x - cx) * S, (oculo_c.y - cy) * S],
        "oculo_radio_m": oculo_r * S,
        "puerta_alto_m": (dintel - umbral) * S,
        "puerta_ancho_m": (der - izq) * S,
        "puerta_x_m": [(izq - cx) * S, (der - cx) * S],
        "umbral_sobre_piso_m": (umbral - piso) * S,
        "vestibulo_borde_y_m": ((y_borde - cy) * S) if y_borde is not None else None,
        "entrada_y_m": (-0.5 - cy) * S,
        "limites_min_m": list(mn), "limites_max_m": list(mx),
        "texturas": tex,
        "nota_ejes": "Coordenadas Blender (Z arriba, entrada hacia -Y).",
    }
    (carpeta / "medidas_salon.json").write_text(json.dumps(medidas, indent=2), encoding="utf-8")
    print("MEDIDAS", json.dumps(medidas))


# ---------------------------------------------------------------- piezas
def preparar_piezas():
    resumen = []
    for carpeta, nombre, eje, medida, giro in PIEZAS:
        limpiar()
        bpy.ops.import_scene.gltf(filepath=str(REC / "modelos" / carpeta / f"{carpeta}.glb"))
        o = unir_y_aplicar()
        o.name = nombre
        t0 = tris(o)
        if t0 > MAX_TRIS_PIEZA:
            decimar(o, MAX_TRIS_PIEZA / t0)
        # medida antes de girar (un giro de 45° falsearía el largo horizontal)
        mn, mx = limites(o)
        tam = mx - mn
        actual = tam.z if eje == "h" else max(tam.x, tam.y)
        f = medida / actual
        o.rotation_mode = "XYZ"  # el importador glTF deja cuaterniones
        o.rotation_euler = (0, 0, math.radians(giro))
        bpy.ops.object.transform_apply(rotation=True)
        mn, mx = limites(o)
        o.location = (-(mn.x + mx.x) / 2, -(mn.y + mx.y) / 2, -mn.z)
        bpy.ops.object.transform_apply(location=True)
        o.scale = (f, f, f)
        bpy.ops.object.transform_apply(scale=True)
        mn, mx = limites(o)
        dest = OUT / "Piezas" / nombre
        dest.mkdir(parents=True, exist_ok=True)
        tex = guardar_texturas(o, dest, nombre)
        exportar_fbx(dest / f"{nombre}.fbx")
        info = {"nombre": nombre, "carpeta": carpeta, "tris_original": t0, "tris": tris(o),
                "medida_objetivo_m": medida, "eje": eje, "factor": f,
                "tam_m": [round(v, 4) for v in (mx - mn)], "texturas": tex}
        resumen.append(info)
        print("PIEZA", json.dumps(info))
    (OUT / "Piezas" / "piezas.json").write_text(json.dumps(resumen, indent=2, ensure_ascii=False), encoding="utf-8")


# ---------------------------------------------------------------- personaje
def preparar_personaje():
    limpiar()
    bpy.ops.import_scene.gltf(filepath=str(REC / "personaje" / "RobotExpressive.glb"))
    arm = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
    ms = mallas()
    mn = Vector((1e9,) * 3); mx = Vector((-1e9,) * 3)
    for o in ms:
        for c in o.bound_box:
            w = o.matrix_world @ Vector(c)
            mn = Vector(map(min, mn, w)); mx = Vector(map(max, mx, w))
    alto = mx.z - mn.z
    f = 1.70 / alto
    raiz = arm
    while raiz.parent:
        raiz = raiz.parent
    raiz.scale = raiz.scale * f
    print("PERSONAJE alto original", alto, "factor", f, "acciones", [a.name for a in bpy.data.actions])
    dest = OUT / "Personaje"
    dest.mkdir(parents=True, exist_ok=True)
    for img in bpy.data.images:
        if img.packed_file or img.has_data:
            img.filepath_raw = str(dest / f"Robot_{img.name}.png"); img.file_format = "PNG"; img.save()
    exportar_fbx(dest / "Robot.fbx", anim=True)


if __name__ == "__main__":
    preparar_salon()
    preparar_piezas()
    preparar_personaje()
    print("LISTO")
