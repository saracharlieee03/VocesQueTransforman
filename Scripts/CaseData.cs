// ─────────────────────────────────────────────────────────────
// CaseData.cs
// Define CÓMO están organizados los datos de cada caso.
// Los textos reales están en Assets/Resources/casos.json.
// Unity lee ese archivo y lo convierte en estos objetos.
// ─────────────────────────────────────────────────────────────
using System;

[Serializable]
public class CaseCollection
{
    public CaseInfo[] casos;          // Los cinco casos del juego
}

[Serializable]
public class CaseInfo
{
    public string id;                 // Identificador corto, por ejemplo "samuel"
    public int nivel;                 // 1 = más fácil ... 5 = más difícil
    public int numeroDecisiones;      // decisiones que verá el jugador en cualquier camino
    public string titulo;             // Nombre que aparece en el menú
    public string area;               // Área de intervención de Trabajo Social
    public string lugar;              // Texto del letrero de la sala
    public string colorPared;         // Color de las paredes, formato "#RRGGBB"
    public string[] objetos;          // Objetos extra en la sala: "pizarra", "camilla", "mapa", "carteles", "mesa"
    public string aviso;              // Aviso de contenido (puede estar vacío)
    public string introduccion;       // Texto corto que se muestra antes de entrar a la sala
    public string[] claves;           // Datos clave del caso (viñetas en la presentación)
    public string objetivo;           // Objetivo del jugador en una frase
    public Pagina[] expediente;       // Páginas del expediente
    public Personaje[] personajes;    // Personas que aparecen en la sala
    public Paso[] pasos;              // Diálogos y decisiones, en orden
    public string planPregunta;       // Instrucción para armar el plan de intervención
    public int planMaximo;            // Cuántas acciones puede elegir el jugador
    public PlanAccion[] plan;         // Acciones disponibles para el plan
    public string cierreProtector;    // Texto final si el resultado es alto
    public string cierreParcial;      // Texto final si el resultado es medio
    public string cierreRiesgo;       // Texto final si el resultado es bajo
}

[Serializable]
public class Pagina
{
    public string titulo;
    public string texto;
}

[Serializable]
public class Personaje
{
    public string id;                 // Se usa en los diálogos para saber quién habla
    public string nombre;             // Nombre visible
    public string colorRopa;          // "#RRGGBB"
    public string colorPiel;          // "#RRGGBB"
    public string colorPelo;          // "#RRGGBB"
    public float altura;              // 1 = adulto, 0.85 = adolescente, 0.75 = niño
    public string voz;                // "mujer" o "hombre" (para la voz sintética)
    public int tono;                  // -30 a 30: más grave o más aguda
    public int velocidad;             // -5 a 5: más lenta o más rápida
    public int silla;                 // 0 izquierda, 1 centro, 2 derecha, 3 extra, -1 = habla por teléfono
}

[Serializable]
public class Paso
{
    public string tipo;               // "dialogo" o "decision"
    public string condicion;          // el paso solo aparece si se cumple (ver Linea.condicion)
    public string grupo;              // decisiones alternativas: solo se muestra una por grupo
    public Linea[] lineas;            // Para "dialogo": las frases en orden
    public string personaje;          // Para "decision": con quién estás hablando
    public string titulo;             // Para "decision": nombre del momento
    public string pregunta;           // Para "decision": la pregunta
    public string pista;              // Para "decision": ayuda (solo en niveles fáciles)
    public string competencia;        // Para "decision": competencia que se evalúa
    public string aprendizaje;        // Para "decision": idea clave que se muestra en la retroalimentación
    public Opcion[] opciones;         // Para "decision": tres opciones
}

[Serializable]
public class Linea
{
    public string quien;              // id del personaje, "jugador" o "narrador"
    public string texto;
    public string condicion;          // "" siempre; prev_alta, prev_media, prev_baja, prev_no_alta,
                                      // prev_no_baja (según la decisión anterior); confianza_alta, confianza_baja
}

[Serializable]
public class Opcion
{
    public string texto;              // Lo que el jugador elige
    public int puntos;                // 15 alta pertinencia, 5-8 media, 0-3 baja
    public Linea[] respuesta;         // Lo que dicen los personajes justo después de elegir esta opción
    public string reaccion;           // Resumen de la consecuencia (para la retroalimentación)
    public string explicacion;        // Criterio profesional (retroalimentación)
}

[Serializable]
public class PlanAccion
{
    public string texto;
    public bool pertinente;           // true si es una acción adecuada para el caso
    public string explicacion;
}
