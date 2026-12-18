using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Museo.EditorTools
{
    /// Compila el museo para navegador: Museo ▸ Compilar para la web.
    /// Salida: MuseoUnity/Build/Web (abrir con un servidor HTTP, no con file://).
    public static class MuseoWeb
    {
        public const string Salida = "Build/Web";

        [MenuItem("Museo/Compilar para la web")]
        public static string Compilar()
        {
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

            PlayerSettings.companyName = "ESAN Investigación";
            PlayerSettings.productName = "Museo Digital del Antiguo Perú";
            // Gzip + descompresión en el navegador: funciona en cualquier servidor estático
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.None;
            // pantalla de inicio propia: Assets/WebGLTemplates/Museo (fondo, logo y barra de carga)
            PlayerSettings.WebGL.template = "PROJECT:Museo";
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;
            PlayerSettings.runInBackground = true;

            var opciones = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/Museo.unity" },
                locationPathName = Salida,
                target = BuildTarget.WebGL,
                options = BuildOptions.None,
            };
            if (Directory.Exists(Salida)) Directory.Delete(Salida, true);
            BuildReport r = BuildPipeline.BuildPlayer(opciones);
            string msg = $"Resultado: {r.summary.result}, tamaño {r.summary.totalSize / 1048576f:F1} MB, " +
                         $"errores {r.summary.totalErrors}, tiempo {r.summary.totalTime}";
            if (r.summary.result == BuildResult.Succeeded) msg += "\n" + CopiarAPages();
            Debug.Log(msg);
            if (Application.isBatchMode && r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
            return msg;
        }

        /// Copia el build a la carpeta docs/ de la raíz del repositorio, que es la que
        /// publica GitHub Pages (rama main, carpeta /docs). Para publicar: commit y push.
        public const string CarpetaPages = "../docs";

        public static string CopiarAPages()
        {
            if (Directory.Exists(CarpetaPages)) Directory.Delete(CarpetaPages, true);
            foreach (var origen in Directory.GetFiles(Salida, "*", SearchOption.AllDirectories))
            {
                string destino = Path.Combine(CarpetaPages, Path.GetRelativePath(Salida, origen));
                Directory.CreateDirectory(Path.GetDirectoryName(destino));
                File.Copy(origen, destino);
            }
            File.WriteAllText(Path.Combine(CarpetaPages, ".nojekyll"), ""); // servir los archivos tal cual
            return "Copiado a " + Path.GetFullPath(CarpetaPages) + " (GitHub Pages)";
        }
    }
}
