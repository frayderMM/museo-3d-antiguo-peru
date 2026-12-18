using UnityEditor;
using UnityEngine;

namespace Museo.EditorTools
{
    /// Ajustes de importación de los modelos y texturas del museo.
    public class MuseoImportacion : AssetPostprocessor
    {
        const string Raiz = "Assets/Museo/";

        // Subir este número obliga a Unity a reimportar con los ajustes nuevos
        public override uint GetVersion() => 2;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(Raiz)) return;
            var mi = (ModelImporter)assetImporter;
            mi.globalScale = 1f;
            mi.useFileScale = true;

            if (assetPath.Contains("/Personaje/"))
            {
                mi.animationType = ModelImporterAnimationType.Legacy;
                mi.importAnimation = true;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                return;
            }

            // Salón y piezas: sin animación ni materiales (el constructor crea materiales URP)
            mi.animationType = ModelImporterAnimationType.None;
            mi.importAnimation = false;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;
            mi.importCameras = false;
            mi.importLights = false;
            mi.isReadable = false;
            mi.meshCompression = ModelImporterMeshCompression.Medium;

            if (assetPath.Contains("/Salon/"))
            {
                // la malla reducida del salón se ve facetada: recalcular normales suaves
                mi.importNormals = ModelImporterNormals.Calculate;
                mi.normalSmoothingAngle = 60f;
                mi.meshCompression = ModelImporterMeshCompression.Off;
            }
        }

        void OnPreprocessAnimation()
        {
            // Las animaciones del personaje se repiten en bucle
            if (!assetPath.StartsWith(Raiz + "Personaje/")) return;
            var mi = (ModelImporter)assetImporter;
            var clips = mi.defaultClipAnimations;
            foreach (var c in clips) { c.wrapMode = WrapMode.Loop; c.loopTime = true; }
            mi.clipAnimations = clips;
        }

        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Raiz)) return;
            var ti = (TextureImporter)assetImporter;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 4;
            if (assetPath.EndsWith("_normal.png"))
                ti.textureType = TextureImporterType.NormalMap;
            if (assetPath.EndsWith("_mr.png"))
                ti.sRGBTexture = false;
            ti.maxTextureSize = assetPath.Contains("/Salon/") ? 4096 : 2048;
            if (assetPath.Contains("/Salon/")) ti.alphaSource = TextureImporterAlphaSource.None; // DXT1: la mitad de peso en la web
        }
    }
}
