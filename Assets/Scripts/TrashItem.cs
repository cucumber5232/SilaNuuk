using System.Collections;
using UnityEngine;

/// <summary>
/// Un rifiuto abbandonato. Con E il pescatore lo raccoglie e lo mette nel sacco (se c'e' posto);
/// conta come "pulito" solo quando il sacco viene svuotato in un cassonetto.
/// </summary>
public class TrashItem : Interactable
{
    public SpriteRenderer spriteRenderer;
    [Tooltip("Alone tenue che aiuta a notare il rifiuto")]
    public SpriteRenderer glow;
    public float pulseSpeed = 2.4f;

    bool taken;
    float phase;
    float glowAlpha = 0.2f;

    void Reset()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void Start()
    {
        phase = transform.position.x * 1.7f;
        if (glow != null) glowAlpha = glow.color.a;
        if (CleanupManager.Instance != null) CleanupManager.Instance.RegisterTrash(transform.position.x);
    }

    void Update()
    {
        if (taken || glow == null) return;
        Color c = glow.color;
        c.a = glowAlpha * (0.55f + 0.45f * Mathf.Sin(Time.time * pulseSpeed + phase));
        glow.color = c;
    }

    public override bool Available(PlayerInteractor who)
    {
        return !taken;
    }

    public override string Prompt(PlayerInteractor who)
    {
        return who.HasRoom ? "Raccogli" : "Sacco pieno: cerca un cassonetto";
    }

    public override void Use(PlayerInteractor who)
    {
        if (taken || !who.TryPickUp(transform.position.x)) return;
        taken = true;
        Sfx.Pickup();
        StartCoroutine(IntoTheSack(who.transform));
    }

    IEnumerator IntoTheSack(Transform carrier)
    {
        if (glow != null) glow.enabled = false;
        Vector3 from = transform.position;
        Vector3 startScale = transform.localScale;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.2f;
            Vector3 to = carrier != null ? carrier.position + new Vector3(0f, 0.75f, 0f) : from + Vector3.up;
            float k = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(from, to, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 0.35f;
            transform.position = p;
            transform.localScale = startScale * Mathf.Lerp(1f, 0.35f, k);
            yield return null;
        }
        Destroy(gameObject);
    }
}
