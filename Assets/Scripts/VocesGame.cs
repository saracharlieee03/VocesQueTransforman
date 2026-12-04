// ─────────────────────────────────────────────────────────────
// VocesGame.cs  —  Voces que Transforman (prototipo 3D)
//
// Script principal. Agrégalo a un objeto vacío de la escena y
// presiona Play. Controla:
//   Pantalla de título → Niveles → Presentación del caso →
//   Diálogos y decisiones → Plan de intervención →
//   Resultado del nivel → Informe final
// ─────────────────────────────────────────────────────────────
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class VocesGame : MonoBehaviour
{
    [Header("Créditos")]
    public string autora = "Sara Vanessa Barrera Taborda";

    [Header("Ajuste de personajes de Mixamo (si se ven flotando o hundidos)")]
    public float ajusteAltura = 0f;
    public float ajusteAtras = 0.05f;
    public float estaturaAdulto = 1.72f;

    private const string Version = "Prototipo v0.5";

    private static readonly string[] Competencias =
    {
        "Identificación de necesidades",
        "Reconocimiento de riesgos",
        "Escucha y comunicación",
        "Consideraciones éticas",
        "Respeto por la autonomía",
        "Coordinación institucional",
        "Calidad del plan de intervención",
        "Seguimiento y evaluación",
    };

    private static readonly string[] NombreDificultad = { "", "Introductorio", "Básico", "Intermedio", "Avanzado", "Experto" };
    private static readonly string[] DescripcionDificultad =
    {
        "",
        "Tienes una pista en cada decisión y ves la retroalimentación apenas eliges.",
        "Tienes pistas y retroalimentación inmediata. La situación involucra a más personas y a varias instituciones.",
        "Ya no hay pistas. Ves la retroalimentación después de cada decisión, pero las opciones se parecen más entre sí.",
        "Sin pistas. Durante el caso solo ves las consecuencias; los criterios profesionales aparecen al final.",
        "Sin pistas y sin retroalimentación durante el caso. Todas las opciones parecen razonables: tendrás que pensar a la vez en riesgos, ética y coordinación.",
    };

    // ── Datos ───────────────────────────────────────────────
    private CaseInfo[] niveles;            // casos ordenados del más fácil al más difícil
    private CaseInfo caso;
    private int paso, linea;
    private Linea[] lineasActuales;        // líneas que se están mostrando (diálogo o respuesta)
    private string[] clavesActuales;       // nombre del audio de cada línea
    private Action alTerminarLineas;
    private readonly List<int> elecciones = new List<int>();
    private readonly List<int> pasosDecision = new List<int>();      // paso de cada decisión tomada (según el camino)
    private readonly HashSet<string> gruposUsados = new HashSet<string>();
    private Action accionContinuar;        // tecla Espacio / Enter
    private Action[] accionesOpciones;     // teclas 1, 2, 3
    private readonly List<string> argumentos = new List<string>();
    private readonly List<int> planElegido = new List<int>();

    // ── Escena ──────────────────────────────────────────────
    private readonly RoomBuilder sala = new RoomBuilder();
    private AudioManager sonido;
    private Camera camara;
    private Vector3 camPos, camBaseMenu;
    private Quaternion camRot;
    private bool enMenu;
    private Transform focoQueHabla;
    private string idQueHabla;

    // ── Interfaz ────────────────────────────────────────────
    private Transform capa, capaBarra, capaEncima;
    private Image telon;
    private bool enTransicion;
    private Text textoDialogo;
    private string textoCompleto;
    private bool escribiendo;
    private Coroutine rutinaEscritura;

    private bool Pistas { get { return caso.nivel <= 2; } }
    private bool RetroInmediata { get { return caso.nivel <= 3; } }

    // ═════════════════════════════════════════════════════════
    // INICIO
    // ═════════════════════════════════════════════════════════
    private void Start()
    {
        Application.targetFrameRate = 60;
        sala.ajusteAltura = ajusteAltura;
        sala.ajusteAtras = ajusteAtras;
        sala.alturaAdulto = estaturaAdulto;

        PrepararCamaraYLuz();
        PrepararInterfaz();
        sonido = gameObject.AddComponent<AudioManager>();
        sonido.Iniciar();
        UIFactory.AlHacerClic = sonido.Clic;

        var archivo = Resources.Load<TextAsset>("casos");
        if (archivo == null) { Error("No encontré el archivo casos.json.\nDebe estar en Assets/Resources/casos.json"); return; }
        var datos = JsonUtility.FromJson<CaseCollection>(archivo.text);
        if (datos == null || datos.casos == null || datos.casos.Length == 0) { Error("El archivo casos.json tiene un error de formato.\nRevisa comas y comillas."); return; }

        niveles = datos.casos;
        Array.Sort(niveles, (a, b) => a.nivel.CompareTo(b.nivel));
        MostrarTitulo();
    }

    private void PrepararCamaraYLuz()
    {
        camara = Camera.main;
        if (camara == null)
        {
            var go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            camara = go.AddComponent<Camera>();
        }
        camara.fieldOfView = 45f;
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = UIFactory.Fondo;

        if (FindAnyObjectByType<Light>() == null)
        {
            var sol = new GameObject("Luz principal").AddComponent<Light>();
            sol.type = LightType.Directional;
            sol.intensity = 1.0f;
            sol.transform.rotation = Quaternion.Euler(50, -30, 0);
        }
        var lampara = new GameObject("Lampara").AddComponent<Light>();
        lampara.type = LightType.Point;
        lampara.range = 9f;
        lampara.intensity = 1.3f;
        lampara.color = UIFactory.Hex("#FFE9C7");
        lampara.transform.position = new Vector3(0, 2.9f, 0.5f);

        PlanoAbierto();
        camara.transform.SetPositionAndRotation(camPos, camRot);
    }

    private void PrepararInterfaz()
    {
        if (FindAnyObjectByType<EventSystem>() == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        var canvasGO = new GameObject("Interfaz");
        var canvas = canvasGO.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = canvasGO.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1600, 900);   // más pequeño = letras más grandes
        escalador.matchWidthOrHeight = 0.5f;
        canvasGO.AddComponent<GraphicRaycaster>();

        capa = UIFactory.Panel(canvasGO.transform, UIFactory.Transparente, 0, 0, 1, 1, "Pantalla");
        capaBarra = UIFactory.Panel(canvasGO.transform, UIFactory.Transparente, 0, 0, 1, 1, "Barra");
        capaEncima = UIFactory.Panel(canvasGO.transform, UIFactory.Transparente, 0, 0, 1, 1, "Encima");
        var t = UIFactory.Panel(canvasGO.transform, Color.black, 0, 0, 1, 1, "Telon");
        telon = t.GetComponent<Image>();
        telon.color = new Color(0, 0, 0, 1);   // empieza en negro y se aclara
        StartCoroutine(Aclarar());
    }

    // ═════════════════════════════════════════════════════════
    // CÁMARA Y ANIMACIÓN
    // ═════════════════════════════════════════════════════════
    private void Update()
    {
        if (camara == null) return;

        Vector3 destino = camPos;
        if (enMenu)   // movimiento lento de cámara en el menú
        {
            float t = Time.time;
            destino = camBaseMenu + new Vector3(Mathf.Sin(t * 0.11f) * 0.7f, Mathf.Sin(t * 0.07f) * 0.12f, Mathf.Sin(t * 0.05f) * 0.3f);
            camRot = Quaternion.LookRotation(new Vector3(0.3f, 1.2f, 1.5f) - destino);
        }
        float v = 1f - Mathf.Exp(-2.5f * Time.deltaTime);
        camara.transform.position = Vector3.Lerp(camara.transform.position, destino, v);
        camara.transform.rotation = Quaternion.Slerp(camara.transform.rotation, camRot, v);

        AtajosDeTeclado();

        bool habla = escribiendo || (sonido != null && sonido.Hablando);
        sala.Hablar(idQueHabla, habla);   // boca, cabeza y manos se mueven (FiguraAnimada / ModeloAnimado)
    }

    // ── Atajos: Espacio/Enter para continuar, 1-2-3 para elegir ──
    private void AtajosDeTeclado()
    {
        var es = EventSystem.current;
        if (es != null && es.currentSelectedGameObject != null)
        {
            var campo = es.currentSelectedGameObject.GetComponent<InputField>();
            if (campo != null && campo.isFocused) return;          // está escribiendo: no usar atajos
            es.SetSelectedGameObject(null);                         // evita que un botón se active dos veces
        }
        if (enTransicion || capaEncima.childCount > 0) return;    // hay una ventana abierta
        int tecla = LeerTecla();
        if (tecla == 0 && accionContinuar != null) accionContinuar();
        else if (tecla > 0 && accionesOpciones != null && tecla <= accionesOpciones.Length) accionesOpciones[tecla - 1]();
    }

    private static int LeerTecla()
    {
#if ENABLE_INPUT_SYSTEM
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb == null) return -1;
        if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) return 0;
        if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) return 1;
        if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) return 2;
        if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) return 3;
#else
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) return 0;
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) return 1;
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) return 2;
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) return 3;
#endif
        return -1;
    }

    private void Mirar(Vector3 desde, Vector3 hacia)
    {
        camPos = desde;
        camRot = Quaternion.LookRotation(hacia - desde);
    }

    private void PlanoAbierto()
    {
        CambiarFoco(null);
        Mirar(new Vector3(0, 2.5f, -4.8f), new Vector3(0, 1.1f, 1.2f));
    }

    private void PlanoPersonaje(string id)
    {
        Transform cabeza;
        if (id != null && sala.cabezas.TryGetValue(id, out cabeza))
        {
            CambiarFoco(cabeza);
            var c = cabeza.position;
            Mirar(new Vector3(c.x * 0.35f + 0.6f, 1.7f, -2.8f), c + new Vector3(0, -0.08f, 0));
        }
        else PlanoAbierto();
    }

    private void PlanoJugador()
    {
        CambiarFoco(null);
        if (sala.cabezaJugador != null) Mirar(new Vector3(1.1f, 1.7f, 0.7f), sala.cabezaJugador.position);
    }

    private void CambiarFoco(Transform nuevo)
    {
        focoQueHabla = nuevo;
    }

    // ═════════════════════════════════════════════════════════
    // TRANSICIONES
    // ═════════════════════════════════════════════════════════
    private void Ir(Action pantalla)
    {
        if (enTransicion) return;
        StartCoroutine(Transicion(pantalla));
    }

    private IEnumerator Transicion(Action pantalla)
    {
        enTransicion = true;
        telon.raycastTarget = true;
        for (float a = 0; a < 1f; a += Time.unscaledDeltaTime / 0.3f) { telon.color = new Color(0, 0, 0, a); yield return null; }
        telon.color = Color.black;
        pantalla();
        // salto de cámara durante el negro
        camara.transform.SetPositionAndRotation(enMenu ? camBaseMenu : camPos, camRot);
        yield return null;
        yield return Aclarar();
        enTransicion = false;
    }

    private IEnumerator Aclarar()
    {
        for (float a = 1f; a > 0f; a -= Time.unscaledDeltaTime / 0.45f) { telon.color = new Color(0, 0, 0, a); yield return null; }
        telon.color = new Color(0, 0, 0, 0);
        telon.raycastTarget = false;
    }

    private void LimpiarTodo()
    {
        if (rutinaEscritura != null) StopCoroutine(rutinaEscritura);
        escribiendo = false;
        idQueHabla = null;
        accionContinuar = null;
        accionesOpciones = null;
        UIFactory.Limpiar(capa);
        UIFactory.Limpiar(capaBarra);
        UIFactory.Limpiar(capaEncima);
    }

    // ═════════════════════════════════════════════════════════
    // PANTALLA DE TÍTULO
    // ═════════════════════════════════════════════════════════
    private void ConstruirLaboratorio()
    {
        var laboratorio = new CaseInfo
        {
            id = "laboratorio",
            lugar = "Laboratorio de Simulación · Trabajo Social",
            colorPared = "#D9DFE3",
            objetos = new[] { "pizarra", "carteles" },
            personajes = new Personaje[0]
        };
        sala.Construir(laboratorio, Progreso.Nombre);
        enMenu = true;
        camBaseMenu = new Vector3(-1.4f, 2.1f, -4.6f);
    }

    private void MostrarTitulo()
    {
        LimpiarTodo();
        sonido.Callar();
        sonido.MusicaMenu();
        ConstruirLaboratorio();

        UIFactory.DegradadoIzquierda(capa, 0.65f, 0.97f);
        UIFactory.DegradadoAbajo(capa, 0.3f, 0.8f);

        UIFactory.Texto(capa, "UN JUEGO DE SIMULACIÓN PARA TRABAJO SOCIAL", 18, UIFactory.Acento, 0.06f, 0.79f, 0.6f, 0.83f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(capa, "VOCES QUE\nTRANSFORMAN", 96, UIFactory.TextoClaro, 0.06f, 0.55f, 0.62f, 0.79f, TextAnchor.LowerLeft, FontStyle.Bold, true);
        UIFactory.Linea(capa, UIFactory.Acento, 0.06f, 0.525f, 0.14f, 0.528f);

        var opciones = new List<KeyValuePair<string, Action>>();
        if (AlgunCompletado() || !string.IsNullOrEmpty(Progreso.Nombre))
            opciones.Add(new KeyValuePair<string, Action>("Continuar", ContinuarJuego));
        opciones.Add(new KeyValuePair<string, Action>("Niveles", () => ConNombre(() => Ir(MostrarNiveles))));
        opciones.Add(new KeyValuePair<string, Action>("Mi progreso", () => Ir(MostrarInforme)));
        opciones.Add(new KeyValuePair<string, Action>("Cómo jugar", MostrarAyuda));
        opciones.Add(new KeyValuePair<string, Action>("Opciones", () => MostrarOpciones(() => UIFactory.Limpiar(capaEncima))));
        opciones.Add(new KeyValuePair<string, Action>("Créditos", MostrarCreditos));
        opciones.Add(new KeyValuePair<string, Action>("Salir", Salir));

        for (int i = 0; i < opciones.Count; i++)
        {
            float y1 = 0.47f - i * 0.058f;
            UIFactory.Enlace(capa, opciones[i].Key, 0.06f, y1 - 0.05f, 0.32f, y1, opciones[i].Value, 34);
        }

        UIFactory.Texto(capa, Version + "  ·  Proyecto académico  ·  Casos ficticios", 18, UIFactory.TextoSuave, 0.06f, 0.025f, 0.6f, 0.06f, TextAnchor.MiddleLeft);
        if (!string.IsNullOrEmpty(Progreso.Nombre))
            UIFactory.Texto(capa, "Jugador: " + Progreso.Nombre, 18, UIFactory.TextoSuave, 0.6f, 0.025f, 0.96f, 0.06f, TextAnchor.MiddleRight);
    }

    private bool AlgunCompletado()
    {
        foreach (var c in niveles) if (Progreso.Completado(c.id)) return true;
        return false;
    }

    private bool TodosCompletados()
    {
        foreach (var c in niveles) if (!Progreso.Completado(c.id)) return false;
        return true;
    }

    private bool Desbloqueado(int i)
    {
        return i == 0 || Progreso.TodoDesbloqueado || Progreso.Completado(niveles[i - 1].id);
    }

    private void ContinuarJuego()
    {
        ConNombre(() =>
        {
            for (int i = 0; i < niveles.Length; i++)
                if (!Progreso.Completado(niveles[i].id) && Desbloqueado(i)) { int k = i; Ir(() => MostrarPresentacion(k)); return; }
            Ir(MostrarNiveles);
        });
    }

    // Pide el nombre la primera vez
    private void ConNombre(Action luego)
    {
        if (!string.IsNullOrEmpty(Progreso.Nombre)) { luego(); return; }
        UIFactory.Limpiar(capaEncima);
        var fondo = UIFactory.Panel(capaEncima, new Color(0, 0, 0, 0.7f), 0, 0, 1, 1);
        var p = UIFactory.Panel(fondo, UIFactory.PanelOscuro, 0.32f, 0.35f, 0.68f, 0.65f);
        UIFactory.Linea(p, UIFactory.Acento, 0, 0.985f, 1, 1);
        UIFactory.Texto(p, "Antes de empezar", 18, UIFactory.Acento, 0.08f, 0.78f, 0.92f, 0.9f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(p, "¿Cómo te llamas?", 36, UIFactory.TextoClaro, 0.08f, 0.6f, 0.92f, 0.78f, TextAnchor.MiddleLeft, FontStyle.Bold, true);
        var campo = UIFactory.Campo(p, "Escribe tu nombre", 0.08f, 0.36f, 0.92f, 0.54f, false);
        UIFactory.BotonPrincipal(p, "Continuar", 0.58f, 0.08f, 0.92f, 0.26f, () =>
        {
            string n = campo.text.Trim();
            Progreso.Nombre = string.IsNullOrEmpty(n) ? "Estudiante" : n;
            PlayerPrefs.Save();
            UIFactory.Limpiar(capaEncima);
            luego();
        });
    }

    private void MostrarAyuda()
    {
        Ventana("Cómo jugar",
            "<b>1.</b> Elige un nivel. Los niveles van del caso más sencillo al más complejo; al terminar uno se desbloquea el siguiente.\n\n" +
            "<b>2.</b> En la sala de atención, haz clic en <b>Continuar</b> para avanzar en la conversación. Abre el <b>Expediente</b> cuando lo necesites.\n\n" +
            "<b>3.</b> En cada decisión elige una de tres opciones. No hay trampas: piensa qué haría un profesional responsable.\n\n" +
            "<b>4.</b> Al final del caso arma tu plan de intervención y revisa la retroalimentación.\n\n" +
            "<b>5.</b> Cuando completes los cinco niveles verás tu informe final con tus competencias.",
            null, null);
    }

    private void MostrarCreditos()
    {
        Ventana("Créditos",
            "<b>Diseño, guion y desarrollo</b>\n" + autora + "\n\n" +
            "<b>Casos</b>\nBasados en los casos ficticios del curso de Trabajo Social.\n\n" +
            "<b>Motor</b>\nUnity\n\n" +
            "<b>Personajes y animaciones</b>\nMixamo (Adobe), cuando se incluyen en el proyecto.\n\n" +
            "Proyecto académico · " + DateTime.Now.Year,
            null, null);
    }

    private void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ═════════════════════════════════════════════════════════
    // SELECCIÓN DE NIVEL
    // ═════════════════════════════════════════════════════════
    private void MostrarNiveles()
    {
        LimpiarTodo();
        sonido.MusicaMenu();
        if (!enMenu) ConstruirLaboratorio();

        UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.Fondo, 0.82f), 0, 0, 1, 1);
        UIFactory.Texto(capa, "ELIGE UN NIVEL", 18, UIFactory.Acento, 0.05f, 0.88f, 0.6f, 0.92f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(capa, "Cinco casos, cinco niveles", 56, UIFactory.TextoClaro, 0.05f, 0.79f, 0.8f, 0.88f, TextAnchor.MiddleLeft, FontStyle.Bold, true);
        UIFactory.Texto(capa, "Van del caso más sencillo al más complejo. Completa un nivel para desbloquear el siguiente.", 22, UIFactory.TextoSuave, 0.05f, 0.74f, 0.9f, 0.79f, TextAnchor.MiddleLeft);

        float ancho = (0.9f - 4 * 0.015f) / 5f;
        for (int i = 0; i < niveles.Length && i < 5; i++)
        {
            int k = i;
            var c = niveles[i];
            bool abierto = Desbloqueado(i);
            bool hecho = Progreso.Completado(c.id);
            float x0 = 0.05f + i * (ancho + 0.015f);

            var b = UIFactory.Boton(capa, "", x0, 0.2f, x0 + ancho, 0.7f, () => Ir(() => MostrarPresentacion(k)),
                                    UIFactory.PanelOscuro, UIFactory.TextoClaro);
            b.interactable = abierto;
            var t = b.transform;
            UIFactory.Linea(t, abierto ? UIFactory.Acento : UIFactory.Borde, 0, 0.99f, 1, 1);
            Color tinta = abierto ? UIFactory.TextoClaro : UIFactory.TextoSuave;

            UIFactory.Texto(t, "NIVEL " + c.nivel, 18, abierto ? UIFactory.Acento : UIFactory.TextoSuave, 0.09f, 0.88f, 0.91f, 0.95f, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIFactory.Texto(t, NombreDificultad[Mathf.Clamp(c.nivel, 1, 5)], 17, UIFactory.TextoSuave, 0.09f, 0.83f, 0.91f, 0.88f, TextAnchor.MiddleLeft);
            UIFactory.Texto(t, c.titulo, 32, tinta, 0.09f, 0.6f, 0.91f, 0.82f, TextAnchor.UpperLeft, FontStyle.Bold, true);
            UIFactory.Texto(t, c.area, 18, UIFactory.TextoSuave, 0.09f, 0.43f, 0.91f, 0.6f, TextAnchor.UpperLeft);

            for (int d = 0; d < 5; d++)
            {
                float dx = 0.09f + d * 0.11f;
                UIFactory.Panel(t, d < c.nivel ? (abierto ? UIFactory.Acento : UIFactory.TextoSuave) : UIFactory.PanelResalte,
                                dx, 0.36f, dx + 0.085f, 0.375f).GetComponent<Image>().raycastTarget = false;
            }

            string estado;
            if (!abierto) estado = "<b>Bloqueado</b>\nCompleta el nivel anterior";
            else if (hecho)
            {
                var r = Progreso.Cargar(c.id);
                estado = "<b>Completado</b>\nMejor resultado: " + Progreso.Mejor(c.id) + " %" + (r != null ? "\n" + r.cierre : "");
            }
            else estado = "<b>Disponible</b>\nHaz clic para comenzar";
            UIFactory.Texto(t, estado, 18, hecho ? UIFactory.Bien : tinta, 0.09f, 0.05f, 0.91f, 0.3f, TextAnchor.LowerLeft);
        }

        UIFactory.Enlace(capa, "Volver", 0.05f, 0.06f, 0.2f, 0.12f, () => Ir(MostrarTitulo), 28);
        if (AlgunCompletado())
            UIFactory.Enlace(capa, TodosCompletados() ? "Ver informe final" : "Ver mi progreso", 0.6f, 0.06f, 0.95f, 0.12f,
                             () => Ir(MostrarInforme), 28, TextAnchor.MiddleRight);
    }

    // ═════════════════════════════════════════════════════════
    // PRESENTACIÓN DEL CASO
    // ═════════════════════════════════════════════════════════
    private void MostrarPresentacion(int i)
    {
        LimpiarTodo();
        caso = niveles[i];
        enMenu = false;
        sala.Construir(caso, Progreso.Nombre);
        Mirar(new Vector3(1.8f, 2.2f, -4.4f), new Vector3(0.8f, 1.1f, 1.3f));
        sonido.AmbienteCaso(caso.id);

        UIFactory.PanelLateral(capa, 0.6f);
        float x0 = 0.05f, x1 = 0.56f;
        UIFactory.Texto(capa, "NIVEL " + caso.nivel + "  ·  " + NombreDificultad[Mathf.Clamp(caso.nivel, 1, 5)].ToUpper(), 20, UIFactory.Acento,
                        x0, 0.89f, x1, 0.93f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(capa, caso.titulo, 60, UIFactory.TextoClaro, x0, 0.8f, x1, 0.89f, TextAnchor.MiddleLeft, FontStyle.Bold, true);
        UIFactory.Texto(capa, caso.lugar, 22, UIFactory.TextoSuave, x0, 0.76f, x1, 0.8f, TextAnchor.MiddleLeft);
        UIFactory.Texto(capa, caso.introduccion, 26, UIFactory.TextoClaro, x0, 0.645f, x1, 0.75f, TextAnchor.UpperLeft);

        float y = 0.63f;
        if (caso.claves != null && caso.claves.Length > 0)
        {
            UIFactory.Texto(capa, "CLAVES DEL CASO", 20, UIFactory.Acento, x0, y - 0.04f, x1, y, TextAnchor.MiddleLeft, FontStyle.Bold);
            y -= 0.045f;
            foreach (var c in caso.claves)
            {
                UIFactory.Texto(capa, "•   " + c, 23, UIFactory.TextoClaro, x0, y - 0.05f, x1, y, TextAnchor.MiddleLeft);
                y -= 0.05f;
            }
            y -= 0.015f;
        }
        if (!string.IsNullOrEmpty(caso.objetivo))
        {
            UIFactory.Texto(capa, "TU OBJETIVO", 20, UIFactory.Acento, x0, y - 0.04f, x1, y, TextAnchor.MiddleLeft, FontStyle.Bold);
            y -= 0.04f;
            UIFactory.Texto(capa, caso.objetivo, 25, UIFactory.TextoClaro, x0, y - 0.055f, x1, y, TextAnchor.MiddleLeft, FontStyle.Bold);
            y -= 0.065f;
        }
        UIFactory.Texto(capa, DescripcionDificultad[Mathf.Clamp(caso.nivel, 1, 5)], 20, UIFactory.TextoSuave, x0, y - 0.055f, x1, y, TextAnchor.UpperLeft, FontStyle.Italic);
        y -= 0.065f;

        if (!string.IsNullOrEmpty(caso.aviso))
        {
            var p = UIFactory.Panel(capa, UIFactory.PanelMedio, x0, Mathf.Max(0.11f, y - 0.075f), x1, Mathf.Max(0.185f, y));
            UIFactory.Linea(p, UIFactory.Alerta, 0, 0, 0.008f, 1);
            UIFactory.Texto(p, "<b>Aviso.</b> " + caso.aviso, 19, UIFactory.TextoClaro, 0.04f, 0.06f, 0.97f, 0.94f, TextAnchor.MiddleLeft);
        }
        UIFactory.BotonPrincipal(capa, "Comenzar", x0, 0.025f, 0.2f, 0.09f, () => Ir(IniciarCaso));
        UIFactory.Enlace(capa, "Volver", 0.23f, 0.025f, 0.36f, 0.09f, () => Ir(MostrarNiveles), 28);
    }

    // ═════════════════════════════════════════════════════════
    // DURANTE EL CASO
    // ═════════════════════════════════════════════════════════
    private void IniciarCaso()
    {
        LimpiarTodo();
        enMenu = false;
        elecciones.Clear();
        pasosDecision.Clear();
        gruposUsados.Clear();
        argumentos.Clear();
        planElegido.Clear();
        paso = 0;
        sala.Construir(caso, Progreso.Nombre);
        PlanoAbierto();
        sonido.AmbienteCaso(caso.id);
        MostrarPaso();
    }

    private int TotalDecisiones(CaseInfo c)
    {
        if (c.numeroDecisiones > 0) return c.numeroDecisiones;
        int n = 0;
        foreach (var p in c.pasos) if (p.tipo == "decision") n++;
        return n;
    }

    private void DibujarBarra()
    {
        UIFactory.Limpiar(capaBarra);
        var barra = UIFactory.Panel(capaBarra, UIFactory.ConAlfa(UIFactory.Fondo, 0.85f), 0, 0.945f, 1, 1);
        UIFactory.Texto(barra, "<b>NIVEL " + caso.nivel + "</b>   " + caso.titulo + "   ·   " + caso.lugar, 20, UIFactory.TextoClaro,
                        0.02f, 0, 0.55f, 1, TextAnchor.MiddleLeft);
        int total = TotalDecisiones(caso);
        for (int i = 0; i < total; i++)
        {
            float x = 0.585f + i * 0.03f;
            UIFactory.Panel(barra, i < elecciones.Count ? UIFactory.Acento : UIFactory.PanelResalte, x, 0.4f, x + 0.022f, 0.6f);
        }
        UIFactory.Enlace(barra, "Expediente", 0.74f, 0, 0.86f, 1, () => AbrirExpediente(0), 22, TextAnchor.MiddleCenter);
        UIFactory.Enlace(barra, "Pausa", 0.87f, 0, 0.98f, 1, MostrarPausa, 22, TextAnchor.MiddleCenter);
    }

    private Personaje BuscarPersonaje(string id)
    {
        foreach (var p in caso.personajes) if (p.id == id) return p;
        return null;
    }

    private string NombreDe(string id)
    {
        if (id == "jugador") return Progreso.Nombre + "  ·  profesional en formación";
        if (id == "narrador") return "";
        var p = BuscarPersonaje(id);
        return p != null ? p.nombre : id;
    }

    private void MostrarPaso()
    {
        DibujarBarra();
        // Salta los pasos que no corresponden al camino que tomaste
        while (paso < caso.pasos.Length)
        {
            var q = caso.pasos[paso];
            bool grupoUsado = !string.IsNullOrEmpty(q.grupo) && gruposUsados.Contains(q.grupo);
            if (!grupoUsado && Cumple(q.condicion)) break;
            paso++;
        }
        if (paso >= caso.pasos.Length) { sonido.Callar(); MostrarPlan(); return; }
        var p = caso.pasos[paso];
        if (p.tipo == "decision")
        {
            if (!string.IsNullOrEmpty(p.grupo)) gruposUsados.Add(p.grupo);
            MostrarDecision(p);
            return;
        }

        // Solo se muestran las líneas cuya condición se cumple según tus decisiones anteriores
        var ls = new List<Linea>();
        var ks = new List<string>();
        if (p.lineas != null)
            for (int i = 0; i < p.lineas.Length; i++)
                if (Cumple(p.lineas[i].condicion)) { ls.Add(p.lineas[i]); ks.Add(paso + "_" + i); }
        IniciarLineas(ls.ToArray(), ks.ToArray(), () => { paso++; MostrarPaso(); });
    }

    private void IniciarLineas(Linea[] ls, string[] ks, Action alTerminar)
    {
        lineasActuales = ls;
        clavesActuales = ks;
        alTerminarLineas = alTerminar;
        linea = 0;
        MostrarLinea();
    }

    // Confianza: promedio de pertinencia de las decisiones tomadas hasta ahora
    private float Confianza()
    {
        float suma = 0f;
        int n = 0;
        for (int i = 0; i < elecciones.Count && i < pasosDecision.Count; i++)
        {
            var d = caso.pasos[pasosDecision[i]];
            suma += (float)d.opciones[elecciones[i]].puntos / Maximo(d);
            n++;
        }
        return n > 0 ? suma / n : 1f;
    }

    // Nivel de la última decisión: "Alta", "Media" o "Baja"
    private string UltimaPertinencia()
    {
        if (elecciones.Count == 0) return "";
        var d = caso.pasos[pasosDecision[pasosDecision.Count - 1]];
        return Pertinencia(d.opciones[elecciones[elecciones.Count - 1]].puntos, Maximo(d));
    }

    private bool Cumple(string condicion)
    {
        if (string.IsNullOrEmpty(condicion)) return true;
        if (condicion == "confianza_alta") return Confianza() >= 0.7f;
        if (condicion == "confianza_baja") return Confianza() < 0.7f;
        string u = UltimaPertinencia();
        if (u == "") return true;
        switch (condicion)
        {
            case "prev_alta": return u == "Alta";
            case "prev_media": return u == "Media";
            case "prev_baja": return u == "Baja";
            case "prev_no_alta": return u != "Alta";
            case "prev_no_baja": return u != "Baja";
        }
        return true;
    }

    // ── Diálogos ────────────────────────────────────────────
    private void MostrarLinea()
    {
        if (lineasActuales == null || linea >= lineasActuales.Length)
        {
            var fin = alTerminarLineas;
            alTerminarLineas = null;
            if (fin != null) fin();
            return;
        }
        var l = lineasActuales[linea];
        bool narra = l.quien == "narrador";
        bool esJugador = l.quien == "jugador";

        if (narra) PlanoAbierto();
        else if (esJugador) PlanoJugador();
        else PlanoPersonaje(l.quien);

        idQueHabla = narra ? null : (esJugador ? "jugador" : l.quien);
        if (idQueHabla != null && !esJugador) sonido.Decir(caso.id, clavesActuales[linea], BuscarPersonaje(l.quien), l.texto);
        else sonido.Callar();

        UIFactory.Limpiar(capa);
        UIFactory.DegradadoAbajo(capa, 0.42f, 0.9f);
        var caja = UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.PanelOscuro, 0.9f), 0.12f, 0.04f, 0.88f, 0.27f);
        UIFactory.Linea(caja, narra ? UIFactory.Borde : UIFactory.Acento, 0, 0, 0.004f, 1);
        if (!narra)
            UIFactory.Texto(caja, NombreDe(l.quien).ToUpper(), 22, esJugador ? UIFactory.TextoSuave : UIFactory.Acento,
                            0.035f, 0.78f, 0.8f, 0.95f, TextAnchor.MiddleLeft, FontStyle.Bold);
        textoDialogo = UIFactory.Texto(caja, "", 28, narra ? UIFactory.TextoSuave : UIFactory.TextoClaro,
                                       0.035f, 0.1f, 0.85f, narra ? 0.9f : 0.76f, TextAnchor.UpperLeft, narra ? FontStyle.Italic : FontStyle.Normal);
        textoDialogo.resizeTextForBestFit = false;
        textoDialogo.fontSize = l.texto.Length > 90 ? 30 : 34;

        UIFactory.Enlace(caja, "Continuar", 0.8f, 0.14f, 0.98f, 0.36f, ContinuarDialogo, 26, TextAnchor.MiddleRight);
        UIFactory.Texto(caja, "Espacio o Enter", 16, UIFactory.TextoSuave, 0.8f, 0.04f, 0.98f, 0.15f, TextAnchor.MiddleRight);
        accionContinuar = ContinuarDialogo;
        accionesOpciones = null;

        if (rutinaEscritura != null) StopCoroutine(rutinaEscritura);
        rutinaEscritura = StartCoroutine(Escribir(l.texto));
    }

    private IEnumerator Escribir(string texto)
    {
        textoCompleto = texto;
        float[] velocidades = { 28f, 50f, 100f, 100000f };
        float cps = velocidades[Progreso.VelocidadTexto];
        escribiendo = true;
        float n = 0;
        while (n < texto.Length)
        {
            n += cps * Time.deltaTime;
            textoDialogo.text = texto.Substring(0, Mathf.Min(texto.Length, (int)n));
            yield return null;
        }
        textoDialogo.text = texto;
        escribiendo = false;
    }

    private void ContinuarDialogo()
    {
        if (escribiendo)   // primer clic: muestra todo el texto
        {
            if (rutinaEscritura != null) StopCoroutine(rutinaEscritura);
            textoDialogo.text = textoCompleto;
            escribiendo = false;
            return;
        }
        linea++;
        MostrarLinea();
    }

    // ── Decisiones ──────────────────────────────────────────
    private void MostrarDecision(Paso p)
    {
        sonido.Callar();
        idQueHabla = null;
        PlanoPersonaje(p.personaje);
        UIFactory.Limpiar(capa);
        int numero = elecciones.Count + 1;

        // Las opciones aparecen en orden aleatorio
        int n = p.opciones.Length;
        var orden = new int[n];
        for (int i = 0; i < n; i++) orden[i] = i;
        var azar = new System.Random();
        for (int i = n - 1; i > 0; i--) { int j = azar.Next(i + 1); int tmp = orden[i]; orden[i] = orden[j]; orden[j] = tmp; }

        UIFactory.DegradadoAbajo(capa, 0.7f, 0.95f);
        var caja = UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.PanelOscuro, 0.94f), 0.1f, 0.04f, 0.9f, 0.6f);
        UIFactory.Linea(caja, UIFactory.Acento, 0, 0.993f, 1, 1);
        UIFactory.Texto(caja, "DECISIÓN " + numero + " DE " + TotalDecisiones(caso) + "   ·   " + p.titulo.ToUpper(), 20, UIFactory.Acento,
                        0.03f, 0.89f, 0.75f, 0.96f, TextAnchor.MiddleLeft, FontStyle.Bold);
        if (Pistas && !string.IsNullOrEmpty(p.pista))
            UIFactory.Enlace(caja, "Ver pista", 0.78f, 0.89f, 0.97f, 0.96f, () => Ventana("Pista", p.pista, null, null), 20, TextAnchor.MiddleRight);
        UIFactory.Texto(caja, p.pregunta, 34, UIFactory.TextoClaro, 0.03f, 0.72f, 0.97f, 0.88f, TextAnchor.MiddleLeft, FontStyle.Bold, true);

        string[] letras = { "1", "2", "3", "4" };
        accionContinuar = null;
        accionesOpciones = new Action[n];
        float alto = 0.66f / n;
        for (int j = 0; j < n; j++)
        {
            int original = orden[j];
            float y1 = 0.7f - j * alto;
            accionesOpciones[j] = () => Elegir(p, original);
            UIFactory.Boton(caja, "<color=#5B9BE6>" + letras[j] + "</color>      " + p.opciones[original].texto,
                            0.03f, y1 - alto + 0.02f, 0.97f, y1, () => Elegir(p, original),
                            UIFactory.PanelMedio, UIFactory.TextoClaro, 27, TextAnchor.MiddleLeft);
        }
    }

    private void Elegir(Paso p, int original)
    {
        sonido.Decision();
        accionesOpciones = null;
        elecciones.Add(original);
        pasosDecision.Add(paso);
        argumentos.Add("");
        DibujarBarra();
        int indice = elecciones.Count - 1;
        var o = p.opciones[original];
        if (o.respuesta != null && o.respuesta.Length > 0)
        {
            var ks = new string[o.respuesta.Length];
            for (int i = 0; i < ks.Length; i++) ks[i] = paso + "_r" + original + "_" + i;
            IniciarLineas(o.respuesta, ks, () => MostrarConsecuencia(p, original, indice));
        }
        else MostrarConsecuencia(p, original, indice);
    }

    private static int Maximo(Paso p)
    {
        int m = 0;
        foreach (var o in p.opciones) m = Mathf.Max(m, o.puntos);
        return m;
    }

    private static int MejorOpcion(Paso p)
    {
        int mejor = 0;
        for (int j = 1; j < p.opciones.Length; j++) if (p.opciones[j].puntos > p.opciones[mejor].puntos) mejor = j;
        return mejor;
    }

    private static string Pertinencia(int puntos, int maximo)
    {
        if (puntos >= maximo) return "Alta";
        if (puntos >= maximo / 3) return "Media";
        return "Baja";
    }

    private static Color ColorPertinencia(int puntos, int maximo)
    {
        if (puntos >= maximo) return UIFactory.Bien;
        if (puntos >= maximo / 3) return UIFactory.Medio;
        return UIFactory.Alerta;
    }

    private void MostrarConsecuencia(Paso p, int elegida, int indice)
    {
        var o = p.opciones[elegida];
        int max = Maximo(p);
        accionContinuar = null;
        accionesOpciones = null;
        PlanoPersonaje(p.personaje);
        UIFactory.Limpiar(capa);
        UIFactory.DegradadoAbajo(capa, 0.7f, 0.95f);
        var caja = UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.PanelOscuro, 0.94f), 0.1f, 0.04f, 0.9f, 0.62f);
        UIFactory.Linea(caja, UIFactory.Acento, 0, 0.993f, 1, 1);
        UIFactory.Texto(caja, "LO QUE PASÓ", 20, UIFactory.Acento, 0.03f, 0.9f, 0.6f, 0.96f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(caja, o.reaccion, 28, UIFactory.TextoClaro, 0.03f, 0.7f, 0.97f, 0.89f, TextAnchor.MiddleLeft, FontStyle.Bold);

        if (RetroInmediata)
        {
            var fb = UIFactory.Panel(caja, UIFactory.PanelMedio, 0.03f, 0.33f, 0.97f, 0.67f);
            UIFactory.Linea(fb, ColorPertinencia(o.puntos, max), 0, 0, 0.006f, 1);
            string texto = "<b>Pertinencia: " + Pertinencia(o.puntos, max) + "</b>   (" + o.puntos + "/" + max + ")\n" + o.explicacion;
            if (o.puntos < max) texto += "\n<b>Opción de mayor pertinencia:</b> " + p.opciones[MejorOpcion(p)].texto;
            UIFactory.Texto(fb, texto, 24, UIFactory.TextoClaro, 0.025f, 0.06f, 0.98f, 0.94f);
        }
        else
        {
            UIFactory.Texto(caja, "En este nivel, el criterio profesional de cada decisión se revela al final del caso. Piensa por qué elegiste esta opción.",
                            23, UIFactory.TextoSuave, 0.03f, 0.5f, 0.97f, 0.66f, TextAnchor.MiddleLeft, FontStyle.Italic);
        }

        var campo = UIFactory.Campo(caja, "Tu argumento profesional (opcional): ¿por qué decidiste así?", 0.03f, 0.05f, 0.72f, 0.29f, true);
        UIFactory.BotonPrincipal(caja, "Continuar", 0.75f, 0.06f, 0.97f, 0.2f, () =>
        {
            argumentos[indice] = campo.text;
            paso++;
            MostrarPaso();
        });
    }

    // ═════════════════════════════════════════════════════════
    // PLAN DE INTERVENCIÓN
    // ═════════════════════════════════════════════════════════
    private void MostrarPlan()
    {
        idQueHabla = null;
        accionContinuar = null;
        accionesOpciones = null;
        PlanoAbierto();
        UIFactory.Limpiar(capa);
        UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.Fondo, 0.55f), 0, 0, 1, 0.945f);
        var caja = UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.PanelOscuro, 0.96f), 0.12f, 0.05f, 0.88f, 0.9f);
        UIFactory.Linea(caja, UIFactory.Acento, 0, 0.995f, 1, 1);
        UIFactory.Texto(caja, "PLAN DE INTERVENCIÓN", 18, UIFactory.Acento, 0.04f, 0.92f, 0.7f, 0.97f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(caja, caso.planPregunta, 32, UIFactory.TextoClaro, 0.04f, 0.82f, 0.96f, 0.92f, TextAnchor.MiddleLeft, FontStyle.Bold, true);
        UIFactory.Texto(caja, "Seleccionadas: " + planElegido.Count + " de " + caso.planMaximo, 20, UIFactory.TextoSuave,
                        0.04f, 0.77f, 0.96f, 0.82f, TextAnchor.MiddleLeft);

        int n = caso.plan.Length;
        float alto = 0.62f / n;
        for (int j = 0; j < n; j++)
        {
            int k = j;
            bool sel = planElegido.Contains(j);
            float y1 = 0.76f - j * alto;
            var b = UIFactory.Boton(caja, caso.plan[j].texto, 0.04f, y1 - alto + 0.012f, 0.96f, y1,
                () => AlternarAccion(k), sel ? UIFactory.PanelResalte : UIFactory.PanelMedio,
                sel ? UIFactory.TextoClaro : UIFactory.TextoSuave, 26, TextAnchor.MiddleLeft);
            if (sel) UIFactory.Linea(b.transform, UIFactory.Acento, 0, 0, 0.006f, 1);
        }
        var confirmar = UIFactory.BotonPrincipal(caja, "Confirmar plan", 0.7f, 0.025f, 0.96f, 0.11f, TerminarCaso);
        confirmar.interactable = planElegido.Count > 0;
    }

    private void AlternarAccion(int j)
    {
        if (planElegido.Contains(j)) planElegido.Remove(j);
        else if (planElegido.Count < caso.planMaximo) planElegido.Add(j);
        MostrarPlan();
    }

    // ═════════════════════════════════════════════════════════
    // RESULTADO DEL NIVEL
    // ═════════════════════════════════════════════════════════
    // Las decisiones que vio el jugador en su camino (si el resultado es antiguo, todas en orden)
    private List<Paso> DecisionesDe(CaseInfo c, Resultado r)
    {
        if (r != null && r.pasos != null && r.pasos.Length > 0)
        {
            var l = new List<Paso>();
            foreach (int i in r.pasos) if (i >= 0 && i < c.pasos.Length) l.Add(c.pasos[i]);
            return l;
        }
        return Decisiones(c);
    }

    private List<Paso> Decisiones(CaseInfo c)
    {
        var l = new List<Paso>();
        foreach (var p in c.pasos) if (p.tipo == "decision") l.Add(p);
        return l;
    }

    private int Calcular(CaseInfo c, Resultado r, out int aciertos, out int errores)
    {
        var decs = DecisionesDe(c, r);
        int puntos = 0, maximo = 0;
        for (int i = 0; i < decs.Count && i < r.elecciones.Length; i++)
        {
            puntos += decs[i].opciones[r.elecciones[i]].puntos;
            maximo += Maximo(decs[i]);
        }
        float dec = maximo > 0 ? (float)puntos / maximo : 0f;
        aciertos = 0; errores = 0;
        int pertinentes = 0;
        foreach (var a in c.plan) if (a.pertinente) pertinentes++;
        foreach (int j in r.plan) { if (c.plan[j].pertinente) aciertos++; else errores++; }
        int esperado = Mathf.Max(1, Mathf.Min(c.planMaximo, pertinentes));
        float plan = Mathf.Clamp01((aciertos - 0.5f * errores) / esperado);
        return Mathf.RoundToInt((0.75f * dec + 0.25f * plan) * 100f);
    }

    private static string TipoCierre(int pct)
    {
        if (pct >= 80) return "Cierre protector";
        if (pct >= 50) return "Cierre parcial";
        return "Cierre con riesgos sin atender";
    }

    private void TerminarCaso()
    {
        var r = new Resultado
        {
            id = caso.id,
            pasos = pasosDecision.ToArray(),
            elecciones = elecciones.ToArray(),
            argumentos = argumentos.ToArray(),
            plan = planElegido.ToArray(),
            fecha = DateTime.Now.ToString("yyyy-MM-dd HH:mm")
        };
        int a, e;
        r.porcentaje = Calcular(caso, r, out a, out e);
        r.cierre = TipoCierre(r.porcentaje);
        Progreso.Guardar(r);
        Ir(() => MostrarResultadoNivel(r));
    }

    private void MostrarResultadoNivel(Resultado r)
    {
        LimpiarTodo();
        sonido.Callar();
        PlanoAbierto();
        int aciertos, errores;
        Calcular(caso, r, out aciertos, out errores);
        string textoCierre = r.porcentaje >= 80 ? caso.cierreProtector : r.porcentaje >= 50 ? caso.cierreParcial : caso.cierreRiesgo;

        UIFactory.PanelLateral(capa, 0.62f);
        UIFactory.Texto(capa, "NIVEL " + caso.nivel + " COMPLETADO  ·  " + caso.titulo.ToUpper(), 18, UIFactory.Acento,
                        0.06f, 0.86f, 0.6f, 0.9f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(capa, r.cierre, 56, UIFactory.TextoClaro, 0.06f, 0.75f, 0.44f, 0.86f, TextAnchor.MiddleLeft, FontStyle.Bold, true);
        UIFactory.Texto(capa, r.porcentaje + "%", 80, ColorPertinencia(r.porcentaje, 80), 0.44f, 0.74f, 0.58f, 0.87f, TextAnchor.MiddleRight, FontStyle.Bold, true);
        UIFactory.Linea(capa, UIFactory.Acento, 0.06f, 0.735f, 0.14f, 0.738f);
        UIFactory.Texto(capa, textoCierre, 26, UIFactory.TextoClaro, 0.06f, 0.56f, 0.58f, 0.71f);

        // Resumen por decisión en este nivel
        var decs = DecisionesDe(caso, r);
        int alta = 0;
        for (int i = 0; i < decs.Count && i < r.elecciones.Length; i++)
            if (decs[i].opciones[r.elecciones[i]].puntos >= Maximo(decs[i])) alta++;
        UIFactory.Texto(capa, "<b>Decisiones de alta pertinencia:</b> " + alta + " de " + decs.Count +
                        "      <b>Plan:</b> " + aciertos + " acciones pertinentes" + (errores > 0 ? ", " + errores + " por revisar" : ""),
                        22, UIFactory.TextoSuave, 0.06f, 0.47f, 0.58f, 0.53f, TextAnchor.MiddleLeft);

        // Tu recorrido: una fila por decisión
        UIFactory.Texto(capa, "TU RECORRIDO", 18, UIFactory.Acento, 0.06f, 0.42f, 0.58f, 0.46f, TextAnchor.MiddleLeft, FontStyle.Bold);
        float y = 0.415f;
        var bien = new List<string>();
        var mejorar = new List<string>();
        for (int i = 0; i < decs.Count && i < r.elecciones.Length; i++)
        {
            var o = decs[i].opciones[r.elecciones[i]];
            int max = Maximo(decs[i]);
            string nivelTexto = o.puntos >= max ? "Bien resuelto" : o.puntos >= max / 3 ? "Regular" : "Para revisar";
            var fila = UIFactory.Panel(capa, UIFactory.PanelMedio, 0.06f, y - 0.052f, 0.58f, y);
            UIFactory.Linea(fila, ColorPertinencia(o.puntos, max), 0, 0, 0.008f, 1);
            UIFactory.Texto(fila, decs[i].titulo, 22, UIFactory.TextoClaro, 0.04f, 0, 0.62f, 1, TextAnchor.MiddleLeft);
            UIFactory.Texto(fila, nivelTexto, 20, ColorPertinencia(o.puntos, max), 0.62f, 0, 0.97f, 1, TextAnchor.MiddleRight, FontStyle.Bold);
            if (o.puntos >= max) bien.Add(decs[i].competencia + ": " + decs[i].titulo.ToLower());
            else mejorar.Add(string.IsNullOrEmpty(decs[i].aprendizaje) ? o.explicacion : decs[i].aprendizaje);
            y -= 0.06f;
        }

        // Resumen a la derecha
        var res = UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.PanelOscuro, 0.95f), 0.66f, 0.14f, 0.96f, 0.88f);
        UIFactory.Linea(res, UIFactory.Acento, 0, 0.995f, 1, 1);
        var sbR = new StringBuilder();
        sbR.Append("<color=#79C08F><b>Lo que hiciste bien</b></color>\n");
        if (bien.Count == 0) sbR.Append("Aún ninguna decisión de alta pertinencia. Revisa la retroalimentación.\n");
        foreach (var b in bien) sbR.Append("•  " + b + "\n");
        sbR.Append("\n<color=#E2C26B><b>Para mejorar</b></color>\n");
        if (mejorar.Count == 0) sbR.Append("Todas tus decisiones fueron de alta pertinencia.\n");
        for (int i = 0; i < mejorar.Count && i < 3; i++) sbR.Append("•  " + mejorar[i] + "\n");
        sbR.Append("\n<color=#5B9BE6><b>Plan de intervención</b></color>\n" + aciertos + " acciones pertinentes" + (errores > 0 ? " y " + errores + " por revisar." : "."));
        UIFactory.Texto(res, sbR.ToString(), 21, UIFactory.TextoClaro, 0.07f, 0.04f, 0.93f, 0.96f, TextAnchor.UpperLeft);

        int idx = Array.IndexOf(niveles, caso);
        bool hayOtro = idx + 1 < niveles.Length;
        if (TodosCompletados())
            UIFactory.BotonPrincipal(capa, "Ver informe final", 0.06f, 0.05f, 0.24f, 0.12f, () => Ir(MostrarInforme));
        else if (hayOtro)
            UIFactory.BotonPrincipal(capa, "Siguiente nivel", 0.06f, 0.05f, 0.24f, 0.12f, () => Ir(() => MostrarPresentacion(idx + 1)));
        UIFactory.BotonSecundario(capa, "Retroalimentación", 0.26f, 0.05f, 0.42f, 0.12f,
                                  () => Ir(() => MostrarRetro(caso, r, 0, () => Ir(() => MostrarResultadoNivel(r)))));
        UIFactory.Enlace(capa, "Repetir", 0.44f, 0.05f, 0.51f, 0.12f, () => Ir(IniciarCaso), 26);
        UIFactory.Enlace(capa, "Menú", 0.52f, 0.05f, 0.58f, 0.12f, () => Ir(MostrarTitulo), 26);
    }

    // Retroalimentación detallada: una página por decisión y una para el plan.
    // Muestra las tres opciones: cuál elegiste y cuál era la mejor.
    private void MostrarRetro(CaseInfo c, Resultado r, int pagina, Action volver)
    {
        LimpiarTodo();
        if (caso != c) { caso = c; sala.Construir(c, Progreso.Nombre); enMenu = false; }
        PlanoAbierto();
        var decs = DecisionesDe(c, r);
        int total = decs.Count + 1;

        UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.Fondo, 0.7f), 0, 0, 1, 1);
        var caja = UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.PanelOscuro, 0.98f), 0.08f, 0.04f, 0.92f, 0.95f);
        UIFactory.Linea(caja, UIFactory.Acento, 0, 0.996f, 1, 1);
        UIFactory.Texto(caja, "RETROALIMENTACIÓN  ·  " + c.titulo.ToUpper(), 18, UIFactory.Acento, 0.04f, 0.92f, 0.7f, 0.97f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(caja, (pagina + 1) + " / " + total, 18, UIFactory.TextoSuave, 0.8f, 0.92f, 0.96f, 0.97f, TextAnchor.MiddleRight);

        if (pagina < decs.Count)
        {
            var p = decs[pagina];
            int elegida = pagina < r.elecciones.Length ? r.elecciones[pagina] : 0;
            int mejor = MejorOpcion(p);
            int max = Maximo(p);
            var o = p.opciones[elegida];
            bool acerto = o.puntos >= max;

            UIFactory.Texto(caja, (acerto ? "Bien resuelto: " : "Para revisar: ") + p.titulo, 36,
                            acerto ? UIFactory.Bien : ColorPertinencia(o.puntos, max), 0.04f, 0.84f, 0.96f, 0.92f, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            UIFactory.Texto(caja, p.pregunta, 24, UIFactory.TextoSuave, 0.04f, 0.78f, 0.96f, 0.84f, TextAnchor.MiddleLeft);

            // Las tres opciones, marcadas
            float y = 0.765f;
            for (int j = 0; j < p.opciones.Length; j++)
            {
                bool esElegida = j == elegida, esMejor = j == mejor;
                Color borde = esMejor ? UIFactory.Bien : (esElegida ? ColorPertinencia(o.puntos, max) : UIFactory.Borde);
                var fila = UIFactory.Panel(caja, esElegida || esMejor ? UIFactory.PanelResalte : UIFactory.PanelMedio, 0.04f, y - 0.085f, 0.96f, y);
                UIFactory.Linea(fila, borde, 0, 0, 0.007f, 1);
                UIFactory.Texto(fila, p.opciones[j].texto, 24, esElegida || esMejor ? UIFactory.TextoClaro : UIFactory.TextoSuave,
                                0.025f, 0, 0.72f, 1, TextAnchor.MiddleLeft);
                string etiqueta = esElegida && esMejor ? "Tu elección · La mejor" : esElegida ? "Tu elección" : esMejor ? "La mejor opción" : "";
                if (etiqueta != "")
                    UIFactory.Texto(fila, etiqueta, 20, esMejor ? UIFactory.Bien : borde, 0.72f, 0, 0.98f, 1, TextAnchor.MiddleRight, FontStyle.Bold);
                y -= 0.095f;
            }

            // Qué pasó y por qué
            var sb = new StringBuilder();
            sb.Append("<b>Qué pasó:</b> " + o.reaccion + "\n");
            sb.Append("<b>Por qué:</b> " + o.explicacion + "\n");
            if (!acerto)
            {
                var m = p.opciones[mejor];
                sb.Append("<b>Con la mejor opción:</b> " + m.reaccion + " " + m.explicacion + "\n");
            }
            if (r.argumentos != null && pagina < r.argumentos.Length && !string.IsNullOrEmpty(r.argumentos[pagina]))
                sb.Append("<b>Tu argumento:</b> " + r.argumentos[pagina] + "\n");
            UIFactory.Texto(caja, sb.ToString(), 23, UIFactory.TextoClaro, 0.04f, 0.24f, 0.96f, y - 0.01f);

            // Idea clave y competencia
            var clave = UIFactory.Panel(caja, UIFactory.PanelMedio, 0.04f, 0.12f, 0.96f, 0.23f);
            UIFactory.Linea(clave, UIFactory.Acento, 0, 0, 0.007f, 1);
            UIFactory.Texto(clave, "<b>Idea clave.</b> " + (string.IsNullOrEmpty(p.aprendizaje) ? o.explicacion : p.aprendizaje) +
                            (string.IsNullOrEmpty(p.competencia) ? "" : "\n<color=#BAC2CA>Competencia: " + p.competencia + "</color>"),
                            22, UIFactory.TextoClaro, 0.025f, 0.06f, 0.98f, 0.94f, TextAnchor.MiddleLeft);
        }
        else
        {
            UIFactory.Texto(caja, "Tu plan de intervención", 36, UIFactory.TextoClaro, 0.04f, 0.84f, 0.96f, 0.92f, TextAnchor.MiddleLeft, FontStyle.Bold, true);
            float y = 0.82f;
            for (int j = 0; j < c.plan.Length; j++)
            {
                var a = c.plan[j];
                bool elegida = Array.IndexOf(r.plan, j) >= 0;
                Color borde = a.pertinente ? (elegida ? UIFactory.Bien : UIFactory.Medio) : (elegida ? UIFactory.Alerta : UIFactory.Borde);
                var fila = UIFactory.Panel(caja, elegida ? UIFactory.PanelResalte : UIFactory.PanelMedio, 0.04f, y - 0.1f, 0.96f, y);
                UIFactory.Linea(fila, borde, 0, 0, 0.007f, 1);
                UIFactory.Texto(fila, a.texto, 24, UIFactory.TextoClaro, 0.025f, 0.45f, 0.7f, 0.95f, TextAnchor.MiddleLeft);
                UIFactory.Texto(fila, a.explicacion, 20, UIFactory.TextoSuave, 0.025f, 0.05f, 0.7f, 0.5f, TextAnchor.MiddleLeft);
                string etiqueta = a.pertinente ? (elegida ? "Elegida · Pertinente" : "Te faltó") : (elegida ? "Elegida · Por revisar" : "");
                if (etiqueta != "") UIFactory.Texto(fila, etiqueta, 20, borde, 0.7f, 0, 0.98f, 1, TextAnchor.MiddleRight, FontStyle.Bold);
                y -= 0.11f;
            }
        }

        accionContinuar = pagina < total - 1 ? (Action)(() => MostrarRetro(c, r, pagina + 1, volver)) : volver;
        if (pagina > 0) UIFactory.BotonSecundario(caja, "Anterior", 0.04f, 0.025f, 0.22f, 0.1f, () => MostrarRetro(c, r, pagina - 1, volver));
        if (pagina < total - 1) UIFactory.BotonPrincipal(caja, "Siguiente", 0.78f, 0.025f, 0.96f, 0.1f, () => MostrarRetro(c, r, pagina + 1, volver));
        else UIFactory.BotonPrincipal(caja, "Terminar", 0.78f, 0.025f, 0.96f, 0.1f, volver);
        UIFactory.Enlace(caja, "Salir de la revisión", 0.38f, 0.025f, 0.62f, 0.1f, volver, 22, TextAnchor.MiddleCenter);
    }

    // ═════════════════════════════════════════════════════════
    // INFORME FINAL (también sirve como "Mi progreso")
    // ═════════════════════════════════════════════════════════
    private void CompetenciasGlobales(float[] valor, int[] cuenta)
    {
        foreach (var c in niveles)
        {
            var r = Progreso.Cargar(c.id);
            if (r == null) continue;
            var decs = DecisionesDe(c, r);
            for (int i = 0; i < decs.Count && i < r.elecciones.Length; i++)
            {
                int k = Array.IndexOf(Competencias, decs[i].competencia);
                if (k < 0) continue;
                valor[k] += (float)decs[i].opciones[r.elecciones[i]].puntos / Maximo(decs[i]);
                cuenta[k]++;
            }
            int a, e;
            Calcular(c, r, out a, out e);
            int pertinentes = 0;
            foreach (var ac in c.plan) if (ac.pertinente) pertinentes++;
            int esperado = Mathf.Max(1, Mathf.Min(c.planMaximo, pertinentes));
            valor[6] += Mathf.Clamp01((a - 0.5f * e) / esperado);
            cuenta[6]++;
        }
    }

    private void MostrarInforme()
    {
        LimpiarTodo();
        sonido.MusicaMenu();
        if (!enMenu) ConstruirLaboratorio();
        bool completo = TodosCompletados();

        UIFactory.Panel(capa, UIFactory.ConAlfa(UIFactory.Fondo, 0.88f), 0, 0, 1, 1);
        UIFactory.Texto(capa, completo ? "INFORME FINAL" : "MI PROGRESO", 18, UIFactory.Acento, 0.05f, 0.9f, 0.6f, 0.94f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(capa, Progreso.Nombre, 52, UIFactory.TextoClaro, 0.05f, 0.81f, 0.6f, 0.9f, TextAnchor.MiddleLeft, FontStyle.Bold, true);

        int hechos = 0, suma = 0;
        foreach (var c in niveles) { var r = Progreso.Cargar(c.id); if (r != null) { hechos++; suma += r.porcentaje; } }
        int promedio = hechos > 0 ? Mathf.RoundToInt(suma / (float)hechos) : 0;
        string mensaje;
        if (hechos == 0) mensaje = "Todavía no has completado ningún nivel.";
        else if (promedio >= 80) mensaje = "Tu actuación muestra un criterio profesional sólido: escuchaste, protegiste y coordinaste con otras instituciones.";
        else if (promedio >= 50) mensaje = "Tienes una buena base. Revisa la retroalimentación de cada nivel para afinar tus decisiones en los momentos de mayor riesgo.";
        else mensaje = "Este recorrido te deja aprendizajes importantes. Revisa con calma la retroalimentación y vuelve a intentar los niveles.";
        UIFactory.Texto(capa, (completo ? "Completaste los cinco niveles. " : "Niveles completados: " + hechos + " de " + niveles.Length + ". ") + mensaje,
                        21, UIFactory.TextoSuave, 0.05f, 0.75f, 0.62f, 0.81f, TextAnchor.UpperLeft);
        UIFactory.Texto(capa, hechos > 0 ? promedio + "%" : "-", 88, UIFactory.TextoClaro, 0.7f, 0.79f, 0.95f, 0.93f, TextAnchor.MiddleRight, FontStyle.Bold, true);
        UIFactory.Texto(capa, "resultado promedio", 18, UIFactory.TextoSuave, 0.7f, 0.76f, 0.95f, 0.79f, TextAnchor.MiddleRight);
        UIFactory.Linea(capa, UIFactory.Borde, 0.05f, 0.735f, 0.95f, 0.737f);

        // Columna izquierda: niveles
        UIFactory.Texto(capa, "NIVELES", 17, UIFactory.Acento, 0.05f, 0.68f, 0.47f, 0.72f, TextAnchor.MiddleLeft, FontStyle.Bold);
        for (int i = 0; i < niveles.Length; i++)
        {
            var c = niveles[i];
            var r = Progreso.Cargar(c.id);
            float y1 = 0.67f - i * 0.085f;
            string etiqueta = "<b>Nivel " + c.nivel + "</b>   " + c.titulo + "\n<size=19><color=#BAC2CA>" +
                              (r != null ? r.porcentaje + "%  ·  " + r.cierre + "  ·  Ver retroalimentación" : "Pendiente") + "</color></size>";
            var b = UIFactory.Boton(capa, etiqueta, 0.05f, y1 - 0.075f, 0.47f, y1,
                () => { if (r != null) Ir(() => MostrarRetro(c, r, 0, () => Ir(MostrarInforme))); },
                UIFactory.PanelMedio, UIFactory.TextoClaro, 22, TextAnchor.MiddleLeft);
            b.interactable = r != null;
        }

        // Columna derecha: competencias
        UIFactory.Texto(capa, "COMPETENCIAS", 17, UIFactory.Acento, 0.53f, 0.68f, 0.95f, 0.72f, TextAnchor.MiddleLeft, FontStyle.Bold);
        var valor = new float[Competencias.Length];
        var cuenta = new int[Competencias.Length];
        CompetenciasGlobales(valor, cuenta);
        int mejor = -1, peor = -1;
        for (int k = 0; k < Competencias.Length; k++)
        {
            float y1 = 0.665f - k * 0.052f;
            float v = cuenta[k] > 0 ? valor[k] / cuenta[k] : 0f;
            UIFactory.Texto(capa, Competencias[k], 22, UIFactory.TextoClaro, 0.53f, y1 - 0.04f, 0.76f, y1, TextAnchor.MiddleLeft);
            UIFactory.Barra(capa, v, v >= 0.8f ? UIFactory.Bien : v >= 0.5f ? UIFactory.Acento : UIFactory.Alerta, 0.765f, y1 - 0.026f, 0.9f, y1 - 0.016f);
            UIFactory.Texto(capa, cuenta[k] > 0 ? Mathf.RoundToInt(v * 100) + "%" : "-", 20, UIFactory.TextoSuave, 0.905f, y1 - 0.04f, 0.95f, y1, TextAnchor.MiddleRight);
            if (cuenta[k] > 0)
            {
                if (mejor < 0 || v > valor[mejor] / cuenta[mejor]) mejor = k;
                if (peor < 0 || v < valor[peor] / cuenta[peor]) peor = k;
            }
        }
        if (mejor >= 0)
            UIFactory.Texto(capa, "<b>Tu fortaleza:</b> " + Competencias[mejor] + ".     <b>Para seguir practicando:</b> " + Competencias[peor] + ".",
                            22, UIFactory.TextoClaro, 0.53f, 0.15f, 0.95f, 0.23f, TextAnchor.MiddleLeft);

        UIFactory.BotonSecundario(capa, "Guardar informe", 0.53f, 0.05f, 0.7f, 0.12f, GuardarInforme);
        UIFactory.Enlace(capa, "Niveles", 0.73f, 0.05f, 0.83f, 0.12f, () => Ir(MostrarNiveles), 26);
        UIFactory.Enlace(capa, "Menú", 0.85f, 0.05f, 0.95f, 0.12f, () => Ir(MostrarTitulo), 26, TextAnchor.MiddleRight);
    }

    private void GuardarInforme()
    {
        var sb = new StringBuilder();
        sb.AppendLine("VOCES QUE TRANSFORMAN · INFORME DE DESEMPEÑO");
        sb.AppendLine("Estudiante: " + Progreso.Nombre);
        sb.AppendLine("Fecha: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
        sb.AppendLine();
        foreach (var c in niveles)
        {
            var r = Progreso.Cargar(c.id);
            sb.AppendLine("NIVEL " + c.nivel + ". " + c.titulo.ToUpper() + " (" + c.area + ")");
            if (r == null) { sb.AppendLine("Pendiente"); sb.AppendLine(); continue; }
            sb.AppendLine("Resultado: " + r.porcentaje + "% · " + r.cierre);
            var decs = DecisionesDe(c, r);
            for (int i = 0; i < decs.Count && i < r.elecciones.Length; i++)
            {
                var o = decs[i].opciones[r.elecciones[i]];
                sb.AppendLine("  " + (i + 1) + ". " + decs[i].titulo + ": " + decs[i].pregunta);
                sb.AppendLine("     Elección: " + o.texto);
                sb.AppendLine("     Pertinencia: " + Pertinencia(o.puntos, Maximo(decs[i])));
                sb.AppendLine("     Consecuencia: " + o.reaccion);
                sb.AppendLine("     Criterio: " + o.explicacion);
                if (r.argumentos != null && i < r.argumentos.Length && !string.IsNullOrEmpty(r.argumentos[i]))
                    sb.AppendLine("     Argumento: " + r.argumentos[i]);
            }
            sb.AppendLine("  Plan de intervención:");
            foreach (int j in r.plan) sb.AppendLine("     - " + c.plan[j].texto + (c.plan[j].pertinente ? " (pertinente)" : " (por revisar)"));
            sb.AppendLine();
        }
        GuardarArchivo("Informe_Voces_que_Transforman.txt", sb.ToString(), "Informe guardado");
    }

    private void GuardarArchivo(string nombre, string contenido, string titulo)
    {
        string ruta = Path.Combine(Application.persistentDataPath, nombre);
        try
        {
            File.WriteAllText(ruta, contenido, Encoding.UTF8);
            Ventana(titulo, "El archivo se guardó en:\n\n" + ruta, "Abrir carpeta",
                    () => Application.OpenURL("file://" + Application.persistentDataPath));
        }
        catch (Exception ex) { Ventana("No se pudo guardar", ex.Message, null, null); }
    }

    // ═════════════════════════════════════════════════════════
    // PAUSA, OPCIONES, EXPEDIENTE Y VENTANAS
    // ═════════════════════════════════════════════════════════
    private void MostrarPausa()
    {
        UIFactory.Limpiar(capaEncima);
        var fondo = UIFactory.Panel(capaEncima, new Color(0, 0, 0, 0.75f), 0, 0, 1, 1);
        UIFactory.Texto(fondo, "PAUSA", 18, UIFactory.Acento, 0.4f, 0.66f, 0.6f, 0.7f, TextAnchor.MiddleCenter, FontStyle.Bold);
        UIFactory.Enlace(fondo, "Continuar", 0.4f, 0.57f, 0.6f, 0.63f, () => UIFactory.Limpiar(capaEncima), 34, TextAnchor.MiddleCenter);
        UIFactory.Enlace(fondo, "Cómo jugar", 0.4f, 0.5f, 0.6f, 0.56f, MostrarAyuda, 34, TextAnchor.MiddleCenter);
        UIFactory.Enlace(fondo, "Opciones", 0.4f, 0.43f, 0.6f, 0.49f, () => MostrarOpciones(MostrarPausa), 34, TextAnchor.MiddleCenter);
        UIFactory.Enlace(fondo, "Salir al menú principal", 0.35f, 0.36f, 0.65f, 0.42f, () => { sonido.Callar(); Ir(MostrarTitulo); }, 34, TextAnchor.MiddleCenter);
    }

    private void MostrarOpciones(Action volver)
    {
        UIFactory.Limpiar(capaEncima);
        var fondo = UIFactory.Panel(capaEncima, new Color(0, 0, 0, 0.8f), 0, 0, 1, 1);
        var p = UIFactory.Panel(fondo, UIFactory.PanelOscuro, 0.26f, 0.1f, 0.74f, 0.9f);
        UIFactory.Linea(p, UIFactory.Acento, 0, 0.996f, 1, 1);
        UIFactory.Texto(p, "Opciones", 44, UIFactory.TextoClaro, 0.07f, 0.88f, 0.93f, 0.97f, TextAnchor.MiddleLeft, FontStyle.Bold, true);

        string[] velocidades = { "Lenta", "Normal", "Rápida", "Instantánea" };
        float y = 0.84f;
        FilaVolumen(p, ref y, "Música", Progreso.VolMusica, v => Progreso.VolMusica = v, volver);
        FilaVolumen(p, ref y, "Efectos y ambiente", Progreso.VolEfectos, v => Progreso.VolEfectos = v, volver);
        FilaVolumen(p, ref y, "Voces", Progreso.VolVoces, v => Progreso.VolVoces = v, volver);
        FilaAlternar(p, ref y, "Voz sintética de Windows", Progreso.VozSintetica ? "Sí" : "No",
                     () => Progreso.VozSintetica = !Progreso.VozSintetica, volver);
        FilaAlternar(p, ref y, "Velocidad del texto", velocidades[Progreso.VelocidadTexto],
                     () => Progreso.VelocidadTexto = (Progreso.VelocidadTexto + 1) % 4, volver);
        FilaAlternar(p, ref y, "Pantalla completa", Screen.fullScreen ? "Sí" : "No",
                     () => Screen.fullScreen = !Screen.fullScreen, volver);
        FilaAlternar(p, ref y, "Todos los niveles abiertos (docentes)", Progreso.TodoDesbloqueado ? "Sí" : "No",
                     () => Progreso.TodoDesbloqueado = !Progreso.TodoDesbloqueado, volver);

        UIFactory.BotonSecundario(p, "Exportar guion de voces", 0.07f, 0.14f, 0.49f, 0.22f, ExportarGuion);
        UIFactory.BotonSecundario(p, "Borrar progreso", 0.51f, 0.14f, 0.93f, 0.22f, () =>
            Ventana("Borrar progreso", "Se borrarán los resultados de todos los niveles. Esta acción no se puede deshacer.", "Borrar",
                    () => { Progreso.Borrar(niveles); UIFactory.Limpiar(capaEncima); Ir(MostrarTitulo); }));
        UIFactory.BotonPrincipal(p, "Listo", 0.6f, 0.03f, 0.93f, 0.11f, () => { PlayerPrefs.Save(); volver(); });
    }

    private void FilaVolumen(Transform p, ref float y, string nombre, float valor, Action<float> cambiar, Action volver)
    {
        float y0 = y - 0.07f;
        UIFactory.Texto(p, nombre, 24, UIFactory.TextoClaro, 0.07f, y0, 0.5f, y, TextAnchor.MiddleLeft);
        UIFactory.Boton(p, "-", 0.55f, y0 + 0.012f, 0.63f, y - 0.012f, () => { cambiar(valor - 0.1f); sonido.AplicarVolumenes(); MostrarOpciones(volver); },
                        UIFactory.PanelResalte, UIFactory.TextoClaro, 26);
        UIFactory.Texto(p, Mathf.RoundToInt(valor * 100) + "%", 22, UIFactory.TextoClaro, 0.64f, y0, 0.8f, y, TextAnchor.MiddleCenter);
        UIFactory.Boton(p, "+", 0.81f, y0 + 0.012f, 0.89f, y - 0.012f, () => { cambiar(valor + 0.1f); sonido.AplicarVolumenes(); MostrarOpciones(volver); },
                        UIFactory.PanelResalte, UIFactory.TextoClaro, 26);
        y -= 0.08f;
    }

    private void FilaAlternar(Transform p, ref float y, string nombre, string valor, Action cambiar, Action volver)
    {
        float y0 = y - 0.07f;
        UIFactory.Texto(p, nombre, 24, UIFactory.TextoClaro, 0.07f, y0, 0.54f, y, TextAnchor.MiddleLeft);
        UIFactory.Boton(p, valor, 0.55f, y0 + 0.012f, 0.89f, y - 0.012f, () => { cambiar(); MostrarOpciones(volver); },
                        UIFactory.PanelResalte, UIFactory.TextoClaro, 22);
        y -= 0.08f;
    }

    // Crea un archivo con todas las líneas de diálogo y el nombre que debe tener cada audio
    private void ExportarGuion()
    {
        var sb = new StringBuilder();
        sb.AppendLine("GUION DE VOCES · VOCES QUE TRANSFORMAN");
        sb.AppendLine("Guarda cada audio (wav, mp3 u ogg) con el nombre indicado dentro de Assets/Resources/");
        sb.AppendLine();
        foreach (var c in niveles)
        {
            sb.AppendLine("== NIVEL " + c.nivel + ". " + c.titulo + " ==");
            for (int p = 0; p < c.pasos.Length; p++)
            {
                var ps = c.pasos[p];
                if (ps.tipo == "dialogo" && ps.lineas != null)
                {
                    for (int l = 0; l < ps.lineas.Length; l++)
                        AgregarLineaGuion(sb, c, p + "_" + l, ps.lineas[l]);
                }
                else if (ps.tipo == "decision")
                {
                    for (int o = 0; o < ps.opciones.Length; o++)
                        if (ps.opciones[o].respuesta != null)
                            for (int l = 0; l < ps.opciones[o].respuesta.Length; l++)
                                AgregarLineaGuion(sb, c, p + "_r" + o + "_" + l, ps.opciones[o].respuesta[l]);
                }
            }
            sb.AppendLine();
        }
        GuardarArchivo("Guion_de_voces.txt", sb.ToString(), "Guion exportado");
    }

    private static void AgregarLineaGuion(StringBuilder sb, CaseInfo c, string clave, Linea ln)
    {
        if (ln.quien == "narrador" || ln.quien == "jugador") return;
        string nombre = ln.quien;
        foreach (var per in c.personajes) if (per.id == ln.quien) nombre = per.nombre;
        sb.AppendLine(AudioManager.RutaVoz(c.id, clave) + "   |   " + nombre + ": " + ln.texto);
    }

    private void AbrirExpediente(int pagina)
    {
        sonido.Papel();
        UIFactory.Limpiar(capaEncima);
        var fondo = UIFactory.Panel(capaEncima, new Color(0, 0, 0, 0.7f), 0, 0, 1, 1);
        var hoja = UIFactory.Panel(fondo, UIFactory.Hex("#EDE8DD"), 0.18f, 0.06f, 0.82f, 0.94f);
        UIFactory.Panel(hoja, UIFactory.Hex("#C9BFA9"), 0, 0.9f, 1, 0.903f);
        var pg = caso.expediente[pagina];
        Color tinta = UIFactory.Hex("#2B2B2B");
        UIFactory.Texto(hoja, "EXPEDIENTE  ·  " + caso.titulo.ToUpper() + "  ·  CONFIDENCIAL", 17, UIFactory.Hex("#7A6A4F"),
                        0.06f, 0.92f, 0.8f, 0.97f, TextAnchor.MiddleLeft, FontStyle.Bold);
        UIFactory.Texto(hoja, pg.titulo, 34, tinta, 0.06f, 0.81f, 0.94f, 0.89f, TextAnchor.MiddleLeft, FontStyle.Bold, true);
        UIFactory.Texto(hoja, pg.texto, 24, tinta, 0.06f, 0.14f, 0.94f, 0.8f);
        UIFactory.Texto(hoja, (pagina + 1) + " / " + caso.expediente.Length, 18, UIFactory.Hex("#7A6A4F"), 0.4f, 0.03f, 0.6f, 0.1f, TextAnchor.MiddleCenter);
        if (pagina > 0) UIFactory.Boton(hoja, "Anterior", 0.06f, 0.03f, 0.28f, 0.1f, () => AbrirExpediente(pagina - 1), UIFactory.Hex("#D8D0BF"), tinta, 22);
        if (pagina < caso.expediente.Length - 1) UIFactory.Boton(hoja, "Siguiente", 0.72f, 0.03f, 0.94f, 0.1f, () => AbrirExpediente(pagina + 1), UIFactory.Hex("#D8D0BF"), tinta, 22);
        UIFactory.Boton(hoja, "Cerrar", 0.8f, 0.925f, 0.96f, 0.975f, () => { sonido.Papel(); UIFactory.Limpiar(capaEncima); }, UIFactory.Hex("#2B2B2B"), UIFactory.Hex("#EDE8DD"), 18);
    }

    private void Ventana(string titulo, string texto, string etiquetaExtra, Action accionExtra)
    {
        UIFactory.Limpiar(capaEncima);
        var fondo = UIFactory.Panel(capaEncima, new Color(0, 0, 0, 0.75f), 0, 0, 1, 1);
        var hoja = UIFactory.Panel(fondo, UIFactory.PanelOscuro, 0.25f, 0.15f, 0.75f, 0.85f);
        UIFactory.Linea(hoja, UIFactory.Acento, 0, 0.995f, 1, 1);
        UIFactory.Texto(hoja, titulo, 40, UIFactory.TextoClaro, 0.07f, 0.84f, 0.93f, 0.95f, TextAnchor.MiddleLeft, FontStyle.Bold, true);
        UIFactory.Texto(hoja, texto, 23, UIFactory.TextoClaro, 0.07f, 0.18f, 0.93f, 0.82f);
        UIFactory.BotonPrincipal(hoja, "Cerrar", 0.64f, 0.04f, 0.93f, 0.13f, () => UIFactory.Limpiar(capaEncima));
        if (accionExtra != null) UIFactory.BotonSecundario(hoja, etiquetaExtra, 0.07f, 0.04f, 0.4f, 0.13f, accionExtra);
    }

    private void Error(string mensaje)
    {
        UIFactory.Limpiar(capa);
        var p = UIFactory.Panel(capa, UIFactory.PanelOscuro, 0.2f, 0.3f, 0.8f, 0.7f);
        UIFactory.Texto(p, "<b>Algo falta</b>\n\n" + mensaje, 30, UIFactory.TextoClaro, 0.05f, 0.05f, 0.95f, 0.95f, TextAnchor.MiddleCenter);
    }
}
