using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Museo.EditorTools
{
    /// Construye la escena del museo desde cero: Museo ▸ Construir escena.
    /// Todas las medidas están en metros. Las coordenadas de diseño son las de
    /// Blender (centro de la rotonda en el origen, entrada hacia -Y); el
    /// constructor detecta cómo quedaron los ejes al importar y las convierte.
    public static class MuseoConstructor
    {
        const string R = "Assets/Museo/";
        const string RutaEscena = "Assets/Scenes/Museo.unity";

        // Medidas del salón (ver Assets/Museo/Salon/medidas_salon.json)
        const float RadioInterior = 6.09f;
        static readonly Vector2 CentroOculo = new Vector2(-0.233f, 1.098f);
        const float BordeVestibuloY = -7.455f;
        const float SueloExterior = -0.407f;

        // Distribución: ángulo (grados, 0 = este, 90 = norte/fondo) alrededor del centro
        const float RadioAnillo = 4.3f;

        struct Pieza
        {
            public string nombre, titulo, cultura;
            public float angulo, suavidad, escala;
            public Vector3 pedestal; // ancho (tangencial), alto, fondo (radial); se ensancha si la pieza no cabe
            public Pieza(string n, string t, string c, float a, Vector3 p, float s, float e)
            { nombre = n; titulo = t; cultura = c; angulo = a; pedestal = p; suavidad = s; escala = e; }
        }

        // Ampliación sobre la escala real, para que las piezas se aprecien en el recorrido.
        // El Lanzón queda a tamaño real (4,54 m).
        const float EscalaCeramica = 3.5f;
        const float EscalaCabezaClava = 1.8f;
        const float MargenPedestal = 0.12f; // borde libre a cada lado de la pieza

        // Orden cronológico, de izquierda a derecha al entrar
        static readonly Pieza[] Piezas =
        {
            new Pieza("CabezaClava", "Cabeza clava", "Chavín", 215f, new Vector3(0.62f, 0.85f, 1.15f), 0.05f, EscalaCabezaClava),
            new Pieza("BotellaNasca", "Botella de cerámica", "Nazca", 173.3f, new Vector3(0.55f, 0.8f, 0.55f), 0.35f, EscalaCeramica),
            new Pieza("BotellaSilbadora", "Botella silbadora de doble cuerpo", "Moche", 131.7f, new Vector3(0.55f, 0.8f, 0.55f), 0.35f, EscalaCeramica),
            new Pieza("VasijaAntropomorfa", "Vasija antropomorfa", "Moche", 90f, new Vector3(0.55f, 0.8f, 0.55f), 0.35f, EscalaCeramica),
            new Pieza("VasijaJineteLlama", "Vasija con jinete sobre una llama", "Moche", 48.3f, new Vector3(0.55f, 0.8f, 0.55f), 0.35f, EscalaCeramica),
            new Pieza("CantaroChimuInca", "Cántaro Chimú-Inca", "Chimú", 6.7f, new Vector3(0.55f, 0.8f, 0.55f), 0.45f, EscalaCeramica),
            new Pieza("AribaloInca", "Aríbalo de cerámica", "Inca", -35f, new Vector3(0.55f, 0.8f, 0.55f), 0.35f, EscalaCeramica),
        };

        static float xs = 1, zs = 1; // signos de conversión Blender -> Unity
        static Vector3 B(float x, float y, float z = 0) => new Vector3(xs * x, z, zs * y);
        static Vector3 Norte => new Vector3(0, 0, zs);
        static Vector3 Este => new Vector3(xs, 0, 0);
        static Vector3 FrenteModelo => new Vector3(0, 0, -zs); // -Y de Blender
        static Vector3 Polar(float grados, float radio) =>
            (Este * Mathf.Cos(grados * Mathf.Deg2Rad) + Norte * Mathf.Sin(grados * Mathf.Deg2Rad)) * radio;
        static Quaternion MirandoA(Vector3 dir) =>
            Quaternion.AngleAxis(Vector3.SignedAngle(FrenteModelo, Vector3.ProjectOnPlane(dir, Vector3.up), Vector3.up), Vector3.up);

        [MenuItem("Museo/Construir escena")]
        public static string Construir()
        {
            var log = new StringBuilder();
            Directory.CreateDirectory(R + "Materiales");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // ---------------------------------------------------------- salón
            var raiz = new GameObject("Museo");
            var salon = Instanciar(R + "Salon/Salon.fbx", raiz.transform);
            var lim = Limites(salon);
            xs = Mathf.Abs(lim.min.x + 7.436f) < Mathf.Abs(lim.min.x + 7.123f) ? 1 : -1;
            zs = Mathf.Abs(lim.min.z + 10.803f) < Mathf.Abs(lim.min.z + 7.197f) ? 1 : -1;
            log.AppendLine($"Salón límites {lim.min} .. {lim.max} -> xs={xs} zs={zs}");

            var matSalon = Material("Salon", new Color(1, 1, 1), R + "Salon/Salon_albedo.png", null, 0.12f);
            Asignar(salon, matSalon);
            AgregarMeshColliders(salon);
            Estatico(salon);

            var matPiedra = Material("PiedraMuro", new Color(0.72f, 0.50f, 0.36f), null, null, 0.08f);
            var muro = Instanciar(R + "Salon/MuroReconstruido.fbx", raiz.transform);
            Asignar(muro, matPiedra); AgregarMeshColliders(muro); Estatico(muro);
            var losa = Instanciar(R + "Salon/TechoLosa.fbx", raiz.transform);
            Asignar(losa, Material("PiedraTecho", new Color(0.70f, 0.52f, 0.38f), null, null, 0.05f));
            Estatico(losa);

            // suelo exterior (visible por la puerta) y bloqueo de la puerta
            var suelo = GameObject.CreatePrimitive(PrimitiveType.Plane);
            suelo.name = "SueloExterior"; suelo.transform.SetParent(raiz.transform);
            suelo.transform.position = new Vector3(0, SueloExterior - 0.01f, 0);
            suelo.transform.localScale = new Vector3(14, 1, 14);
            suelo.GetComponent<Renderer>().sharedMaterial = Material("Arena", new Color(0.74f, 0.63f, 0.48f), null, null, 0.05f);
            Estatico(suelo);

            var bloqueo = new GameObject("BloqueoPuerta");
            bloqueo.transform.SetParent(raiz.transform);
            bloqueo.transform.position = B(-0.26f, BordeVestibuloY + 0.15f, 2.0f);
            var bc = bloqueo.AddComponent<BoxCollider>(); bc.size = new Vector3(5f, 4f, 0.3f);
            bloqueo.layer = 2; // la cámara lo ignora; el visitante sí choca

            // ---------------------------------------------------------- pedestales y piezas
            var matPedestal = Material("Pedestal", new Color(0.86f, 0.80f, 0.70f), null, null, 0.25f);
            var exhib = new GameObject("Exhibicion"); exhib.transform.SetParent(raiz.transform);
            var focos = new List<(Vector3 pos, Vector3 obj, float ang, float intens)>();
            var fichas = CargarFichas();

            foreach (var p in Piezas)
            {
                Vector3 pos = Polar(p.angulo, RadioAnillo);
                Quaternion rot = MirandoA(-pos); // de frente al centro de la sala
                var grupo = new GameObject($"{p.nombre} ({p.cultura})");
                grupo.transform.SetParent(exhib.transform);
                // se arma sin girar para medir la pieza en ejes del pedestal, y luego se orienta
                grupo.transform.SetPositionAndRotation(pos, Quaternion.identity);

                var pieza = Instanciar($"{R}Piezas/{p.nombre}/{p.nombre}.fbx", grupo.transform);
                pieza.transform.localPosition = new Vector3(0, p.pedestal.y, 0);
                pieza.transform.localRotation = Quaternion.identity;
                pieza.transform.localScale = Vector3.one * p.escala;
                Asignar(pieza, MaterialPieza(p.nombre, p.suavidad));

                var medida = Limites(pieza);
                Vector3 desplaz = medida.center - pieza.transform.position;
                var tamPed = new Vector3(
                    Mathf.Max(p.pedestal.x, medida.size.x + 2 * MargenPedestal + 2 * Mathf.Abs(desplaz.x)),
                    p.pedestal.y,
                    Mathf.Max(p.pedestal.z, medida.size.z + 2 * MargenPedestal + 2 * Mathf.Abs(desplaz.z)));
                Pedestal(grupo.transform, tamPed, matPedestal);
                ColisorPieza(grupo, medida);
                grupo.transform.rotation = rot;

                var lp = Limites(pieza);
                log.AppendLine($"{p.nombre} ×{p.escala}: tamaño {medida.size.x:F3} x {medida.size.y:F3} x {medida.size.z:F3} m, " +
                               $"pedestal {tamPed.x:F2} x {tamPed.y:F2} x {tamPed.z:F2} m");

                Vector3 centroPieza = lp.center;
                Vector3 haciaCentro = -pos.normalized;
                Ficha(grupo, pieza, p.nombre, haciaCentro, p.escala, fichas, log);
                focos.Add((centroPieza + haciaCentro * 1.6f + Vector3.up * 3.6f, centroPieza, 26f, 18f));
            }

            // Lanzón al centro, bajo el óculo, mirando a la entrada
            {
                Vector3 pos = B(CentroOculo.x, CentroOculo.y);
                var grupo = new GameObject("Lanzon (Chavín)");
                grupo.transform.SetParent(exhib.transform);
                grupo.transform.SetPositionAndRotation(pos, Quaternion.identity);
                var basePlinto = new Vector3(1.5f, 0.45f, 1.5f);
                Pedestal(grupo.transform, basePlinto, matPedestal);
                var lanzon = Instanciar(R + "Piezas/Lanzon/Lanzon.fbx", grupo.transform);
                lanzon.transform.localPosition = new Vector3(0, basePlinto.y, 0);
                Asignar(lanzon, MaterialPieza("Lanzon", 0.05f));
                ColisorPieza(grupo, Limites(lanzon));
                grupo.transform.rotation = MirandoA(B(0, -1));
                var ll = Limites(lanzon);
                log.AppendLine($"Lanzon: tamaño {ll.size.x:F3} x {ll.size.y:F3} x {ll.size.z:F3} m");
                Vector3 c = ll.center;
                Vector3 frente = B(0, -1);
                Ficha(grupo, lanzon, "Lanzon", frente, 1f, fichas, log);
                Vector3 lado = Vector3.Cross(Vector3.up, frente);
                focos.Add((c + frente * 3.2f + lado * 1.6f + Vector3.up * 3.6f, c + Vector3.up * 0.6f, 32f, 45f));
                focos.Add((c + frente * 3.2f - lado * 1.6f + Vector3.up * 3.6f, c + Vector3.up * 0.6f, 32f, 45f));
            }

            // ---------------------------------------------------------- iluminación
            var luces = new GameObject("Iluminacion"); luces.transform.SetParent(raiz.transform);

            var sol = new GameObject("Sol").AddComponent<Light>();
            sol.transform.SetParent(luces.transform);
            sol.type = LightType.Directional;
            sol.color = new Color(1f, 0.90f, 0.76f);
            sol.intensity = 1.5f;
            sol.shadows = LightShadows.Soft;
            sol.transform.rotation = Quaternion.LookRotation(Vector3.down * 0.96f + Norte * 0.28f);

            int i = 0;
            foreach (var f in focos)
            {
                var l = new GameObject($"Foco_{i++:00}").AddComponent<Light>();
                l.transform.SetParent(luces.transform);
                l.type = LightType.Spot;
                l.color = new Color(1f, 0.82f, 0.62f);
                l.intensity = f.intens;
                l.range = 9f;
                l.spotAngle = f.ang;
                l.innerSpotAngle = f.ang * 0.55f;
                l.shadows = LightShadows.None;
                l.transform.position = f.pos;
                l.transform.rotation = Quaternion.LookRotation(f.obj - f.pos);
            }
            for (int k = 0; k < 4; k++)
            {
                var l = new GameObject($"Relleno_{k}").AddComponent<Light>();
                l.transform.SetParent(luces.transform);
                l.type = LightType.Point;
                l.color = new Color(1f, 0.78f, 0.55f);
                l.intensity = 9f;
                l.range = 9f;
                l.shadows = LightShadows.None;
                l.transform.position = Polar(45 + 90 * k, 3.2f) + Vector3.up * 5f;
            }

            var cielo = new Material(Shader.Find("Skybox/Procedural")) { name = "Cielo" };
            cielo.SetFloat("_SunSize", 0.03f);
            cielo.SetFloat("_AtmosphereThickness", 0.9f);
            cielo.SetColor("_SkyTint", new Color(0.55f, 0.62f, 0.75f));
            cielo.SetFloat("_Exposure", 1.1f);
            AssetDatabase.CreateAsset(cielo, R + "Materiales/Cielo.mat");
            RenderSettings.skybox = cielo;
            RenderSettings.sun = sol;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.52f, 0.46f);
            RenderSettings.ambientEquatorColor = new Color(0.46f, 0.39f, 0.32f);
            RenderSettings.ambientGroundColor = new Color(0.26f, 0.21f, 0.17f);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;

            // posprocesado
            var vol = new GameObject("Posprocesado").AddComponent<Volume>();
            vol.transform.SetParent(raiz.transform);
            vol.isGlobal = true;
            vol.sharedProfile = Perfil();

            // ---------------------------------------------------------- visitante y cámara
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 200f; cam.fieldOfView = 55f;
            camGo.AddComponent<AudioListener>();
            var datos = camGo.AddComponent<UniversalAdditionalCameraData>();
            datos.renderPostProcessing = true;
            datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

            var visitante = new GameObject("Visitante");
            visitante.transform.SetPositionAndRotation(B(0, -4.2f, 0.05f), Quaternion.LookRotation(Norte));
            var cc = visitante.AddComponent<CharacterController>();
            cc.height = 1.7f; cc.radius = 0.28f; cc.center = new Vector3(0, 0.86f, 0);
            cc.stepOffset = 0.3f; cc.slopeLimit = 50f; cc.skinWidth = 0.03f;
            var (personaje, velClipCaminar, velClipCorrer) = Personaje(visitante.transform, log);
            foreach (var t in visitante.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = 2;

            var ctrl = visitante.AddComponent<ControladorTerceraPersona>();
            ctrl.camara = camGo.transform; ctrl.modelo = personaje.transform;
            ctrl.velocidadClipCaminar = velClipCaminar;
            ctrl.velocidadClipCorrer = velClipCorrer;
            var orb = camGo.AddComponent<CamaraTerceraPersona>();
            orb.objetivo = visitante.transform;
            camGo.transform.SetPositionAndRotation(visitante.transform.position + Vector3.up * 2.2f - Norte * 3f, Quaternion.LookRotation(Norte));

            // ---------------------------------------------------------- interfaz: punto de mira e inspección
            var interfaz = new GameObject("Interfaz").AddComponent<InspeccionPiezas>();
            interfaz.camara = cam;
            interfaz.jugador = visitante.transform;
            interfaz.controlador = ctrl;
            interfaz.orbita = orb;
            interfaz.fuenteTitulo = Fuente("Cinzel-Bold");
            interfaz.fuenteVersal = Fuente("Cinzel-Regular");
            interfaz.fuenteTexto = Fuente("CormorantGaramond-Medium");
            interfaz.fuenteCursiva = Fuente("CormorantGaramond-MediumItalic");
            interfaz.fuenteResalte = Fuente("CormorantGaramond-SemiBold");
            cam.cullingMask &= ~(1 << InspeccionPiezas.CapaInspeccion);

            // ---------------------------------------------------------- guardar
            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), RutaEscena);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
            AssetDatabase.SaveAssets();
            log.AppendLine("Escena guardada en " + RutaEscena);
            Debug.Log(log.ToString());
            return log.ToString();
        }

        // ------------------------------------------------------------------ personaje (Mixamo)
        const string RP = R + "Personaje/Humano/";
        const float AlturaPersonaje = 1.72f;
        static readonly string[] ClipsPersonaje = { "Idle", "Walking", "Running" };

        /// Instancia el humanoide (malla de Personaje.fbx en T-pose), lo lleva a 1,72 m,
        /// le pone la textura y le añade las animaciones de Mixamo como clips legacy.
        /// Walking y Running se exportaron sin "In Place": se les quita el avance de la
        /// cadera (el controlador ya mueve al visitante) y se mide a qué velocidad
        /// avanzaban, para sincronizar los pasos con la velocidad real.
        static (GameObject modelo, float velCaminar, float velCorrer) Personaje(Transform padre, StringBuilder log)
        {
            var modelo = Instanciar(RP + "Personaje.fbx", padre);
            modelo.name = "Modelo";
            modelo.transform.localPosition = Vector3.zero;
            modelo.transform.localRotation = Quaternion.identity; // Mixamo mira hacia +Z
            Asignar(modelo, Material("Personaje", Color.white, RP + "Personaje_albedo.jpg", null, 0.3f));

            float altura = Limites(modelo).size.y;
            modelo.transform.localScale = Vector3.one * (AlturaPersonaje / altura);

            var anim = modelo.GetComponent<Animation>();
            if (!anim) anim = modelo.AddComponent<Animation>();
            foreach (var st in anim.Cast<AnimationState>().Select(s => s.name).ToList()) anim.RemoveClip(st);

            Directory.CreateDirectory(RP + "Clips");
            var cadera = modelo.GetComponentsInChildren<Transform>().First(t => t.name.EndsWith("Hips"));
            var velocidades = new Dictionary<string, float>();
            foreach (var n in ClipsPersonaje)
            {
                var src = AssetDatabase.LoadAllAssetsAtPath(RP + n + ".fbx").OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
                // avance real de la cadera en un ciclo (en metros del mundo)
                src.SampleAnimation(modelo, 0f); Vector3 a = cadera.position;
                float casiFin = src.length * 0.999f; // en bucle, length equivale a 0
                src.SampleAnimation(modelo, casiFin); Vector3 b = cadera.position;
                velocidades[n] = Vector3.ProjectOnPlane(b - a, Vector3.up).magnitude / casiFin;

                var clip = ClipEnSitio(src, n);
                string ruta = $"{RP}Clips/{n}.anim";
                AssetDatabase.DeleteAsset(ruta);
                AssetDatabase.CreateAsset(clip, ruta);
                anim.AddClip(clip, n);
            }
            anim.clip = anim.GetClip("Idle");
            anim.playAutomatically = true;

            // pies en el suelo: se toma la pose de reposo y se baja/sube hasta que la punta del pie toque y = 0
            anim.GetClip("Idle").SampleAnimation(modelo, 0f);
            float pie = modelo.GetComponentsInChildren<Transform>()
                .Where(t => t.name.Contains("Toe_End") || t.name.Contains("ToeBase"))
                .Select(t => t.position.y).DefaultIfEmpty(padre.position.y).Min();
            modelo.transform.localPosition = new Vector3(0, padre.position.y - pie + 0.01f, 0);

            log.AppendLine($"Personaje: {altura:F2} m -> {AlturaPersonaje} m (×{AlturaPersonaje / altura:F2}); pies ajustados {modelo.transform.localPosition.y:+0.000;-0.000} m; " +
                           $"avance original de los clips: caminar {velocidades["Walking"]:F2} m/s, correr {velocidades["Running"]:F2} m/s");
            return (modelo, velocidades["Walking"], velocidades["Running"]);
        }

        /// Copia legacy del clip sin el avance horizontal de la cadera (se resta la deriva lineal,
        /// así se conserva el balanceo y el ciclo cierra en el mismo punto).
        static AnimationClip ClipEnSitio(AnimationClip src, string nombre)
        {
            var clip = new AnimationClip { name = nombre, legacy = true, frameRate = src.frameRate, wrapMode = WrapMode.Loop };
            foreach (var b in AnimationUtility.GetCurveBindings(src))
            {
                var curva = AnimationUtility.GetEditorCurve(src, b);
                bool avance = b.path.EndsWith("Hips") && (b.propertyName == "m_LocalPosition.z" || b.propertyName == "m_LocalPosition.x");
                if (avance && curva.length > 1)
                {
                    float deriva = curva.Evaluate(src.length) - curva.Evaluate(0f);
                    float pendiente = deriva / src.length;
                    var keys = curva.keys;
                    for (int i = 0; i < keys.Length; i++)
                    {
                        keys[i].value -= pendiente * keys[i].time;
                        keys[i].inTangent -= pendiente;
                        keys[i].outTangent -= pendiente;
                    }
                    curva.keys = keys;
                }
                AnimationUtility.SetEditorCurve(clip, b, curva);
            }
            clip.wrapMode = WrapMode.Loop;
            return clip;
        }

        // ------------------------------------------------------------------ fichas de las piezas
        [System.Serializable] class DatosFicha { public string nombre, titulo, cultura, periodo, material, medidas, descripcion, historia; }
        [System.Serializable] class ListaFichas { public DatosFicha[] fichas; }

        static Dictionary<string, DatosFicha> CargarFichas()
        {
            string ruta = R + "Textos/fichas.json";
            var lista = JsonUtility.FromJson<ListaFichas>(File.ReadAllText(ruta, Encoding.UTF8));
            return lista.fichas.ToDictionary(f => f.nombre);
        }

        static void Ficha(GameObject grupo, GameObject modelo, string nombre, Vector3 frente, float escala,
                          Dictionary<string, DatosFicha> fichas, StringBuilder log)
        {
            var pe = grupo.AddComponent<PiezaExhibida>();
            pe.modelo = modelo.transform;
            pe.frente = frente;
            if (!fichas.TryGetValue(nombre, out var f)) { log.AppendLine($"AVISO: sin ficha para {nombre}"); pe.titulo = nombre; return; }
            pe.titulo = f.titulo; pe.cultura = f.cultura; pe.periodo = f.periodo; pe.material = f.material;
            pe.medidas = Mathf.Approximately(escala, 1f) ? f.medidas
                : $"{f.medidas} (en la sala se muestra ampliada ×{escala.ToString("0.#", new System.Globalization.CultureInfo("es-ES"))})";
            pe.descripcion = f.descripcion; pe.historia = f.historia;
        }

        /// Caja que cubre la pieza, en el grupo (que debe estar sin girar al llamarla)
        static void ColisorPieza(GameObject grupo, Bounds medida)
        {
            var bc = grupo.AddComponent<BoxCollider>();
            bc.center = medida.center - grupo.transform.position;
            bc.size = medida.size;
        }

        static Font Fuente(string nombre)
        {
            var f = AssetDatabase.LoadAssetAtPath<Font>($"{R}Fuentes/{nombre}.ttf");
            if (!f) throw new FileNotFoundException("No se encontró la fuente " + nombre);
            return f;
        }

        // ------------------------------------------------------------------ utilidades
        static GameObject Instanciar(string ruta, Transform padre)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(ruta);
            if (!prefab) throw new FileNotFoundException("No se encontró " + ruta);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, padre);
            go.transform.localPosition = Vector3.zero;
            return go;
        }

        static GameObject Pedestal(Transform padre, Vector3 tam, Material mat)
        {
            var ped = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ped.name = "Pedestal";
            ped.transform.SetParent(padre, false);
            ped.transform.localPosition = new Vector3(0, tam.y / 2f, 0);
            ped.transform.localScale = new Vector3(tam.x, tam.y, tam.z);
            ped.GetComponent<Renderer>().sharedMaterial = mat;
            Estatico(ped);
            return ped;
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void Asignar(GameObject go, Material m)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>())
                r.sharedMaterials = Enumerable.Repeat(m, Mathf.Max(1, r.sharedMaterials.Length)).ToArray();
        }

        static void AgregarMeshColliders(GameObject go)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
        }

        static void Estatico(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>())
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
        }

        static Material MaterialPieza(string nombre, float suavidad)
        {
            string carpeta = $"{R}Piezas/{nombre}/";
            string albedo = new[] { ".jpg", ".png" }.Select(e => carpeta + nombre + "_albedo" + e).FirstOrDefault(File.Exists);
            string normal = File.Exists(carpeta + nombre + "_normal.png") ? carpeta + nombre + "_normal.png" : null;
            return Material(nombre, Color.white, albedo, normal, suavidad);
        }

        static Material Material(string nombre, Color color, string albedo, string normal, float suavidad)
        {
            string ruta = $"{R}Materiales/{nombre}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
            if (!m)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, ruta);
            }
            m.SetColor("_BaseColor", color);
            m.SetFloat("_Smoothness", suavidad);
            m.SetFloat("_Metallic", 0f);
            if (albedo != null) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(albedo));
            if (normal != null)
            {
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(normal));
                m.EnableKeyword("_NORMALMAP");
            }
            EditorUtility.SetDirty(m);
            return m;
        }

        static VolumeProfile Perfil()
        {
            string ruta = R + "Materiales/PerfilMuseo.asset";
            AssetDatabase.DeleteAsset(ruta);
            var perfil = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(perfil, ruta);

            var tm = perfil.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.ACES);
            var bl = perfil.Add<Bloom>(true); bl.intensity.Override(0.35f); bl.threshold.Override(1.0f); bl.scatter.Override(0.6f);
            var ca = perfil.Add<ColorAdjustments>(true); ca.postExposure.Override(0.35f); ca.contrast.Override(8f); ca.saturation.Override(5f);
            var vi = perfil.Add<Vignette>(true); vi.intensity.Override(0.22f); vi.smoothness.Override(0.5f);
            foreach (var c in perfil.components) AssetDatabase.AddObjectToAsset(c, perfil);
            EditorUtility.SetDirty(perfil);
            AssetDatabase.SaveAssets();
            return perfil;
        }
    }
}
