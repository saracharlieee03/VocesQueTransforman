// ─────────────────────────────────────────────────────────────
// UIFactory.cs
// Funciones de ayuda para crear la interfaz desde el código.
//
// Las posiciones usan coordenadas de 0 a 1 dentro del contenedor:
//   x0, y0 = esquina inferior izquierda
//   x1, y1 = esquina superior derecha
//
// Fuentes personalizadas (opcional): pon archivos .ttf en
//   Assets/Resources/Fuentes/Titulo.ttf  → títulos
//   Assets/Resources/Fuentes/Texto.ttf   → textos y botones
// Si no existen, se usa la fuente que trae Unity.
// ─────────────────────────────────────────────────────────────
using System;
using UnityEngine;
using UnityEngine.UI;

public static class UIFactory
{
    // ── Paleta sobria (inspirada en interfaces de juegos narrativos) ──
    public static readonly Color Fondo = Hex("#0F1418");
    public static readonly Color PanelOscuro = new Color(0.086f, 0.11f, 0.133f, 0.94f);
    public static readonly Color PanelMedio = Hex("#1D2733");
    public static readonly Color PanelResalte = Hex("#2A3A4D");
    public static readonly Color Borde = Hex("#2E3842");
    public static readonly Color TextoClaro = Hex("#E8E4DC");
    public static readonly Color TextoSuave = Hex("#BAC2CA");
    public static readonly Color Acento = Hex("#5B9BE6");
    public static readonly Color AcentoOscuro = Hex("#2F6DB5");
    public static readonly Color Alerta = Hex("#E07A6E");
    public static readonly Color Medio = Hex("#E2C26B");
    public static readonly Color Bien = Hex("#79C08F");
    public static readonly Color Transparente = new Color(0, 0, 0, 0);

    // Se ejecuta en cada clic de botón (lo usa el audio para el sonido de clic)
    public static Action AlHacerClic;

    private static Font fuenteTexto, fuenteTitulo, fuenteNegrita;
    private static Sprite degradadoIzq, degradadoAbajo;

    public static Font Fuente
    {
        get
        {
            if (fuenteTexto == null)
            {
                fuenteTexto = Resources.Load<Font>("Fuentes/Texto");
                if (fuenteTexto == null) fuenteTexto = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (fuenteTexto == null) fuenteTexto = Font.CreateDynamicFontFromOSFont("Arial", 24);
            }
            return fuenteTexto;
        }
    }

    // Versión seminegrita real (se ve mejor que la negrita simulada)
    public static Font FuenteNegrita
    {
        get
        {
            if (fuenteNegrita == null)
            {
                fuenteNegrita = Resources.Load<Font>("Fuentes/Negrita");
                if (fuenteNegrita == null) fuenteNegrita = Fuente;
            }
            return fuenteNegrita;
        }
    }

    public static Font FuenteTitulo
    {
        get
        {
            if (fuenteTitulo == null)
            {
                fuenteTitulo = Resources.Load<Font>("Fuentes/Titulo");
                if (fuenteTitulo == null) fuenteTitulo = Fuente;
            }
            return fuenteTitulo;
        }
    }

    public static Color Hex(string hex)
    {
        Color c;
        if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out c)) return c;
        return Color.gray;
    }

    public static Color ConAlfa(Color c, float a) { c.a = a; return c; }

    public static void Ubicar(RectTransform rt, float x0, float y0, float x1, float y1)
    {
        rt.anchorMin = new Vector2(x0, y0);
        rt.anchorMax = new Vector2(x1, y1);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static RectTransform Panel(Transform padre, Color color, float x0, float y0, float x1, float y1, string nombre = "Panel")
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        var rt = go.GetComponent<RectTransform>();
        Ubicar(rt, x0, y0, x1, y1);
        if (color.a > 0f)
        {
            var img = go.AddComponent<Image>();
            img.color = color;
        }
        return rt;
    }

    // Línea delgada (separadores y bordes)
    public static void Linea(Transform padre, Color color, float x0, float y0, float x1, float y1)
    {
        var p = Panel(padre, color, x0, y0, x1, y1, "Linea");
        p.GetComponent<Image>().raycastTarget = false;
    }

    // Degradado oscuro de izquierda a derecha (para leer texto sobre la escena 3D)
    public static void DegradadoIzquierda(Transform padre, float ancho, float alfa)
    {
        DegradadoIzquierda(padre, 0f, ancho, alfa);
    }

    public static void DegradadoIzquierda(Transform padre, float desde, float hasta, float alfa)
    {
        if (degradadoIzq == null) degradadoIzq = CrearDegradado(true);
        var p = Panel(padre, Transparente, desde, 0, hasta, 1, "Degradado");
        var img = p.gameObject.AddComponent<Image>();
        img.sprite = degradadoIzq;
        img.color = ConAlfa(Fondo, alfa);
        img.raycastTarget = false;
    }

    public static void DegradadoAbajo(Transform padre, float alto, float alfa)
    {
        if (degradadoAbajo == null) degradadoAbajo = CrearDegradado(false);
        var p = Panel(padre, Transparente, 0, 0, 1, alto, "DegradadoAbajo");
        var img = p.gameObject.AddComponent<Image>();
        img.sprite = degradadoAbajo;
        img.color = ConAlfa(Fondo, alfa);
        img.raycastTarget = false;
    }

    private static Sprite CrearDegradado(bool horizontal)
    {
        int n = 256;
        var tex = new Texture2D(horizontal ? n : 1, horizontal ? 1 : n, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)(n - 1);
            float a = Mathf.SmoothStep(1f, 0f, t);   // opaco en un extremo, transparente en el otro
            if (horizontal) tex.SetPixel(i, 0, new Color(1, 1, 1, a));
            else tex.SetPixel(0, i, new Color(1, 1, 1, a));
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
    }

    // Texto que se ajusta solo para no salirse del recuadro
    public static Text Texto(Transform padre, string contenido, int tamano, Color color,
                             float x0, float y0, float x1, float y1,
                             TextAnchor alineacion = TextAnchor.UpperLeft, FontStyle estilo = FontStyle.Normal,
                             bool titulo = false)
    {
        var go = new GameObject("Texto", typeof(RectTransform));
        go.transform.SetParent(padre, false);
        Ubicar(go.GetComponent<RectTransform>(), x0, y0, x1, y1);
        var t = go.AddComponent<Text>();
        bool negrita = estilo == FontStyle.Bold && FuenteNegrita != Fuente;
        t.font = titulo ? FuenteTitulo : (negrita ? FuenteNegrita : Fuente);
        t.text = contenido;
        t.fontSize = tamano;
        t.color = color;
        t.alignment = alineacion;
        t.fontStyle = (titulo || negrita) ? (estilo == FontStyle.Italic ? FontStyle.Italic : FontStyle.Normal) : estilo;
        t.lineSpacing = 1.1f;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = Mathf.Min(18, tamano);
        t.resizeTextMaxSize = tamano;
        t.supportRichText = true;
        t.raycastTarget = false;
        return t;
    }

    // Botón con fondo
    public static Button Boton(Transform padre, string etiqueta, float x0, float y0, float x1, float y1,
                               Action accion, Color fondo, Color colorTexto, int tamano = 26,
                               TextAnchor alineacion = TextAnchor.MiddleCenter)
    {
        var go = new GameObject("Boton", typeof(RectTransform));
        go.transform.SetParent(padre, false);
        Ubicar(go.GetComponent<RectTransform>(), x0, y0, x1, y1);
        var img = go.AddComponent<Image>();
        img.color = fondo;
        var b = go.AddComponent<Button>();
        var colores = b.colors;
        colores.normalColor = Color.white;
        colores.highlightedColor = new Color(1.3f, 1.25f, 1.15f);
        colores.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        colores.selectedColor = Color.white;
        colores.disabledColor = new Color(1, 1, 1, 0.35f);
        b.colors = colores;
        if (accion != null) b.onClick.AddListener(() => { if (AlHacerClic != null) AlHacerClic(); accion(); });

        var t = Texto(go.transform, etiqueta, tamano, colorTexto, 0, 0, 1, 1, alineacion);
        var rt = t.GetComponent<RectTransform>();
        rt.offsetMin = new Vector2(22, 8);
        rt.offsetMax = new Vector2(-22, -8);
        return b;
    }

    public static Button BotonPrincipal(Transform padre, string etiqueta, float x0, float y0, float x1, float y1, Action accion)
    {
        var b = Boton(padre, etiqueta, x0, y0, x1, y1, accion, Acento, Color.white, 26);
        var t = b.GetComponentInChildren<Text>();
        t.font = FuenteNegrita;
        return b;
    }

    public static Button BotonSecundario(Transform padre, string etiqueta, float x0, float y0, float x1, float y1, Action accion)
    {
        return Boton(padre, etiqueta, x0, y0, x1, y1, accion, PanelResalte, TextoClaro, 24);
    }

    // Botón de solo texto, como las opciones de un menú de videojuego.
    // Al pasar el mouse, el texto cambia al color de acento.
    public static Button Enlace(Transform padre, string etiqueta, float x0, float y0, float x1, float y1,
                                Action accion, int tamano = 34, TextAnchor alineacion = TextAnchor.MiddleLeft)
    {
        var t = Texto(padre, etiqueta, tamano, Color.white, x0, y0, x1, y1, alineacion, FontStyle.Normal, true);
        t.raycastTarget = true;
        t.resizeTextForBestFit = false;
        var b = t.gameObject.AddComponent<Button>();
        b.targetGraphic = t;
        var colores = b.colors;
        colores.normalColor = TextoClaro;
        colores.highlightedColor = Acento;
        colores.selectedColor = TextoClaro;
        colores.pressedColor = AcentoOscuro;
        colores.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.5f);
        colores.fadeDuration = 0.08f;
        b.colors = colores;
        if (accion != null) b.onClick.AddListener(() => { if (AlHacerClic != null) AlHacerClic(); accion(); });
        return b;
    }

    // Campo donde el jugador puede escribir
    public static InputField Campo(Transform padre, string sugerencia, float x0, float y0, float x1, float y1, bool variasLineas)
    {
        var go = new GameObject("Campo", typeof(RectTransform));
        go.transform.SetParent(padre, false);
        Ubicar(go.GetComponent<RectTransform>(), x0, y0, x1, y1);
        var img = go.AddComponent<Image>();
        img.color = PanelMedio;
        var campo = go.AddComponent<InputField>();

        var texto = Texto(go.transform, "", 22, TextoClaro, 0, 0, 1, 1, variasLineas ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft);
        texto.resizeTextForBestFit = false;
        texto.supportRichText = false;
        var rtT = texto.GetComponent<RectTransform>();
        rtT.offsetMin = new Vector2(16, 10);
        rtT.offsetMax = new Vector2(-16, -10);

        var marca = Texto(go.transform, sugerencia, 22, TextoSuave, 0, 0, 1, 1,
                          variasLineas ? TextAnchor.UpperLeft : TextAnchor.MiddleLeft, FontStyle.Italic);
        marca.resizeTextForBestFit = false;
        var rtM = marca.GetComponent<RectTransform>();
        rtM.offsetMin = new Vector2(16, 10);
        rtM.offsetMax = new Vector2(-16, -10);

        campo.textComponent = texto;
        campo.placeholder = marca;
        campo.caretColor = Acento;
        campo.selectionColor = ConAlfa(Acento, 0.35f);
        campo.lineType = variasLineas ? InputField.LineType.MultiLineNewline : InputField.LineType.SingleLine;
        campo.characterLimit = variasLineas ? 600 : 40;
        return campo;
    }

    // Panel sólido a la izquierda con un borde suave: el texto se lee bien sobre la escena 3D
    public static void PanelLateral(Transform padre, float ancho)
    {
        Panel(padre, ConAlfa(Fondo, 0.96f), 0, 0, ancho, 1, "PanelLateral").GetComponent<Image>().raycastTarget = false;
        DegradadoIzquierda(padre, ancho, ancho + 0.12f, 0.96f);
    }

    // Barra horizontal de progreso (0 a 1)
    public static void Barra(Transform padre, float valor, Color color, float x0, float y0, float x1, float y1)
    {
        Panel(padre, PanelMedio, x0, y0, x1, y1, "BarraFondo");
        if (valor > 0.001f) Panel(padre, color, x0, y0, x0 + (x1 - x0) * Mathf.Clamp01(valor), y1, "BarraValor");
    }

    public static void Limpiar(Transform contenedor)
    {
        for (int i = contenedor.childCount - 1; i >= 0; i--)
            UnityEngine.Object.Destroy(contenedor.GetChild(i).gameObject);
    }
}
