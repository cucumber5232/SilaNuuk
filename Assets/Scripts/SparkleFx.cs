using UnityEngine;

/// <summary>
/// Una scintilla di pulito: sale, pulsa e svanisce. Viene creata da CleanupManager.Sparkle.
/// </summary>
public class SparkleFx : MonoBehaviour
{
    SpriteRenderer spriteRenderer;
    Vector3 origin;
    float delay;
    float life = 0.7f;
    float t;

    public void Begin(SpriteRenderer renderer, float startDelay, float seconds)
    {
        spriteRenderer = renderer;
        delay = startDelay;
        life = Mathf.Max(0.1f, seconds);
        origin = transform.position;
        if (spriteRenderer != null) spriteRenderer.enabled = false;
    }

    void Update()
    {
        if (spriteRenderer == null) { Destroy(gameObject); return; }
        delay -= Time.deltaTime;
        if (delay > 0f) return;
        spriteRenderer.enabled = true;
        t += Time.deltaTime / life;
        if (t >= 1f) { Destroy(gameObject); return; }
        float k = Mathf.Sin(t * Mathf.PI);
        transform.position = origin + Vector3.up * (0.45f * t);
        float scale = k > 0.66f ? 1f : (k > 0.33f ? 0.75f : 0.5f);
        transform.localScale = new Vector3(scale, scale, 1f);
        Color c = spriteRenderer.color;
        c.a = Mathf.Clamp01(k * 1.4f);
        spriteRenderer.color = c;
    }
}
