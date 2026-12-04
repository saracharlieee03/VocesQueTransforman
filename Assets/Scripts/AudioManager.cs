// ─────────────────────────────────────────────────────────────
// AudioManager.cs
// Música, sonido ambiente, efectos de interfaz y voces.
//
// Archivos opcionales (si existen, se usan en lugar de los
// sonidos generados por código):
//   Assets/Resources/Audio/musica_menu.(mp3|wav|ogg)
//   Assets/Resources/Audio/ambiente_<id del caso>   ej: ambiente_samuel
//   Assets/Resources/Voces/<id del caso>/<paso>_<linea>   ej: Voces/samuel/2_0.wav
//
// Si una línea no tiene archivo de voz y estás en Windows, el
// juego puede leerla con una voz sintética del sistema.
// ─────────────────────────────────────────────────────────────
using System;
using System.Diagnostics;
using System.Text;
using UnityEngine;
using Debug = UnityEngine.Debug;

public class AudioManager : MonoBehaviour
{
    private AudioSource musica, ambiente, efectos, voz;
    private AudioClip clipClic, clipPapel, clipDecision, padGenerado, salaGenerada;
    private Process motorVoz;          // PowerShell que queda abierto con la voz de Windows lista
    private float hablaHasta;          // hasta cuándo se considera que la voz sintética está hablando
    private float objetivoMusica, objetivoAmbiente;

    public void Iniciar()
    {
        musica = Fuente(true);
        ambiente = Fuente(true);
        efectos = Fuente(false);
        voz = Fuente(false);

        clipClic = GenerarClic();
        clipPapel = GenerarPapel();
        clipDecision = GenerarDecision();
        AplicarVolumenes();
        IniciarMotorVoz();   // se prepara desde el inicio para que la primera frase no tarde
    }

    private AudioSource Fuente(bool bucle)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.playOnAwake = false;
        s.loop = bucle;
        s.spatialBlend = 0f;
        return s;
    }

    public void AplicarVolumenes()
    {
        efectos.volume = Progreso.VolEfectos;
        voz.volume = Progreso.VolVoces;
    }

    private void Update()
    {
        // Transiciones suaves de volumen
        float v = Time.unscaledDeltaTime * 0.8f;
        musica.volume = Mathf.MoveTowards(musica.volume, objetivoMusica * Progreso.VolMusica, v);
        ambiente.volume = Mathf.MoveTowards(ambiente.volume, objetivoAmbiente * Progreso.VolEfectos, v);
        if (musica.volume <= 0.001f && objetivoMusica == 0f && musica.isPlaying) musica.Stop();
        if (ambiente.volume <= 0.001f && objetivoAmbiente == 0f && ambiente.isPlaying) ambiente.Stop();
    }

    // ── Música y ambiente ───────────────────────────────────
    public void MusicaMenu()
    {
        var clip = Resources.Load<AudioClip>("Audio/musica_menu");
        if (clip == null)
        {
            if (padGenerado == null) padGenerado = GenerarPad();
            clip = padGenerado;
        }
        if (musica.clip != clip || !musica.isPlaying) { musica.clip = clip; musica.volume = 0f; musica.Play(); }
        objetivoMusica = 0.55f;
        objetivoAmbiente = 0f;
    }

    public void AmbienteCaso(string id)
    {
        var clip = Resources.Load<AudioClip>("Audio/ambiente_" + id);
        if (clip == null)
        {
            if (salaGenerada == null) salaGenerada = GenerarSala();
            clip = salaGenerada;
        }
        if (ambiente.clip != clip || !ambiente.isPlaying) { ambiente.clip = clip; ambiente.volume = 0f; ambiente.Play(); }
        objetivoAmbiente = 0.6f;

        var musicaCaso = Resources.Load<AudioClip>("Audio/musica_caso");
        if (musicaCaso != null)
        {
            if (musica.clip != musicaCaso || !musica.isPlaying) { musica.clip = musicaCaso; musica.Play(); }
            objetivoMusica = 0.25f;
        }
        else objetivoMusica = 0.12f;   // el tema del menú queda muy bajo de fondo
    }

    // ── Efectos ─────────────────────────────────────────────
    public void Clic() { if (efectos != null) efectos.PlayOneShot(clipClic, 0.5f); }
    public void Papel() { if (efectos != null) efectos.PlayOneShot(clipPapel, 0.7f); }
    public void Decision() { if (efectos != null) efectos.PlayOneShot(clipDecision, 0.45f); }

    // ── Voces ───────────────────────────────────────────────
    // true mientras suena una voz (grabada o sintética)
    public bool Hablando
    {
        get
        {
            if (voz != null && voz.isPlaying) return true;
            return Time.time < hablaHasta;
        }
    }

    // clave: "<paso>_<linea>" para diálogos, "<paso>_r<opción>_<linea>" para respuestas a una opción
    public static string RutaVoz(string idCaso, string clave)
    {
        return "Voces/" + idCaso + "/" + clave;
    }

    public void Decir(string idCaso, string clave, Personaje quien, string texto)
    {
        Callar();
        if (Progreso.VolVoces <= 0.01f) return;

        var grabada = Resources.Load<AudioClip>(RutaVoz(idCaso, clave));
        if (grabada != null) { voz.clip = grabada; voz.Play(); return; }

        if (Progreso.VozSintetica && VozWindowsDisponible) DecirConWindows(texto, quien);
    }

    public void Callar()
    {
        if (voz != null) voz.Stop();
        hablaHasta = 0f;
        Enviar("STOP");
    }

    public static bool VozWindowsDisponible
    {
        get
        {
            return Application.platform == RuntimePlatform.WindowsEditor ||
                   Application.platform == RuntimePlatform.WindowsPlayer;
        }
    }

    // ── Voz sintética de Windows ────────────────────────────
    // Se abre UN solo PowerShell al inicio, con las voces en español cargadas.
    // Cada frase se le envía por una línea de texto, así suena de inmediato.
    private void IniciarMotorVoz()
    {
        if (!VozWindowsDisponible || !Progreso.VozSintetica) return;
        try { if (motorVoz != null && !motorVoz.HasExited) return; } catch { }

        const string script =
            "$ErrorActionPreference='SilentlyContinue';" +
            "Add-Type -AssemblyName System.Speech;" +
            "$s = New-Object System.Speech.Synthesis.SpeechSynthesizer;" +
            "$v = @($s.GetInstalledVoices() | ForEach-Object { $_.VoiceInfo } | Where-Object { $_.Culture.Name -like 'es*' });" +
            "while ($true) {" +
            "  $l = [Console]::In.ReadLine();" +
            "  if ($l -eq $null) { break };" +
            "  $s.SpeakAsyncCancelAll();" +
            "  $n = 0; while ($s.State -eq 'Speaking' -and $n -lt 40) { Start-Sleep -Milliseconds 10; $n++ };" +
            "  if ($l -eq 'STOP' -or $v.Count -eq 0) { continue };" +
            "  $p = $l.Split('|');" +
            "  $g = @($v | Where-Object { $_.Gender -eq $p[0] });" +
            "  try { if ($g.Count -gt 0) { $s.SelectVoice($g[0].Name) } else { $s.SelectVoice($v[0].Name) } } catch { };" +
            "  $s.Rate = [int]$p[1]; $s.Volume = [int]$p[3];" +
            "  $t = [Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($p[4]));" +
            "  $x = \"<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='es-MX'><prosody pitch='\" + $p[2] + \"%'>\" + [Security.SecurityElement]::Escape($t) + '</prosody></speak>';" +
            "  try { $s.SpeakSsmlAsync($x) | Out-Null } catch { $s.SpeakAsync($t) | Out-Null }" +
            "}";
        try
        {
            string codificado = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            var info = new ProcessStartInfo("powershell.exe",
                "-NoProfile -NonInteractive -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + codificado)
            {
                CreateNoWindow = true,
                UseShellExecute = false,
                RedirectStandardInput = true
            };
            motorVoz = Process.Start(info);
            if (motorVoz != null) motorVoz.StandardInput.AutoFlush = true;
        }
        catch (Exception e)
        {
            Debug.LogWarning("No se pudo iniciar la voz de Windows: " + e.Message);
            motorVoz = null;
        }
    }

    private void Enviar(string linea)
    {
        try
        {
            if (motorVoz != null && !motorVoz.HasExited) motorVoz.StandardInput.WriteLine(linea);
        }
        catch { motorVoz = null; }
    }

    private void DecirConWindows(string texto, Personaje p)
    {
        try { if (motorVoz == null || motorVoz.HasExited) IniciarMotorVoz(); } catch { IniciarMotorVoz(); }
        string genero = (p != null && p.voz == "hombre") ? "Male" : "Female";
        int tono = p != null ? p.tono : 0;
        int velocidad = p != null ? Mathf.Clamp(p.velocidad, -5, 5) : 0;
        int volumen = Mathf.RoundToInt(Progreso.VolVoces * 100f);
        string tonoTexto = (tono >= 0 ? "+" : "") + tono;
        string base64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(texto));
        Enviar(genero + "|" + velocidad + "|" + tonoTexto + "|" + volumen + "|" + base64);
        // Duración aproximada, para que el personaje mueva la boca mientras habla
        hablaHasta = Time.time + 0.5f + texto.Length * 0.065f * (1f - velocidad * 0.06f);
    }

    private void CerrarMotorVoz()
    {
        try
        {
            if (motorVoz != null && !motorVoz.HasExited)
            {
                motorVoz.StandardInput.Close();
                motorVoz.Kill();
            }
        }
        catch { }
        motorVoz = null;
    }

    private void OnApplicationQuit() { CerrarMotorVoz(); }
    private void OnDestroy() { CerrarMotorVoz(); }

    // ═════════════════════════════════════════════════════════
    // SONIDOS GENERADOS POR CÓDIGO
    // ═════════════════════════════════════════════════════════
    private const int Frecuencia = 22050;

    private static AudioClip Crear(string nombre, float[] datos)
    {
        var c = AudioClip.Create(nombre, datos.Length, 1, Frecuencia, false);
        c.SetData(datos, 0);
        return c;
    }

    // Tema del menú: acordes suaves y lentos (La menor, Fa, Do, Sol), 32 segundos en bucle
    private static AudioClip GenerarPad()
    {
        float dur = 32f;
        int n = (int)(dur * Frecuencia);
        var d = new float[n];
        float[][] acordes =
        {
            new[] { 110.00f, 220.00f, 261.63f, 329.63f },   // La menor
            new[] { 87.31f, 174.61f, 220.00f, 261.63f },    // Fa
            new[] { 65.41f, 196.00f, 261.63f, 329.63f },    // Do
            new[] { 98.00f, 196.00f, 246.94f, 293.66f },    // Sol
        };
        float tramo = dur / acordes.Length;
        for (int a = 0; a < acordes.Length; a++)
        {
            float inicio = a * tramo - 1.5f;          // se superponen para que suene continuo
            float fin = (a + 1) * tramo + 1.5f;
            int i0 = Mathf.Max(0, (int)(inicio * Frecuencia));
            int i1 = Mathf.Min(n, (int)(fin * Frecuencia));
            for (int i = i0; i < i1; i++)
            {
                double t = i / (double)Frecuencia;
                float local = (float)(t - inicio);
                float env = Mathf.Clamp01(local / 3f) * Mathf.Clamp01((fin - (float)t) / 3f);
                double s = 0;
                for (int k = 0; k < acordes[a].Length; k++)
                {
                    double f = acordes[a][k];
                    double amp = k == 0 ? 0.55 : 0.3;
                    s += amp * Math.Sin(2 * Math.PI * f * t);
                    s += amp * 0.6 * Math.Sin(2 * Math.PI * f * 1.003 * t + k);   // leve desafinación: sonido más cálido
                    s += amp * 0.15 * Math.Sin(2 * Math.PI * f * 2 * t);
                }
                d[i] += (float)s * env * 0.06f;
            }
        }
        // Una nota aguda ocasional, muy suave
        float[] notas = { 659.25f, 523.25f, 587.33f, 493.88f };
        for (int a = 0; a < 4; a++)
        {
            int i0 = (int)((a * tramo + 2.5f) * Frecuencia);
            for (int i = 0; i < Frecuencia * 3 && i0 + i < n; i++)
            {
                float t = i / (float)Frecuencia;
                d[i0 + i] += Mathf.Sin(2 * Mathf.PI * notas[a] * t) * Mathf.Exp(-t * 1.6f) * 0.05f;
            }
        }
        return Crear("TemaMenu", d);
    }

    // Ruido de fondo de una sala (aire acondicionado, ciudad lejana), 8 segundos en bucle
    private static AudioClip GenerarSala()
    {
        int n = 8 * Frecuencia;
        var d = new float[n];
        var r = new System.Random(7);
        float marron = 0f;
        for (int i = 0; i < n; i++)
        {
            float blanco = (float)(r.NextDouble() * 2 - 1);
            marron = (marron + 0.02f * blanco) / 1.02f;
            d[i] = marron * 0.9f;
        }
        int f = Frecuencia / 2;   // fundido en los extremos para que el bucle no haga clic
        for (int i = 0; i < f; i++)
        {
            float g = i / (float)f;
            d[i] *= g;
            d[n - 1 - i] *= g;
        }
        return Crear("Sala", d);
    }

    private static AudioClip GenerarClic()
    {
        int n = (int)(0.035f * Frecuencia);
        var d = new float[n];
        var r = new System.Random(3);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Frecuencia;
            float env = Mathf.Exp(-t * 180f);
            d[i] = (Mathf.Sin(2 * Mathf.PI * 1400f * t) * 0.6f + (float)(r.NextDouble() * 2 - 1) * 0.25f) * env * 0.5f;
        }
        return Crear("Clic", d);
    }

    private static AudioClip GenerarPapel()
    {
        int n = (int)(0.22f * Frecuencia);
        var d = new float[n];
        var r = new System.Random(5);
        float prev = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            float blanco = (float)(r.NextDouble() * 2 - 1);
            prev = prev * 0.6f + blanco * 0.4f;      // ruido filtrado: suena a hoja
            float env = Mathf.Sin(Mathf.PI * t) * (0.6f + 0.4f * Mathf.Sin(t * 40f));
            d[i] = prev * env * 0.35f;
        }
        return Crear("Papel", d);
    }

    // Sonido neutro al confirmar una decisión (no indica si fue buena o mala)
    private static AudioClip GenerarDecision()
    {
        int n = (int)(0.6f * Frecuencia);
        var d = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)Frecuencia;
            float a = Mathf.Sin(2 * Mathf.PI * 392f * t) * Mathf.Exp(-t * 5f);
            float b = t > 0.09f ? Mathf.Sin(2 * Mathf.PI * 523.25f * (t - 0.09f)) * Mathf.Exp(-(t - 0.09f) * 5f) : 0f;
            d[i] = (a + b) * 0.22f;
        }
        return Crear("Decision", d);
    }
}
