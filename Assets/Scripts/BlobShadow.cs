using UnityEngine;

/// <summary>
/// Ombra morbida ai piedi del personaggio: resta sul terreno sotto di lui e si restringe quando salta.
/// </summary>
[DefaultExecutionOrder(60)]
public class BlobShadow : MonoBehaviour
{
    public Collider2D source;
    public SpriteRenderer spriteRenderer;
    public float maxDistance = 7f;
    [Range(0f, 1f)] public float opacity = 0.75f;
    public float minScale = 0.45f;

    readonly RaycastHit2D[] hits = new RaycastHit2D[6];

    void Reset()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        if (source == null || spriteRenderer == null) return;

        float feetY = source.bounds.min.y;
        float x = source.bounds.center.x;
        int count = source.Raycast(Vector2.down, hits, maxDistance);
        bool found = false;
        float groundY = 0f;
        for (int i = 0; i < count; i++)
        {
            Collider2D c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            float y = hits[i].point.y;
            if (y > feetY + 0.05f) continue;
            if (!found || y > groundY) { groundY = y; found = true; }
        }

        spriteRenderer.enabled = found;
        if (!found) return;

        float t = Mathf.Clamp01((feetY - groundY) / maxDistance);
        float scale = Mathf.Lerp(1f, minScale, Mathf.Sqrt(t));
        transform.position = new Vector3(x, groundY + 0.03f, transform.position.z);
        Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        transform.localScale = new Vector3(scale / Mathf.Max(Mathf.Abs(parentScale.x), 0.0001f), scale / Mathf.Max(Mathf.Abs(parentScale.y), 0.0001f), 1f);
        Color col = spriteRenderer.color;
        col.a = opacity * Mathf.Lerp(1f, 0.3f, t);
        spriteRenderer.color = col;
    }
}
