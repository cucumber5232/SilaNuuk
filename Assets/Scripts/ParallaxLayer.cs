using UnityEngine;

/// <summary>
/// Sfondo in parallasse: factor = 1 resta incollato alla camera (cielo), factor = 0 e' fermo nel mondo.
/// Opzionale: una lenta oscillazione (usata dall'aurora boreale).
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

    Vector3 origin;
    Vector3 cameraOrigin;
    SpriteRenderer spriteRenderer;
    float baseAlpha = 1f;
    float phase;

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

        if (driftSpeed > 0f)
        {
            float t = Time.time * driftSpeed + phase;
            p.x += Mathf.Sin(t) * driftAmplitude.x;
            p.y += Mathf.Sin(t * 0.63f + 1.3f) * driftAmplitude.y;
            if (alphaPulse > 0f && spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = baseAlpha * (1f - alphaPulse * (0.5f + 0.5f * Mathf.Sin(t * 1.7f)));
                spriteRenderer.color = c;
            }
        }
        transform.position = p;
    }
}
