using UnityEngine;

/// <summary>
/// Sfondo in parallasse: factor = 1 resta incollato alla camera (cielo), factor = 0 e' fermo nel mondo.
/// Opzionali: lenta oscillazione (aurora boreale) e scorrimento continuo con ritorno (nuvole).
/// </summary>
[DefaultExecutionOrder(100)]
public class ParallaxLayer : MonoBehaviour
{
    public Transform cameraTransform;
    public Vector2 factor = new Vector2(0.5f, 0.5f);

    [Header("Oscillazione (aurora)")]
    public Vector2 driftAmplitude = Vector2.zero;
    public float driftSpeed = 0f;
    [Range(0f, 1f)] public float alphaPulse = 0f;

    [Header("Scorrimento continuo (nuvole)")]
    [Tooltip("Unita' al secondo; 0 = fermo")]
    public float scrollSpeed = 0f;
    [Tooltip("Larghezza del giro: oltre questa distanza lo sprite rientra dal lato opposto")]
    public float wrapWidth = 0f;
    public float scrollOffset = 0f;

    /// <summary>Trasparenza imposta da altri script (es. l'aurora sparisce di giorno).</summary>
    [HideInInspector] public float alphaMultiplier = 1f;

    Vector3 origin;
    Vector3 cameraOrigin;
    SpriteRenderer spriteRenderer;
    float baseAlpha = 1f;
    float phase;
    bool drivesAlpha;

    void Awake()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        origin = transform.position;
        if (cameraTransform != null) cameraOrigin = cameraTransform.position;
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null) baseAlpha = spriteRenderer.color.a;
        phase = Mathf.Abs(origin.x * 0.37f + origin.y * 0.11f);
    }

    void LateUpdate()
    {
        if (cameraTransform == null) return;
        Vector3 delta = cameraTransform.position - cameraOrigin;
        Vector3 p = origin;
        p.x += delta.x * factor.x;
        p.y += delta.y * factor.y;

        float pulse = 1f;
        if (driftSpeed > 0f)
        {
            float t = Time.time * driftSpeed + phase;
            p.x += Mathf.Sin(t) * driftAmplitude.x;
            p.y += Mathf.Sin(t * 0.63f + 1.3f) * driftAmplitude.y;
            if (alphaPulse > 0f) pulse = 1f - alphaPulse * (0.5f + 0.5f * Mathf.Sin(t * 1.7f));
        }
        if (wrapWidth > 0f)
        {
            // posizione relativa alla camera, fatta girare in un intervallo largo wrapWidth
            float relative = (origin.x - cameraOrigin.x) + Time.time * scrollSpeed + scrollOffset - delta.x * (1f - factor.x);
            p.x = cameraTransform.position.x + Mathf.Repeat(relative + wrapWidth * 0.5f, wrapWidth) - wrapWidth * 0.5f;
        }
        transform.position = p;

        if (alphaPulse > 0f || !Mathf.Approximately(alphaMultiplier, 1f)) drivesAlpha = true;
        if (drivesAlpha && spriteRenderer != null)
        {
            Color c = spriteRenderer.color;
            c.a = baseAlpha * alphaMultiplier * pulse;
            spriteRenderer.color = c;
        }
    }
}
