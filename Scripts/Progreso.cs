// ─────────────────────────────────────────────────────────────
// Progreso.cs
// Guarda en el computador (con PlayerPrefs):
//   - las opciones del juego (volumen, voces, velocidad del texto)
//   - el resultado de cada nivel, para el informe final
// ─────────────────────────────────────────────────────────────
using System;
using UnityEngine;

[Serializable]
public class Resultado
{
    public string id;               // id del caso
    public int porcentaje;
    public string cierre;
    public int[] pasos;             // número de paso de cada decisión que vio el jugador (según su camino)
    public int[] elecciones;        // opción elegida en cada decisión (índice original)
    public string[] argumentos;     // lo que escribió el jugador
    public int[] plan;              // acciones elegidas en el plan
    public string fecha;
}

public static class Progreso
{
    // ── Opciones ────────────────────────────────────────────
    public static float VolMusica
    {
        get { return PlayerPrefs.GetFloat("vol_musica", 0.7f); }
        set { PlayerPrefs.SetFloat("vol_musica", Mathf.Clamp01(value)); }
    }
    public static float VolEfectos
    {
        get { return PlayerPrefs.GetFloat("vol_efectos", 0.8f); }
        set { PlayerPrefs.SetFloat("vol_efectos", Mathf.Clamp01(value)); }
    }
    public static float VolVoces
    {
        get { return PlayerPrefs.GetFloat("vol_voces", 0.9f); }
        set { PlayerPrefs.SetFloat("vol_voces", Mathf.Clamp01(value)); }
    }
    public static bool VozSintetica
    {
        get { return PlayerPrefs.GetInt("voz_sintetica", 1) == 1; }
        set { PlayerPrefs.SetInt("voz_sintetica", value ? 1 : 0); }
    }
    // 0 = lenta, 1 = normal, 2 = rápida, 3 = instantánea
    public static int VelocidadTexto
    {
        get { return PlayerPrefs.GetInt("vel_texto", 1); }
        set { PlayerPrefs.SetInt("vel_texto", Mathf.Clamp(value, 0, 3)); }
    }
    public static bool TodoDesbloqueado
    {
        get { return PlayerPrefs.GetInt("desbloquear", 0) == 1; }
        set { PlayerPrefs.SetInt("desbloquear", value ? 1 : 0); }
    }
    public static string Nombre
    {
        get { return PlayerPrefs.GetString("nombre", ""); }
        set { PlayerPrefs.SetString("nombre", value); }
    }

    // ── Resultados ──────────────────────────────────────────
    public static void Guardar(Resultado r)
    {
        PlayerPrefs.SetString("res_" + r.id, JsonUtility.ToJson(r));
        if (r.porcentaje > Mejor(r.id)) PlayerPrefs.SetInt("mejor_" + r.id, r.porcentaje);
        PlayerPrefs.Save();
    }

    public static Resultado Cargar(string id)
    {
        string json = PlayerPrefs.GetString("res_" + id, "");
        if (string.IsNullOrEmpty(json)) return null;
        try { return JsonUtility.FromJson<Resultado>(json); }
        catch { return null; }
    }

    public static int Mejor(string id) { return PlayerPrefs.GetInt("mejor_" + id, -1); }
    public static bool Completado(string id) { return PlayerPrefs.HasKey("res_" + id); }

    public static void Borrar(CaseInfo[] casos)
    {
        foreach (var c in casos)
        {
            PlayerPrefs.DeleteKey("res_" + c.id);
            PlayerPrefs.DeleteKey("mejor_" + c.id);
        }
        PlayerPrefs.Save();
    }
}
