// ─────────────────────────────────────────────────────────────
// RoomBuilder.cs
// Construye la sala de atención 3D y los personajes usando
// figuras básicas de Unity (cubos, cápsulas y esferas).
//
// Más adelante puedes reemplazar estas figuras por modelos
// reales (por ejemplo, personajes de Mixamo o muebles de la
// Asset Store) sin cambiar el resto del juego.
// ─────────────────────────────────────────────────────────────
using System.Collections.Generic;
using UnityEngine;

public class RoomBuilder
{
    public GameObject raiz;                                     // Contiene toda la sala
    public Dictionary<string, Transform> cabezas = new Dictionary<string, Transform>();
    public Transform cabezaJugador;
    private readonly Dictionary<string, ModeloAnimado> modelos = new Dictionary<string, ModeloAnimado>();
    private readonly Dictionary<string, FiguraAnimada> figuras = new Dictionary<string, FiguraAnimada>();

    // Ajustes para los personajes de Mixamo (se pueden cambiar desde el Inspector de VocesGame)
    public float ajusteAltura = 0f;       // sube o baja a los personajes sentados
    public float ajusteAtras = 0.05f;     // los mueve hacia el espaldar de la silla
    public float alturaAdulto = 1.72f;    // estatura de referencia en metros

    private static AnimationClip clipSentado, clipHablando;
    private static bool clipsCargados;

    // Posiciones de las sillas de los visitantes (frente al escritorio)
    private static readonly Vector3[] Sillas =
    {
        new Vector3(-1.3f, 0f, 1.5f),
        new Vector3(0f, 0f, 1.6f),
        new Vector3(1.3f, 0f, 1.5f),
        new Vector3(2.4f, 0f, 1.0f),
    };

    public static Vector3 PosicionSilla(int i)
    {
        return Sillas[Mathf.Clamp(i, 0, Sillas.Length - 1)];
    }

    public void Construir(CaseInfo caso, string nombreJugador)
    {
        Destruir();
        raiz = new GameObject("Sala_" + caso.id);

        Color pared = UIFactory.Hex(caso.colorPared);
        Color piso = UIFactory.Hex("#B8A58A");
        Color madera = UIFactory.Hex("#8A5A3B");
        Color gris = UIFactory.Hex("#6E7781");

        // Piso, paredes y techo
        Cubo("Piso", new Vector3(0, -0.05f, 0), new Vector3(9, 0.1f, 9), piso);
        Cubo("ParedFondo", new Vector3(0, 1.6f, 4.5f), new Vector3(9, 3.2f, 0.1f), pared);
        Cubo("ParedIzquierda", new Vector3(-4.5f, 1.6f, 0), new Vector3(0.1f, 3.2f, 9), pared * 0.95f);
        Cubo("ParedDerecha", new Vector3(4.5f, 1.6f, 0), new Vector3(0.1f, 3.2f, 9), pared * 0.95f);
        Cubo("Zocalo", new Vector3(0, 0.08f, 4.44f), new Vector3(9, 0.16f, 0.04f), madera);

        // Ventana con luz de día
        Cubo("Ventana", new Vector3(-4.44f, 1.8f, 1.2f), new Vector3(0.04f, 1.3f, 2.2f), UIFactory.Hex("#BFE3F5"));
        Cubo("MarcoVentana", new Vector3(-4.42f, 1.8f, 1.2f), new Vector3(0.03f, 0.06f, 2.2f), Color.white);

        // Escritorio del profesional
        Cubo("Escritorio", new Vector3(0, 0.75f, 0), new Vector3(2.4f, 0.08f, 1.1f), madera);
        Cubo("PataEscritorioA", new Vector3(-1.1f, 0.37f, 0), new Vector3(0.08f, 0.74f, 1f), madera * 0.8f);
        Cubo("PataEscritorioB", new Vector3(1.1f, 0.37f, 0), new Vector3(0.08f, 0.74f, 1f), madera * 0.8f);
        Cubo("Expediente", new Vector3(0.35f, 0.81f, 0.05f), new Vector3(0.45f, 0.04f, 0.32f), UIFactory.Hex("#E8C877"));
        Cubo("Computador", new Vector3(-0.7f, 1.05f, 0.25f), new Vector3(0.6f, 0.4f, 0.04f), UIFactory.Hex("#222831"));
        Cubo("Taza", new Vector3(0.85f, 0.85f, -0.15f), new Vector3(0.08f, 0.1f, 0.08f), Color.white);

        // Archivador y planta
        Cubo("Archivador", new Vector3(3.6f, 0.65f, 3.8f), new Vector3(0.8f, 1.3f, 0.6f), gris);
        Figura(PrimitiveType.Cylinder, "Maceta", new Vector3(-3.7f, 0.25f, 3.7f), new Vector3(0.45f, 0.25f, 0.45f), UIFactory.Hex("#A0522D"));
        Figura(PrimitiveType.Sphere, "Planta", new Vector3(-3.7f, 0.85f, 3.7f), new Vector3(0.8f, 0.9f, 0.8f), UIFactory.Hex("#3E7D3A"));

        // Detalles: puerta, tapete, biblioteca, reloj y lámpara de techo
        Cubo("Puerta", new Vector3(4.44f, 1.05f, -2.2f), new Vector3(0.05f, 2.1f, 1.0f), madera * 0.9f);
        Cubo("Manija", new Vector3(4.4f, 1.0f, -1.82f), new Vector3(0.04f, 0.04f, 0.14f), UIFactory.Hex("#C9C9C9"));
        Cubo("Tapete", new Vector3(0, 0.005f, 1.2f), new Vector3(4.2f, 0.01f, 1.8f), UIFactory.Hex("#6B4E3D"));
        Cubo("Biblioteca", new Vector3(-3.95f, 1.0f, -1.6f), new Vector3(0.5f, 2.0f, 1.6f), madera * 0.85f);
        for (int i = 0; i < 4; i++)
        {
            float y = 0.35f + i * 0.45f;
            Cubo("Repisa", new Vector3(-3.72f, y, -1.6f), new Vector3(0.06f, 0.03f, 1.5f), madera * 0.7f);
            Color libro = i % 2 == 0 ? UIFactory.Hex("#7A3E3E") : UIFactory.Hex("#3E5C7A");
            Cubo("Libros", new Vector3(-3.78f, y + 0.17f, -1.75f + (i % 3) * 0.15f), new Vector3(0.22f, 0.3f, 0.9f - (i % 2) * 0.3f), libro);
        }
        var reloj = Figura(PrimitiveType.Cylinder, "Reloj", new Vector3(2.0f, 2.55f, 4.42f), new Vector3(0.35f, 0.02f, 0.35f), Color.white);
        reloj.transform.localRotation = Quaternion.Euler(90, 0, 0);
        Cubo("LamparaTecho", new Vector3(0, 3.15f, 0.5f), new Vector3(1.6f, 0.05f, 0.5f), UIFactory.Hex("#F4F1E8"));

        // Silla del jugador
        Silla(new Vector3(0, 0, -1.25f), 180f, UIFactory.Hex("#2F3E4E"));

        // Sillas de los visitantes
        for (int i = 0; i < Sillas.Length; i++)
        {
            bool seUsa = false;
            foreach (var p in caso.personajes) if (p.silla == i) seUsa = true;
            if (seUsa || i < 2) Silla(Sillas[i], GiroHaciaProfesional(Sillas[i]), UIFactory.Hex("#4F6D7A"));
        }

        // Letrero con el lugar del caso
        Letrero(caso.lugar, new Vector3(0, 2.55f, 4.42f));

        // Objetos según el caso
        if (caso.objetos != null)
        {
            foreach (var o in caso.objetos)
            {
                switch (o)
                {
                    case "pizarra":
                        Cubo("Pizarra", new Vector3(2.0f, 1.65f, 4.43f), new Vector3(1.8f, 1.0f, 0.04f), Color.white);
                        Cubo("MarcoPizarra", new Vector3(2.0f, 1.13f, 4.41f), new Vector3(1.8f, 0.05f, 0.06f), gris);
                        break;
                    case "camilla":
                        Cubo("Camilla", new Vector3(3.3f, 0.55f, 0.5f), new Vector3(0.9f, 0.12f, 2.0f), Color.white);
                        Cubo("BaseCamilla", new Vector3(3.3f, 0.27f, 0.5f), new Vector3(0.7f, 0.5f, 1.6f), gris);
                        Cubo("Almohada", new Vector3(3.3f, 0.66f, 1.3f), new Vector3(0.6f, 0.1f, 0.3f), UIFactory.Hex("#DDEFF7"));
                        Cubo("CruzSalud", new Vector3(-2.0f, 2.0f, 4.43f), new Vector3(0.5f, 0.15f, 0.03f), UIFactory.Hex("#2A9D8F"));
                        Cubo("CruzSalud2", new Vector3(-2.0f, 2.0f, 4.43f), new Vector3(0.15f, 0.5f, 0.03f), UIFactory.Hex("#2A9D8F"));
                        break;
                    case "mapa":
                        Cubo("Mapa", new Vector3(-2.0f, 1.7f, 4.43f), new Vector3(1.5f, 1.0f, 0.03f), UIFactory.Hex("#C9D9A6"));
                        Cubo("Rio", new Vector3(-2.0f, 1.7f, 4.41f), new Vector3(0.08f, 0.9f, 0.02f), UIFactory.Hex("#5DA9E9"));
                        break;
                    case "carteles":
                        Cubo("CartelA", new Vector3(-2.2f, 1.8f, 4.43f), new Vector3(0.7f, 0.9f, 0.03f), UIFactory.Hex("#F4A261"));
                        Cubo("CartelB", new Vector3(-1.2f, 1.7f, 4.43f), new Vector3(0.6f, 0.8f, 0.03f), UIFactory.Hex("#90BE6D"));
                        break;
                    case "mesa":
                        Cubo("MesaReunion", new Vector3(2.6f, 0.7f, 2.6f), new Vector3(1.2f, 0.06f, 0.8f), madera);
                        Cubo("Folletos", new Vector3(2.6f, 0.75f, 2.6f), new Vector3(0.4f, 0.03f, 0.3f), UIFactory.Hex("#F6E7B4"));
                        break;
                }
            }
        }

        // El profesional (el jugador), de espaldas a la cámara
        modelos.Clear();
        figuras.Clear();
        cabezaJugador = CargarModelo("profesional", new Vector3(0, 0, -1.25f), 180f, 1f);
        if (cabezaJugador == null)
            cabezaJugador = Persona("jugador", "Profesional", new Vector3(0, 0, -1.25f), 180f, 1f,
                                    UIFactory.Hex("#3D5A80"), UIFactory.Hex("#C68B59"), UIFactory.Hex("#2B1B10"));

        // Visitantes
        cabezas.Clear();
        foreach (var p in caso.personajes)
        {
            if (p.silla < 0) continue;   // silla -1: el personaje habla por teléfono y no aparece en la sala
            var pos = PosicionSilla(p.silla);
            float giro = GiroHaciaProfesional(pos);   // miran hacia el profesional
            float altura = p.altura <= 0 ? 1f : p.altura;
            // Primero intenta usar un personaje de Mixamo; si no existe, usa la figura simple
            var cabeza = CargarModelo(p.id, pos, giro, altura);
            if (cabeza == null)
                cabeza = Persona(p.id, p.nombre, pos, giro, altura,
                                 UIFactory.Hex(p.colorRopa), UIFactory.Hex(p.colorPiel), UIFactory.Hex(p.colorPelo));
            cabezas[p.id] = cabeza;
        }
    }

    // Ángulo para que alguien sentado en 'pos' mire hacia la silla del profesional
    private static float GiroHaciaProfesional(Vector3 pos)
    {
        return Mathf.Atan2(pos.x, pos.z + 1.25f) * Mathf.Rad2Deg;
    }

    // Activa o desactiva la animación de hablar de un personaje
    public void Hablar(string id, bool si)
    {
        string idModelo = id == "jugador" ? "profesional" : id;   // el modelo del jugador se llama profesional.fbx
        foreach (var par in modelos) if (par.Value != null) par.Value.Hablar(si && par.Key == idModelo);
        foreach (var par in figuras) if (par.Value != null) par.Value.Hablar(si && par.Key == id);
    }

    // ── Personajes de Mixamo ─────────────────────────────────
    // Busca Assets/Resources/Personajes/<id>.fbx (por ejemplo samuel.fbx).
    // Devuelve la cabeza del personaje, o null si no hay modelo.
    private Transform CargarModelo(string id, Vector3 posSilla, float giroY, float altura)
    {
        var prefab = Resources.Load<GameObject>("Personajes/" + id);
        if (prefab == null) return null;

        if (!clipsCargados)
        {
            CargarClipsDeCarpeta();
            clipsCargados = true;
            if (clipSentado == null && clipHablando == null)
                Debug.LogWarning("Voces que Transforman: hay personajes en Resources/Personajes, pero falta Resources/Animaciones/Sentado.fbx. Se usarán figuras simples.");
        }
        if (clipSentado == null && clipHablando == null) return null;   // sin animación quedaría en pose de T

        var go = Object.Instantiate(prefab, raiz.transform);
        go.name = "Modelo_" + id;

        // Escala: ajusta la estatura del modelo a la del personaje
        var renders = go.GetComponentsInChildren<Renderer>();
        if (renders.Length > 0)
        {
            var b = renders[0].bounds;
            foreach (var r in renders) b.Encapsulate(r.bounds);
            if (b.size.y > 0.01f) go.transform.localScale *= (alturaAdulto * altura) / b.size.y;
        }

        // Los modelos de Mixamo miran hacia +Z; las figuras simples hacia -Z, por eso se suma 180°
        var rot = Quaternion.Euler(0, giroY + 180f, 0);
        go.transform.localRotation = rot;
        go.transform.localPosition = posSilla + new Vector3(0, ajusteAltura, 0) + rot * new Vector3(0, 0, -ajusteAtras);

        var anim = go.AddComponent<ModeloAnimado>();
        anim.Iniciar(clipSentado, clipHablando);
        modelos[id] = anim;

        // Cabeza: si el modelo es Humanoid, Unity la conoce; si no, se busca por nombre
        var animator = go.GetComponent<Animator>();
        Transform cabeza = null;
        if (animator != null && animator.isHuman) cabeza = animator.GetBoneTransform(HumanBodyBones.Head);
        if (cabeza == null) cabeza = BuscarHueso(go.transform, "Head");
        if (cabeza == null)
        {
            var marca = new GameObject("CabezaAprox").transform;
            marca.SetParent(go.transform, false);
            marca.localPosition = new Vector3(0, 1.25f / Mathf.Max(0.01f, go.transform.localScale.y), 0);
            cabeza = marca;
        }
        return cabeza;
    }

    // Busca las animaciones en Resources/Animaciones por el nombre del archivo:
    //   "Talking" o "Hablando" → animación de hablar
    //   "Idle" o "Sentado"     → animación de reposo
    // Así sirven los archivos de Mixamo sin cambiarles el nombre.
    private static void CargarClipsDeCarpeta()
    {
        foreach (var modelo in Resources.LoadAll<GameObject>("Animaciones"))
        {
            string n = modelo.name.ToLowerInvariant();
            var clip = CargarClip("Animaciones/" + modelo.name);
            if (clip == null) continue;
            if (n.Contains("talk") || n.Contains("habla")) { if (clipHablando == null) clipHablando = clip; }
            else if (n.Contains("idle") || n.Contains("sentado") || n.Contains("sit")) { if (clipSentado == null) clipSentado = clip; }
        }
    }

    private static AnimationClip CargarClip(string ruta)
    {
        foreach (var c in Resources.LoadAll<AnimationClip>(ruta))
            if (!c.name.StartsWith("__preview__")) return c;
        return null;
    }

    private static Transform BuscarHueso(Transform t, string final)
    {
        if (t.name.EndsWith(final)) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = BuscarHueso(t.GetChild(i), final);
            if (r != null) return r;
        }
        return null;
    }

    public void Destruir()
    {
        if (raiz != null) Object.Destroy(raiz);
        raiz = null;
        cabezas.Clear();
        modelos.Clear();
        figuras.Clear();
    }

    // ── Piezas básicas ───────────────────────────────────────

    private GameObject Figura(PrimitiveType tipo, string nombre, Vector3 pos, Vector3 escala, Color color)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        go.transform.SetParent(raiz.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().material.color = color;   // funciona con Built-in y con URP
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        return go;
    }

    private GameObject Cubo(string nombre, Vector3 pos, Vector3 escala, Color color)
    {
        return Figura(PrimitiveType.Cube, nombre, pos, escala, color);
    }

    private void Silla(Vector3 pos, float giroY, Color color)
    {
        var silla = new GameObject("Silla");
        silla.transform.SetParent(raiz.transform, false);
        silla.transform.localPosition = pos;
        silla.transform.localRotation = Quaternion.Euler(0, giroY, 0);
        var asiento = Cubo("Asiento", Vector3.zero, Vector3.one, color);
        asiento.transform.SetParent(silla.transform, false);
        asiento.transform.localPosition = new Vector3(0, 0.45f, 0);
        asiento.transform.localScale = new Vector3(0.55f, 0.08f, 0.55f);
        var espaldar = Cubo("Espaldar", Vector3.zero, Vector3.one, color);
        espaldar.transform.SetParent(silla.transform, false);
        espaldar.transform.localPosition = new Vector3(0, 0.8f, 0.25f);
        espaldar.transform.localScale = new Vector3(0.55f, 0.65f, 0.06f);
        var pata = Cubo("Pata", Vector3.zero, Vector3.one, color * 0.7f);
        pata.transform.SetParent(silla.transform, false);
        pata.transform.localPosition = new Vector3(0, 0.22f, 0);
        pata.transform.localScale = new Vector3(0.08f, 0.44f, 0.08f);
    }

    // Una persona sentada hecha con figuras simples. Devuelve la cabeza.
    // Tiene boca, hombros que se mueven y la animación de FiguraAnimada.
    private Transform Persona(string id, string nombre, Vector3 posSilla, float giroY, float altura,
                              Color ropa, Color piel, Color pelo)
    {
        var persona = new GameObject("Persona_" + nombre);
        persona.transform.SetParent(raiz.transform, false);
        persona.transform.localPosition = posSilla;
        persona.transform.localRotation = Quaternion.Euler(0, giroY, 0);
        persona.transform.localScale = Vector3.one * altura;

        var cuerpo = Parte(persona, PrimitiveType.Capsule, "Cuerpo", new Vector3(0, 0.95f, 0.05f), new Vector3(0.42f, 0.42f, 0.3f), ropa);
        Parte(persona, PrimitiveType.Cube, "Piernas", new Vector3(0, 0.52f, -0.18f), new Vector3(0.36f, 0.14f, 0.45f), ropa * 0.6f);
        Parte(persona, PrimitiveType.Cube, "Pantorrillas", new Vector3(0, 0.25f, -0.38f), new Vector3(0.3f, 0.5f, 0.12f), ropa * 0.6f);

        var hombroIzq = Hombro(persona, -0.27f, ropa, piel);
        var hombroDer = Hombro(persona, 0.27f, ropa, piel);

        var cabeza = new GameObject("Cabeza");
        cabeza.transform.SetParent(persona.transform, false);
        cabeza.transform.localPosition = new Vector3(0, 1.48f, 0.05f);
        Parte(cabeza, PrimitiveType.Sphere, "Cara", Vector3.zero, new Vector3(0.26f, 0.3f, 0.26f), piel);
        Parte(cabeza, PrimitiveType.Sphere, "Pelo", new Vector3(0, 0.06f, 0.03f), new Vector3(0.28f, 0.24f, 0.28f), pelo);
        var ojoIzq = Parte(cabeza, PrimitiveType.Sphere, "OjoIzq", new Vector3(-0.055f, 0.02f, -0.12f), new Vector3(0.035f, 0.035f, 0.02f), Color.black);
        var ojoDer = Parte(cabeza, PrimitiveType.Sphere, "OjoDer", new Vector3(0.055f, 0.02f, -0.12f), new Vector3(0.035f, 0.035f, 0.02f), Color.black);
        Parte(cabeza, PrimitiveType.Cube, "CejaIzq", new Vector3(-0.055f, 0.06f, -0.118f), new Vector3(0.05f, 0.008f, 0.01f), pelo);
        Parte(cabeza, PrimitiveType.Cube, "CejaDer", new Vector3(0.055f, 0.06f, -0.118f), new Vector3(0.05f, 0.008f, 0.01f), pelo);
        var boca = Parte(cabeza, PrimitiveType.Cube, "Boca", new Vector3(0, -0.07f, -0.118f), new Vector3(0.055f, 0.016f, 0.012f), UIFactory.Hex("#5A2A2A"));

        var anim = persona.AddComponent<FiguraAnimada>();
        anim.cabeza = cabeza.transform;
        anim.boca = boca.transform;
        anim.cuerpo = cuerpo.transform;
        anim.hombroIzq = hombroIzq;
        anim.hombroDer = hombroDer;
        anim.ojoIzq = ojoIzq.transform;
        anim.ojoDer = ojoDer.transform;
        figuras[id] = anim;
        return cabeza.transform;
    }

    // Hombro con brazo y mano; el hombro es el punto de giro de los gestos
    private Transform Hombro(GameObject persona, float x, Color ropa, Color piel)
    {
        var hombro = new GameObject(x < 0 ? "HombroIzq" : "HombroDer");
        hombro.transform.SetParent(persona.transform, false);
        hombro.transform.localPosition = new Vector3(x, 1.15f, 0.02f);
        hombro.transform.localRotation = Quaternion.Euler(30, 0, 0);
        Parte(hombro, PrimitiveType.Capsule, "Brazo", new Vector3(0, -0.26f, 0), new Vector3(0.11f, 0.28f, 0.11f), ropa * 0.9f);
        Parte(hombro, PrimitiveType.Sphere, "Mano", new Vector3(0, -0.56f, 0), new Vector3(0.09f, 0.1f, 0.09f), piel);
        return hombro.transform;
    }

    private GameObject Parte(GameObject padre, PrimitiveType tipo, string nombre, Vector3 pos, Vector3 escala, Color color)
    {
        var go = GameObject.CreatePrimitive(tipo);
        go.name = nombre;
        go.transform.SetParent(padre.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = escala;
        go.GetComponent<Renderer>().material.color = color;
        var col = go.GetComponent<Collider>();
        if (col != null) Object.Destroy(col);
        return go;
    }

    private void Letrero(string texto, Vector3 pos)
    {
        var fondo = Cubo("FondoLetrero", pos + new Vector3(0, 0, 0.01f), new Vector3(3.6f, 0.45f, 0.03f), UIFactory.Hex("#123C68"));
        var go = new GameObject("TextoLetrero");
        go.transform.SetParent(raiz.transform, false);
        go.transform.localPosition = pos + new Vector3(0, 0, -0.03f);
        var tm = go.AddComponent<TextMesh>();
        tm.text = texto;
        tm.font = UIFactory.Fuente;
        tm.fontSize = 60;
        tm.characterSize = 0.035f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        go.GetComponent<MeshRenderer>().material = UIFactory.Fuente.material;
    }
}
