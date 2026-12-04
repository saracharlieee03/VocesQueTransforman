// ─────────────────────────────────────────────────────────────
// ModeloAnimado.cs
// Anima a un personaje de Mixamo: pose sentada en reposo y
// animación de hablar cuando le toca su turno en el diálogo.
//
// Usa el sistema "Playables" de Unity, que permite reproducir
// animaciones sin crear un Animator Controller a mano.
// Las animaciones se cargan desde:
//   Assets/Resources/Animaciones/Sentado.fbx
//   Assets/Resources/Animaciones/Hablando.fbx
// ─────────────────────────────────────────────────────────────
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

public class ModeloAnimado : MonoBehaviour
{
    private PlayableGraph grafo;
    private AnimationMixerPlayable mezclador;
    private AnimationClipPlayable reposo, habla;
    private AnimationClip clipReposo, clipHabla;
    private bool tieneHabla;
    private float peso;          // 0 = reposo, 1 = hablando
    private float objetivo;

    public void Iniciar(AnimationClip sentado, AnimationClip hablando)
    {
        if (sentado == null) sentado = hablando;
        if (sentado == null) return;
        clipReposo = sentado;
        clipHabla = hablando;
        tieneHabla = hablando != null && hablando != sentado;

        var animator = GetComponent<Animator>();
        if (animator == null) animator = gameObject.AddComponent<Animator>();
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;

        grafo = PlayableGraph.Create("Animacion_" + name);
        grafo.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var salida = AnimationPlayableOutput.Create(grafo, "Salida", animator);

        mezclador = AnimationMixerPlayable.Create(grafo, tieneHabla ? 2 : 1);
        salida.SetSourcePlayable(mezclador);

        reposo = AnimationClipPlayable.Create(grafo, sentado);
        reposo.SetApplyFootIK(false);
        reposo.SetTime(Random.Range(0f, sentado.length));   // para que no todos se muevan igual
        grafo.Connect(reposo, 0, mezclador, 0);
        mezclador.SetInputWeight(0, 1f);

        if (tieneHabla)
        {
            habla = AnimationClipPlayable.Create(grafo, hablando);
            habla.SetApplyFootIK(false);
            grafo.Connect(habla, 0, mezclador, 1);
            mezclador.SetInputWeight(1, 0f);
        }
        grafo.Play();
    }

    // true mientras el personaje habla
    public void Hablar(bool si)
    {
        objetivo = si ? 1f : 0f;
    }

    private void Update()
    {
        if (!grafo.IsValid()) return;

        // Repetir las animaciones en bucle
        Repetir(reposo, clipReposo);
        if (tieneHabla) Repetir(habla, clipHabla);

        // Pasar suavemente de reposo a hablar
        if (tieneHabla)
        {
            peso = Mathf.MoveTowards(peso, objetivo, Time.deltaTime * 3f);
            mezclador.SetInputWeight(0, 1f - peso);
            mezclador.SetInputWeight(1, peso);
        }
    }

    private static void Repetir(AnimationClipPlayable p, AnimationClip c)
    {
        if (!p.IsValid() || c == null || c.length <= 0f) return;
        double t = p.GetTime();
        if (t >= c.length) p.SetTime(t % c.length);
    }

    private void OnDestroy()
    {
        if (grafo.IsValid()) grafo.Destroy();
    }
}
