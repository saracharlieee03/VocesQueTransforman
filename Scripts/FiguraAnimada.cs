// ─────────────────────────────────────────────────────────────
// FiguraAnimada.cs
// Da vida a los personajes hechos con figuras simples:
//   - respiran y parpadean todo el tiempo
//   - cuando hablan: mueven la boca, la cabeza y hacen gestos
//     con las manos
// RoomBuilder agrega este componente a cada persona.
// ─────────────────────────────────────────────────────────────
using UnityEngine;

public class FiguraAnimada : MonoBehaviour
{
    public Transform cabeza, boca, cuerpo, hombroIzq, hombroDer, ojoIzq, ojoDer;

    private bool hablando;
    private float fase, gesto, apertura, proximoParpadeo, finParpadeo;
    private Vector3 escalaBoca, escalaCuerpo, escalaOjo;
    private Quaternion rotIzq, rotDer;

    private void Start()
    {
        fase = Random.Range(0f, 10f);
        if (boca != null) escalaBoca = boca.localScale;
        if (cuerpo != null) escalaCuerpo = cuerpo.localScale;
        if (ojoIzq != null) escalaOjo = ojoIzq.localScale;
        if (hombroIzq != null) rotIzq = hombroIzq.localRotation;
        if (hombroDer != null) rotDer = hombroDer.localRotation;
        proximoParpadeo = Time.time + Random.Range(1f, 4f);
    }

    public void Hablar(bool si) { hablando = si; }

    private void Update()
    {
        float t = Time.time + fase;
        float dt = Time.deltaTime;

        // Respiración
        if (cuerpo != null)
            cuerpo.localScale = new Vector3(escalaCuerpo.x, escalaCuerpo.y * (1f + Mathf.Sin(t * 1.6f) * 0.018f), escalaCuerpo.z);

        // Parpadeo cada pocos segundos
        if (ojoIzq != null && ojoDer != null)
        {
            if (Time.time > proximoParpadeo) { finParpadeo = Time.time + 0.12f; proximoParpadeo = Time.time + Random.Range(2.5f, 5f); }
            float y = Time.time < finParpadeo ? 0.15f : 1f;
            ojoIzq.localScale = new Vector3(escalaOjo.x, escalaOjo.y * y, escalaOjo.z);
            ojoDer.localScale = ojoIzq.localScale;
        }

        // Cabeza: asiente y gira un poco al hablar; se mueve apenas al escuchar
        if (cabeza != null)
        {
            float asiente = hablando ? Mathf.Sin(t * 4.8f) * 4.5f : Mathf.Sin(t * 0.7f) * 1.5f;
            float giro = hablando ? Mathf.Sin(t * 1.9f) * 7f : Mathf.Sin(t * 0.35f) * 4f;
            float inclina = hablando ? Mathf.Sin(t * 1.3f) * 3f : 0f;
            cabeza.localRotation = Quaternion.Euler(asiente, giro, inclina);
        }

        // Boca: se abre y se cierra mientras habla
        if (boca != null)
        {
            float objetivo = hablando ? Mathf.Abs(Mathf.Sin(t * 11f)) * 0.7f + Mathf.Abs(Mathf.Sin(t * 6.7f)) * 0.5f : 0f;
            apertura = Mathf.Lerp(apertura, objetivo, dt * 18f);
            boca.localScale = new Vector3(escalaBoca.x, escalaBoca.y * (0.35f + apertura * 2.2f), escalaBoca.z);
        }

        // Manos: gestos al hablar
        gesto = Mathf.Lerp(gesto, hablando ? 1f : 0f, dt * 3f);
        if (hombroDer != null)
        {
            float ola = Mathf.Sin(t * 2.4f) * 0.5f + 0.5f;
            hombroDer.localRotation = rotDer * Quaternion.Euler(40f * gesto * ola, 0f, 18f * gesto * ola);
        }
        if (hombroIzq != null)
        {
            float ola = Mathf.Sin(t * 1.7f + 1.3f) * 0.5f + 0.5f;
            hombroIzq.localRotation = rotIzq * Quaternion.Euler(25f * gesto * ola, 0f, -12f * gesto * ola);
        }
    }
}
