using System.Collections;
using UnityEngine;

/// <summary>
/// Un rifiuto da raccogliere. Basta passarci sopra: il pescatore lo mette nel sacco e il contatore sale.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class TrashItem : MonoBehaviour
{
    public SpriteRenderer spriteRenderer;
    [Tooltip("Alone tenue che lo rende visibile anche di notte (facoltativo)")]
    public SpriteRenderer glow;
    public float bobHeight = 0.06f;
    public float bobSpeed = 2.4f;

    bool collected;
    Vector3 basePosition;
    float phase;
    float glowAlpha;

    void Reset()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        basePosition = transform.position;
        phase = basePosition.x * 1.7f;
        if (glow != null) glowAlpha = glow.color.a;
        if (CleanupManager.Instance != null) CleanupManager.Instance.Register(this);
    }

    void Update()
    {
        if (collected) return;
        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * bobSpeed + phase);
        transform.position = basePosition + new Vector3(0f, wave * bobHeight, 0f);
        if (glow != null)
        {
            Color c = glow.color;
            c.a = glowAlpha * (0.55f + 0.45f * wave);
            glow.color = c;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (collected) return;
        if (other.GetComponentInParent<PlayerController2D>() == null) return;
        collected = true;
        if (CleanupManager.Instance != null) CleanupManager.Instance.Collect(this);
        StartCoroutine(Vanish());
    }

    IEnumerator Vanish()
    {
        Collider2D trigger = GetComponent<Collider2D>();
        if (trigger != null) trigger.enabled = false;
        if (glow != null) glow.enabled = false;
        Vector3 startScale = transform.localScale;
        Color startColor = spriteRenderer != null ? spriteRenderer.color : Color.white;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.22f;
            transform.localScale = startScale * (1f + 0.5f * t);
            transform.position += Vector3.up * (Time.deltaTime * 1.6f);
            if (spriteRenderer != null)
            {
                Color c = startColor;
                c.a = Mathf.Clamp01(1f - t);
                spriteRenderer.color = c;
            }
            yield return null;
        }
        Destroy(gameObject);
    }
}
