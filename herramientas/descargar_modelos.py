"""Descarga los 8 modelos 3D del museo desde Sketchfab (formato GLB).

Uso (PowerShell):
    $env:SKETCHFAB_TOKEN = "<tu token de https://sketchfab.com/settings/password>"
    python herramientas/descargar_modelos.py

El token se lee de la variable de entorno; nunca se guarda en disco.
Cada pieza queda en recursos/modelos/NN_nombre/ con su GLB y un ficha.json
con autor, licencia y enlace (necesarios para los créditos CC BY).
"""
import json
import os
import sys
import urllib.error
import urllib.request
from pathlib import Path

PIEZAS = [
    ("01_cabeza_clava", "84339746207a41fa8553148bee422acb", "Chavín"),
    ("02_lanzon_monolitico", "7e8a9da3e4c440c38b1f5bbc6743ab6c", "Chavín"),
    ("03_botella_nasca", "fda5ae1c799842b08e2c319d88d4dd04", "Nazca"),
    ("04_botella_silbadora_doble_cuerpo", "e0870d6d719645cf8a4dc60da384a7c2", "Moche"),
    ("05_vasija_antropomorfa", "48281af8513246d0a25b61c2652ef507", "Moche"),
    ("06_vasija_jinete_llama", "5c4ae9c4a3cb47a4b6273eb2839a7b8c", "Moche"),
    ("07_cantaro_chimu_inca", "237bcb7bb4fa4ee2b8c2aacd96408bbb", "Chimú"),
    ("08_aribalo_inca", "77b586eed03140f18ab1f059da6c1b09", "Inca"),
]

API = "https://api.sketchfab.com/v3/models/"
DESTINO = Path(__file__).resolve().parent.parent / "recursos" / "modelos"


def pedir_json(url, token=None):
    req = urllib.request.Request(url)
    if token:
        req.add_header("Authorization", f"Token {token}")
    with urllib.request.urlopen(req, timeout=60) as r:
        return json.load(r)


def descargar(url, ruta):
    tmp = ruta.with_suffix(ruta.suffix + ".part")
    with urllib.request.urlopen(url, timeout=600) as r, open(tmp, "wb") as f:
        while chunk := r.read(1 << 20):
            f.write(chunk)
    tmp.replace(ruta)


def main():
    token = os.environ.get("SKETCHFAB_TOKEN", "").strip()
    if not token:
        sys.exit("Falta la variable de entorno SKETCHFAB_TOKEN.")

    fallos = []
    for carpeta, uid, cultura in PIEZAS:
        dir_pieza = DESTINO / carpeta
        dir_pieza.mkdir(parents=True, exist_ok=True)
        glb = dir_pieza / f"{carpeta}.glb"
        try:
            meta = pedir_json(API + uid)
            ficha = {
                "carpeta": carpeta,
                "cultura": cultura,
                "nombre_sketchfab": meta.get("name"),
                "uid": uid,
                "url": meta.get("viewerUrl"),
                "autor": meta.get("user", {}).get("displayName"),
                "autor_usuario": meta.get("user", {}).get("username"),
                "autor_url": meta.get("user", {}).get("profileUrl"),
                "licencia": (meta.get("license") or {}).get("label"),
                "licencia_url": (meta.get("license") or {}).get("url"),
                "caras": meta.get("faceCount"),
                "vertices": meta.get("vertexCount"),
            }
            (dir_pieza / "ficha.json").write_text(
                json.dumps(ficha, ensure_ascii=False, indent=2), encoding="utf-8")

            if glb.exists() and glb.stat().st_size > 0:
                print(f"[ya existe] {carpeta}")
                continue

            opciones = pedir_json(API + uid + "/download", token)
            if "glb" not in opciones:
                raise RuntimeError(f"sin GLB; formatos: {list(opciones)}")
            mb = opciones["glb"].get("size", 0) / 1e6
            print(f"[descargando] {carpeta} ({mb:.1f} MB)")
            descargar(opciones["glb"]["url"], glb)
        except (urllib.error.URLError, RuntimeError, KeyError) as e:
            print(f"[error] {carpeta}: {e}")
            fallos.append(carpeta)

    print(f"\nListo: {len(PIEZAS) - len(fallos)}/{len(PIEZAS)} modelos en {DESTINO}")
    if fallos:
        sys.exit("Fallaron: " + ", ".join(fallos))


if __name__ == "__main__":
    main()
