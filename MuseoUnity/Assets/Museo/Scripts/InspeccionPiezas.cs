using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Museo
{
    /// Punto de mira, aviso "E · Examinar" y vista de inspección de las piezas.
    /// En la inspección la pieza se muestra grande (arrastrar = girar, rueda = acercar)
    /// junto a una hoja de pergamino con su ficha. E o Esc vuelven al recorrido.
    /// Toda la interfaz se crea por código al iniciar.
    public class InspeccionPiezas : MonoBehaviour
    {
        [Header("Escena")]
        public Camera camara;
        public Transform jugador;
        public ControladorTerceraPersona controlador;
        public CamaraTerceraPersona orbita;
        [Tooltip("Distancia máxima (m) entre el visitante y la pieza para poder examinarla")]
        public float distanciaMax = 3f;

        [Header("Fuentes")]
        public Font fuenteTitulo;   // Cinzel Bold
        public Font fuenteVersal;   // Cinzel Regular
        public Font fuenteTexto;    // Cormorant Garamond Medium
        public Font fuenteCursiva;  // Cormorant Garamond Medium Italic
        public Font fuenteResalte;  // Cormorant Garamond SemiBold

        public const int CapaInspeccion = 30;
        static readonly Vector3 Escenario = new Vector3(0, -300, 0);
        static readonly Vector2 Centro = new Vector2(0.5f, 0.5f);
        static readonly Color Tinta = new Color(0.19f, 0.11f, 0.06f);
        static readonly Color TintaRoja = new Color(0.52f, 0.19f, 0.09f);
        static readonly Color TintaSuave = new Color(0.36f, 0.24f, 0.15f);
        static readonly Color Dorado = new Color(1f, 0.83f, 0.50f);
        const float AnchoHoja = 720f, AltoHoja = 960f, MargenHoja = 70f;
        const float Fov = 30f;

        // interfaz
        GameObject hud;
        RectTransform punto; Image puntoImg;
        CanvasGroup aviso; Text avisoTexto;
        CanvasGroup capa; RectTransform hoja, visor, contenido;
        Text tCultura, tTitulo, tPeriodo, tFicha, tDescripcion, tHistoria, tMas;
        Image fundido;
        Sprite sCirculo, sRedondeado, sPergamino;

        // escenario de inspección
        GameObject escenario; Transform pivote; Camera camInspeccion; GameObject clon;

        PiezaExhibida enfocada;
        bool inspeccionando, arrastrando;
        float yaw, pitch, yawObj, pitchObj, dist, distObj, ultimoArrastre, tAbierto;
        float scroll, scrollObj;

        // ------------------------------------------------------------------ ciclo de vida
        void Awake()
        {
            if (!camara) camara = Camera.main;
            if (camara) camara.cullingMask &= ~(1 << CapaInspeccion);
            sCirculo = CrearCirculo(64);
            sRedondeado = CrearRedondeado(64, 16);
            sPergamino = CrearPergamino(512, 683);

            var go = new GameObject("CanvasMuseo", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var esc = go.GetComponent<CanvasScaler>();
            esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            esc.referenceResolution = new Vector2(1920, 1080);
            esc.matchWidthOrHeight = 1f; // el alto siempre mide 1080 unidades

            ConstruirHud(go.transform);
            ConstruirInspeccion(go.transform);
            fundido = Img("Fundido", go.transform, null, new Color(0, 0, 0, 0));
            Estirar(fundido.rectTransform);
            ConstruirEscenario();
        }

        void Update()
        {
            var k = Keyboard.current; var m = Mouse.current; var g = Gamepad.current;
            bool pulsaE = (k != null && k.eKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame);
            bool pulsaSalir = (k != null && k.escapeKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame);
            float dt = Time.unscaledDeltaTime;

            if (!inspeccionando)
            {
                enfocada = Apuntar();
                if (enfocada) avisoTexto.text = "Examinar  ·  " + enfocada.titulo;
                aviso.alpha = Mathf.MoveTowards(aviso.alpha, enfocada ? 1f : 0f, dt * 7f);
                float tam = Mathf.Lerp(punto.sizeDelta.x, enfocada ? 15f : 9f, 1f - Mathf.Exp(-14f * dt));
                punto.sizeDelta = new Vector2(tam, tam);
                puntoImg.color = Color.Lerp(puntoImg.color, enfocada ? Dorado : new Color(1, 1, 1, 0.85f), 1f - Mathf.Exp(-14f * dt));
                if (pulsaE && enfocada) Abrir(enfocada);
            }
            else if (pulsaE || pulsaSalir) Cerrar();
            else Inspeccionar(m, g, dt);

            if (fundido.color.a > 0f)
                fundido.color = new Color(0, 0, 0, Mathf.MoveTowards(fundido.color.a, 0f, dt * 3.5f));
        }

        // ------------------------------------------------------------------ apuntar
        PiezaExhibida[] piezas;

        PiezaExhibida Apuntar()
        {
            if (!camara) return null;
            // 1) lo que hay justo en el centro de la pantalla
            Ray r = camara.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            if (Physics.Raycast(r, out RaycastHit hit, 15f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            {
                var p = hit.collider.GetComponentInParent<PiezaExhibida>();
                if (p && p.modelo && DistanciaA(p) <= distanciaMax) return p;
            }
            // 2) si no, la pieza cercana que esté más o menos en la dirección de la vista
            //    (la cámara en tercera persona suele apuntar por encima de las piezas)
            if (piezas == null) piezas = FindObjectsByType<PiezaExhibida>(FindObjectsSortMode.None);
            Vector3 vista = Vector3.ProjectOnPlane(camara.transform.forward, Vector3.up).normalized;
            PiezaExhibida mejor = null; float mejorAng = 22f;
            foreach (var p in piezas)
            {
                if (!p || !p.modelo || DistanciaA(p) > distanciaMax) continue;
                Vector3 hacia = Vector3.ProjectOnPlane(Centro3D(p) - camara.transform.position, Vector3.up);
                float ang = Vector3.Angle(vista, hacia);
                if (ang < mejorAng) { mejorAng = ang; mejor = p; }
            }
            return mejor;
        }

        static Vector3 Centro3D(PiezaExhibida p) =>
            p.TryGetComponent<Collider>(out var c) ? c.bounds.center : p.transform.position;

        // distancia horizontal del visitante al borde de la pieza (o de su pedestal)
        float DistanciaA(PiezaExhibida p)
        {
            if (!jugador) return 0f;
            Bounds b = p.TryGetComponent<Collider>(out var c) ? c.bounds : new Bounds(p.transform.position, Vector3.one);
            foreach (var col in p.GetComponentsInChildren<Collider>()) b.Encapsulate(col.bounds);
            Vector3 d = b.ClosestPoint(jugador.position) - jugador.position; d.y = 0f;
            return d.magnitude;
        }

        // ------------------------------------------------------------------ abrir / cerrar
        void Abrir(PiezaExhibida p)
        {
            inspeccionando = true;
            arrastrando = false;

            tCultura.text = ("Cultura " + p.cultura).ToUpperInvariant();
            tTitulo.text = p.titulo;
            tPeriodo.text = p.periodo;
            tFicha.text = $"<color=#8A3A1A>Material</color>    {p.material}\n<color=#8A3A1A>Tamaño real</color>    {p.medidas}";
            tDescripcion.text = p.descripcion;
            tHistoria.text = p.historia;
            scroll = scrollObj = 0f;

            // copia de la pieza, de frente a la cámara y normalizada a radio 1
            if (clon) Destroy(clon);
            clon = Instantiate(p.modelo.gameObject);
            clon.name = "Clon_" + p.modelo.name;
            foreach (var c in clon.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var t in clon.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = CapaInspeccion;
            Vector3 frente = Vector3.ProjectOnPlane(p.frente, Vector3.up);
            if (frente.sqrMagnitude < 1e-4f) frente = Vector3.back;
            Quaternion giro = Quaternion.AngleAxis(Vector3.SignedAngle(frente, Vector3.back, Vector3.up), Vector3.up);
            clon.transform.SetPositionAndRotation(Escenario, giro * p.modelo.rotation);
            clon.transform.localScale = p.modelo.lossyScale;
            var b = Limites(clon);
            clon.transform.localScale *= 1f / Mathf.Max(0.001f, b.extents.magnitude);
            b = Limites(clon);
            clon.transform.position += Escenario - b.center;
            pivote.SetPositionAndRotation(Escenario, Quaternion.identity);
            clon.transform.SetParent(pivote, true);

            yaw = yawObj = 0f; pitch = pitchObj = 0f;
            AjustarHoja();
            dist = distObj = DistanciaInicial();
            ultimoArrastre = Time.unscaledTime;
            escenario.SetActive(true);
            ColocarCamara();

            if (camara) camara.enabled = false;
            if (controlador) controlador.enabled = false;
            if (orbita) orbita.enabled = false;
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;

            hud.SetActive(false);
            capa.gameObject.SetActive(true);
            capa.alpha = 0f; tAbierto = 0f;
            contenido.anchoredPosition = Vector2.zero;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(contenido);
            fundido.color = new Color(0, 0, 0, 1f);
        }

        void Cerrar()
        {
            inspeccionando = false;
            arrastrando = false;
            if (clon) Destroy(clon);
            escenario.SetActive(false);
            capa.gameObject.SetActive(false);
            hud.SetActive(true);
            enfocada = null; aviso.alpha = 0f;

            if (camara) camara.enabled = true;
            if (controlador) controlador.enabled = true;
            if (orbita) orbita.enabled = true;
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            fundido.color = new Color(0, 0, 0, 0.7f);
        }

        // ------------------------------------------------------------------ inspección
        void Inspeccionar(Mouse m, Gamepad g, float dt)
        {
            // entrada de la hoja
            tAbierto += dt;
            float e = 1f - Mathf.Pow(1f - Mathf.Clamp01(tAbierto / 0.45f), 3f);
            capa.alpha = e;
            AjustarHoja();
            hoja.anchoredPosition = new Vector2(-MargenHoja * hoja.localScale.x + (1f - e) * 140f, 0f);

            Vector2 pos = m != null ? m.position.ReadValue() : Vector2.zero;
            bool sobreHoja = SobreHoja(pos);
            if (m != null)
            {
                if (m.leftButton.wasPressedThisFrame && !sobreHoja) arrastrando = true;
                if (!m.leftButton.isPressed) arrastrando = false;
                if (arrastrando)
                {
                    Vector2 d = m.delta.ReadValue();
                    yawObj -= d.x * 0.35f;
                    pitchObj = Mathf.Clamp(pitchObj + d.y * 0.25f, -55f, 55f);
                    ultimoArrastre = Time.unscaledTime;
                }
                float rueda = m.scroll.ReadValue().y;
                if (Mathf.Abs(rueda) > 0.01f)
                {
                    if (sobreHoja) scrollObj -= Mathf.Sign(rueda) * 70f;
                    else distObj = Mathf.Clamp(distObj - Mathf.Sign(rueda) * 0.35f, 1.8f, 6.5f);
                }
            }
            if (g != null)
            {
                Vector2 s = g.rightStick.ReadValue();
                if (s.sqrMagnitude > 0.04f)
                {
                    yawObj -= s.x * 120f * dt;
                    pitchObj = Mathf.Clamp(pitchObj + s.y * 90f * dt, -55f, 55f);
                    ultimoArrastre = Time.unscaledTime;
                }
                scrollObj -= g.leftStick.ReadValue().y * 600f * dt;
            }
            if (Time.unscaledTime - ultimoArrastre > 3f) yawObj += 10f * dt; // giro lento si no se toca

            float suave = 1f - Mathf.Exp(-12f * dt);
            yaw = Mathf.Lerp(yaw, yawObj, suave);
            pitch = Mathf.Lerp(pitch, pitchObj, suave);
            dist = Mathf.Lerp(dist, distObj, suave);
            pivote.rotation = Quaternion.AngleAxis(pitch, Vector3.right) * Quaternion.AngleAxis(yaw, Vector3.up);
            ColocarCamara();

            // desplazamiento del texto de la hoja
            float sobrante = Mathf.Max(0f, contenido.rect.height - visor.rect.height);
            scrollObj = Mathf.Clamp(scrollObj, 0f, sobrante);
            scroll = Mathf.Lerp(scroll, scrollObj, suave);
            contenido.anchoredPosition = new Vector2(0f, scroll);
            tMas.enabled = sobrante > 4f && scrollObj < sobrante - 4f;
        }

        void ColocarCamara()
        {
            // la pieza se centra en el espacio libre a la izquierda de la hoja
            float bordeHoja = Screen.width > 0 ? BordeIzquierdoHoja() / Screen.width : 0.6f;
            float ndc = Mathf.Clamp(bordeHoja, 0.3f, 1f) - 1f; // centro del espacio libre en coordenadas -1..1
            float tanH = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad) * camInspeccion.aspect;
            float lateral = -ndc * dist * tanH;
            camInspeccion.transform.SetPositionAndRotation(Escenario + new Vector3(lateral, 0f, -dist), Quaternion.identity);
        }

        // en pantallas estrechas la hoja se reduce para dejar a la pieza al menos la mitad del ancho
        void AjustarHoja()
        {
            float ancho = ((RectTransform)capa.transform).rect.width;
            float esc = ancho > 0f ? Mathf.Min(1f, 0.5f * ancho / (AnchoHoja + MargenHoja)) : 1f;
            hoja.localScale = new Vector3(esc, esc, 1f);
        }

        // distancia para que la pieza (radio 1) quepa en el espacio libre a la izquierda de la hoja
        float DistanciaInicial()
        {
            Canvas.ForceUpdateCanvases();
            float libre = Mathf.Clamp(Screen.width > 0 ? BordeIzquierdoHoja() / Screen.width : 0.6f, 0.3f, 1f);
            float tanV = Mathf.Tan(Fov * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * camInspeccion.aspect;
            return Mathf.Clamp(Mathf.Max(1.08f / tanV * 0.98f, 1.1f / (libre * tanH)), 4.1f, 6.5f);
        }

        float BordeIzquierdoHoja()
        {
            var c = new Vector3[4];
            hoja.GetWorldCorners(c);
            return c[0].x;
        }

        bool SobreHoja(Vector2 p)
        {
            var c = new Vector3[4];
            hoja.GetWorldCorners(c);
            return p.x >= c[0].x && p.x <= c[2].x && p.y >= c[0].y && p.y <= c[2].y;
        }

        // ------------------------------------------------------------------ construcción de la interfaz
        void ConstruirHud(Transform raiz)
        {
            hud = Rect("HUD", raiz, Vector2.zero, Vector2.one, Centro, Vector2.zero, Vector2.zero).gameObject;

            punto = Rect("Punto", hud.transform, Centro, Centro, Centro, Vector2.zero, new Vector2(9, 9));
            puntoImg = punto.gameObject.AddComponent<Image>();
            puntoImg.sprite = sCirculo; puntoImg.raycastTarget = false;
            puntoImg.color = new Color(1, 1, 1, 0.85f);
            var sombra = punto.gameObject.AddComponent<Outline>();
            sombra.effectColor = new Color(0, 0, 0, 0.45f); sombra.effectDistance = new Vector2(1.2f, -1.2f);

            // píldora: [E] Examinar · pieza
            var av = Rect("Aviso", hud.transform, Centro, Centro, new Vector2(0.5f, 1f), new Vector2(0, -38), Vector2.zero);
            var fondo = av.gameObject.AddComponent<Image>();
            fondo.sprite = sRedondeado; fondo.type = Image.Type.Sliced; fondo.raycastTarget = false;
            fondo.color = new Color(0.06f, 0.04f, 0.03f, 0.62f);
            aviso = av.gameObject.AddComponent<CanvasGroup>();
            aviso.alpha = 0f; aviso.blocksRaycasts = false; aviso.interactable = false;
            var h = av.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.padding = new RectOffset(10, 24, 8, 8); h.spacing = 14; h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
            var csf = av.gameObject.AddComponent<ContentSizeFitter>();
            csf.horizontalFit = csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var tecla = Img("TeclaE", av, sRedondeado, new Color(0.97f, 0.91f, 0.78f));
            tecla.type = Image.Type.Sliced;
            var le = tecla.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = le.preferredHeight = 44;
            var tE = Txt(tecla.transform, "E", fuenteTitulo, 26, Tinta, TextAnchor.MiddleCenter);
            Estirar(tE.rectTransform); tE.text = "E";

            avisoTexto = Txt(av, "Texto", fuenteResalte, 30, new Color(1f, 0.96f, 0.88f), TextAnchor.MiddleLeft);
            avisoTexto.horizontalOverflow = HorizontalWrapMode.Overflow;
            avisoTexto.text = "Examinar";
        }

        void ConstruirInspeccion(Transform raiz)
        {
            var rCapa = Rect("Inspeccion", raiz, Vector2.zero, Vector2.one, Centro, Vector2.zero, Vector2.zero);
            capa = rCapa.gameObject.AddComponent<CanvasGroup>();
            capa.blocksRaycasts = false; capa.interactable = false;

            // instrucciones abajo a la izquierda
            var ayuda = Txt(rCapa, "Ayuda", fuenteResalte, 27, new Color(1f, 0.95f, 0.85f, 0.78f), TextAnchor.LowerLeft);
            var ra = ayuda.rectTransform;
            ra.anchorMin = ra.anchorMax = ra.pivot = Vector2.zero; ra.anchoredPosition = new Vector2(48, 38); ra.sizeDelta = new Vector2(1000, 40);
            ayuda.horizontalOverflow = HorizontalWrapMode.Overflow;
            ayuda.text = "Arrastra para girar   ·   Rueda para acercar   ·   <color=#FFD27F>E</color> o <color=#FFD27F>Esc</color> para volver";
            var sa = ayuda.gameObject.AddComponent<Shadow>(); sa.effectColor = new Color(0, 0, 0, 0.6f);

            // hoja de pergamino a la derecha
            hoja = Rect("Hoja", rCapa, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-MargenHoja, 0), new Vector2(AnchoHoja, AltoHoja));
            var sombra = Img("Sombra", hoja, sPergamino, new Color(0, 0, 0, 0.55f));
            Estirar(sombra.rectTransform); sombra.rectTransform.offsetMin = new Vector2(10, -16); sombra.rectTransform.offsetMax = new Vector2(10, -16);
            var papel = Img("Pergamino", hoja, sPergamino, Color.white);
            Estirar(papel.rectTransform);

            visor = Rect("Visor", hoja, Vector2.zero, Vector2.one, Centro, Vector2.zero, Vector2.zero);
            visor.offsetMin = new Vector2(84, 100); visor.offsetMax = new Vector2(-84, -88);
            // margen lateral extra en la máscara: las cursivas y mayúsculas sobresalen un poco de su caja
            visor.gameObject.AddComponent<RectMask2D>().padding = new Vector4(-16, 0, -16, 0);

            contenido = Rect("Contenido", visor, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, Vector2.zero);
            var v = contenido.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 6; v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            var f = contenido.gameObject.AddComponent<ContentSizeFitter>();
            f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            tCultura = Txt(contenido, "Cultura", fuenteVersal, 22, TintaRoja, TextAnchor.UpperCenter);
            tTitulo = Txt(contenido, "Titulo", fuenteTitulo, 44, Tinta, TextAnchor.UpperCenter);
            tTitulo.lineSpacing = 0.92f;
            tPeriodo = Txt(contenido, "Periodo", fuenteCursiva, 29, TintaSuave, TextAnchor.UpperCenter);
            Separador(contenido);
            tFicha = Txt(contenido, "Ficha", fuenteTexto, 25, Tinta, TextAnchor.UpperLeft);
            tFicha.lineSpacing = 1.05f;
            Espacio(contenido, 10);
            Encabezado(contenido, "Descripción");
            tDescripcion = Txt(contenido, "Descripcion", fuenteTexto, 28, Tinta, TextAnchor.UpperLeft);
            Espacio(contenido, 12);
            Encabezado(contenido, "Historia");
            tHistoria = Txt(contenido, "Historia", fuenteTexto, 28, Tinta, TextAnchor.UpperLeft);
            Espacio(contenido, 8);

            tMas = Txt(hoja, "Mas", fuenteCursiva, 21, TintaSuave, TextAnchor.LowerCenter);
            var rm = tMas.rectTransform;
            rm.anchorMin = new Vector2(0, 0); rm.anchorMax = new Vector2(1, 0); rm.pivot = new Vector2(0.5f, 0);
            rm.anchoredPosition = new Vector2(0, 58); rm.sizeDelta = new Vector2(0, 30);
            tMas.text = "— gira la rueda sobre la hoja para leer más —";

            capa.gameObject.SetActive(false);
        }

        void Encabezado(Transform padre, string texto)
        {
            var t = Txt(padre, "Encabezado", fuenteTitulo, 22, TintaRoja, TextAnchor.UpperLeft);
            t.text = texto.ToUpperInvariant();
        }

        void Separador(Transform padre)
        {
            var s = Rect("Separador", padre, Vector2.zero, Vector2.one, Centro, Vector2.zero, Vector2.zero);
            var le = s.gameObject.AddComponent<LayoutElement>(); le.minHeight = le.preferredHeight = 34;
            Color c = new Color(TintaRoja.r, TintaRoja.g, TintaRoja.b, 0.75f);
            var izq = Img("Izq", s, null, c).rectTransform;
            izq.anchorMin = new Vector2(0.08f, 0.5f); izq.anchorMax = new Vector2(0.46f, 0.5f); izq.sizeDelta = new Vector2(0, 2);
            var der = Img("Der", s, null, c).rectTransform;
            der.anchorMin = new Vector2(0.54f, 0.5f); der.anchorMax = new Vector2(0.92f, 0.5f); der.sizeDelta = new Vector2(0, 2);
            var rombo = Img("Rombo", s, null, c).rectTransform;
            rombo.anchorMin = rombo.anchorMax = Centro; rombo.sizeDelta = new Vector2(11, 11);
            rombo.localRotation = Quaternion.Euler(0, 0, 45);
            var p1 = Img("Punto1", s, null, c).rectTransform;
            p1.anchorMin = p1.anchorMax = new Vector2(0.08f, 0.5f); p1.sizeDelta = new Vector2(5, 5); p1.localRotation = Quaternion.Euler(0, 0, 45);
            var p2 = Img("Punto2", s, null, c).rectTransform;
            p2.anchorMin = p2.anchorMax = new Vector2(0.92f, 0.5f); p2.sizeDelta = new Vector2(5, 5); p2.localRotation = Quaternion.Euler(0, 0, 45);
        }

        static void Espacio(Transform padre, float alto)
        {
            var e = new GameObject("Espacio", typeof(RectTransform), typeof(LayoutElement));
            e.transform.SetParent(padre, false);
            var le = e.GetComponent<LayoutElement>(); le.minHeight = le.preferredHeight = alto;
        }

        void ConstruirEscenario()
        {
            escenario = new GameObject("EscenarioInspeccion");
            escenario.transform.SetParent(transform, false);
            escenario.transform.position = Escenario;
            pivote = new GameObject("Pivote").transform;
            pivote.SetParent(escenario.transform, false);

            var cg = new GameObject("CamaraInspeccion");
            cg.transform.SetParent(escenario.transform, false);
            camInspeccion = cg.AddComponent<Camera>();
            camInspeccion.cullingMask = 1 << CapaInspeccion;
            camInspeccion.clearFlags = CameraClearFlags.SolidColor;
            camInspeccion.backgroundColor = new Color(0.075f, 0.055f, 0.045f);
            camInspeccion.fieldOfView = Fov;
            camInspeccion.nearClipPlane = 0.05f; camInspeccion.farClipPlane = 60f;
            camInspeccion.depth = 5;
            var datos = cg.AddComponent<UniversalAdditionalCameraData>();
            datos.renderPostProcessing = true;
            datos.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            datos.renderShadows = false;

            // iluminación de estudio: clave cálida, relleno frío y contraluz
            Luz("Clave", LightType.Spot, new Vector3(-2.4f, 3.0f, -3.6f), new Color(1f, 0.88f, 0.72f), 34f, 12f, 42f);
            Luz("Relleno", LightType.Point, new Vector3(3.2f, 0.6f, -2.8f), new Color(0.78f, 0.84f, 1f), 5f, 10f, 0f);
            Luz("Contraluz", LightType.Spot, new Vector3(1.6f, 2.8f, 3.4f), new Color(1f, 0.80f, 0.58f), 26f, 12f, 40f);
            escenario.SetActive(false);
        }

        void Luz(string nombre, LightType tipo, Vector3 pos, Color color, float intensidad, float alcance, float angulo)
        {
            var l = new GameObject(nombre).AddComponent<Light>();
            l.transform.SetParent(escenario.transform, false);
            l.transform.localPosition = pos;
            l.transform.rotation = Quaternion.LookRotation(-pos);
            l.type = tipo; l.color = color; l.intensity = intensidad; l.range = alcance;
            if (tipo == LightType.Spot) { l.spotAngle = angulo; l.innerSpotAngle = angulo * 0.5f; }
            l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------ utilidades de interfaz
        static RectTransform Rect(string n, Transform padre, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 tam)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = tam;
            return rt;
        }

        static void Estirar(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Image Img(string n, Transform padre, Sprite s, Color c)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var img = go.GetComponent<Image>();
            img.sprite = s; img.color = c; img.raycastTarget = false;
            return img;
        }

        static Text Txt(Transform padre, string n, Font f, int tam, Color c, TextAnchor al)
        {
            var go = new GameObject(n, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(padre, false);
            var t = go.GetComponent<Text>();
            t.font = f; t.fontSize = tam; t.color = c; t.alignment = al;
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static Bounds Limites(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        // ------------------------------------------------------------------ texturas generadas
        static Sprite CrearCirculo(int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            float r = n * 0.5f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r));
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - 1f - d));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), Centro, 100);
        }

        static Sprite CrearRedondeado(int n, int radio)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float cx = Mathf.Clamp(x + 0.5f, radio, n - radio), cy = Mathf.Clamp(y + 0.5f, radio, n - radio);
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                    px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(radio - d));
                }
            tex.SetPixels32(px); tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, n, n), Centro, 100, 0, SpriteMeshType.FullRect,
                                 new Vector4(radio + 1, radio + 1, radio + 1, radio + 1));
        }

        /// Pergamino: fibras y manchas con ruido, bordes irregulares tostados y doble filete de tinta.
        static Sprite CrearPergamino(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            Color claro = new Color(0.965f, 0.915f, 0.79f), oscuro = new Color(0.85f, 0.75f, 0.56f);
            Color tostado = new Color(0.46f, 0.30f, 0.15f), tinta = new Color(0.50f, 0.21f, 0.10f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float fx = x / (float)h * 4f, fy = y / (float)h * 4f;
                    float n = Fbm(fx + 11.3f, fy + 5.7f, 4);
                    float fibra = Mathf.PerlinNoise(x * 0.35f + 50f, y * 0.05f + 20f);
                    float mancha = Suave(0.55f, 0.78f, Fbm(fx * 0.6f + 31f, fy * 0.6f + 17f, 3));
                    Color c = Color.Lerp(claro, oscuro, Mathf.Clamp01(n * 0.85f + (fibra - 0.5f) * 0.14f));
                    c = Color.Lerp(c, oscuro * 0.9f, mancha * 0.35f);

                    float borde = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y)) / (float)h;
                    float bd = borde + (Fbm(fx * 3f + 7f, fy * 3f + 3f, 3) - 0.5f) * 0.035f;
                    float quem = 1f - Suave(0f, 0.1f, bd);
                    c = Color.Lerp(c, tostado, quem * quem * 0.8f);
                    float alfa = Suave(0.003f, 0.011f, bd);

                    float marco = Mathf.Max(Linea(borde, 0.052f, 0.0017f), Linea(borde, 0.063f, 0.0010f));
                    c = Color.Lerp(c, tinta, marco * (0.6f + 0.25f * n));
                    px[y * w + x] = new Color(c.r, c.g, c.b, alfa);
                }
            tex.SetPixels32(px); tex.Apply(true);
            return Sprite.Create(tex, new Rect(0, 0, w, h), Centro, 100);
        }

        // smoothstep de GLSL (Mathf.SmoothStep interpola otra cosa)
        static float Suave(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        static float Linea(float d, float centro, float medio) =>
            1f - Suave(medio * 0.5f, medio * 1.5f, Mathf.Abs(d - centro));

        static float Fbm(float x, float y, int octavas)
        {
            float s = 0f, a = 0.5f, f = 1f, norma = 0f;
            for (int i = 0; i < octavas; i++)
            {
                s += a * Mathf.PerlinNoise(x * f, y * f);
                norma += a; a *= 0.5f; f *= 2.03f;
            }
            return s / norma;
        }
    }
}
