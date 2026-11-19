using UnityEngine;

/// <summary>
/// Ombra morbida ai piedi di un personaggio: resta sul terreno (o sulla piattaforma) sotto di lui e si restringe quando salta.
/// Cerca il terreno con un raggio verso il basso; i corpi che si muovono per conto loro (il giocatore) vengono ignorati.
/// </summary>
[DefaultExecutionOrder(60)]
public class BlobShadow : MonoBehaviour
{
    [Tooltip("Il personaggio a cui appartiene l'ombra (posizione = piedi)")]
    public Transform target;
    public SpriteRenderer spriteRenderer;
    [Tooltip("Livelli fisici considerati terreno")]
    public LayerMask groundMask = 1;
    public float maxDistance = 7f;
    [Range(0f, 1f)] public float opacity = 0.75f;
    public float minScale = 0.45f;

    readonly RaycastHit2D[] hits = new RaycastHit2D[8];
    ContactFilter2D filter;

    void Awake()
    {
        filter = new ContactFilter2D();
        filter.useTriggers = false;
        filter.SetLayerMask(groundMask);
    }

    void Reset()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        target = transform.parent;
    }

    void LateUpdate()
    {
        if (target == null || spriteRenderer == null) return;
        float feetY = target.position.y;
        float x = target.position.x;
        int count = Physics2D.Raycast(new Vector2(x, feetY + 0.35f), Vector2.down, filter, hits, maxDistance + 0.35f);
        bool found = false;
        float groundY = 0f;
        for (int i = 0; i < count; i++)
        {
            Collider2D c = hits[i].collider;
            if (c == null || c.isTrigger) continue;
            Rigidbody2D body = c.attachedRigidbody;
            if (body != null && body.bodyType == RigidbodyType2D.Dynamic) continue;
            float y = hits[i].point.y;
            if (y > feetY + 0.08f) continue;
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
