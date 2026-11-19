using System.Collections;
using UnityEngine;

/// <summary>
/// Un vecchio fusto arrugginito: troppo pesante per il sacco, va spinto camminandogli contro fino al cassone di raccolta.
/// Quando entra nel cassone conta come lavoro fatto.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PushableWaste : Interactable
{
    public SpriteRenderer spriteRenderer;

    Rigidbody2D body;
    bool collected;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
    }

    void Start()
    {
        if (CleanupManager.Instance != null) CleanupManager.Instance.RegisterJob(transform.position.x);
    }

    public override bool ShowKey { get { return false; } }

    public override bool Available(PlayerInteractor who)
    {
        return !collected;
    }

    public override string Prompt(PlayerInteractor who)
    {
        ScrapSkip skip = ScrapSkip.Nearest(transform.position);
        if (skip == null) return "Spingi il fusto";
        return skip.transform.position.x > transform.position.x ? "Spingi il fusto nel cassone  >" : "<  Spingi il fusto nel cassone";
    }

    void FixedUpdate()
    {
        if (collected) return;
        Vector2 v = body.linearVelocity;
        if (Mathf.Abs(v.y) < 0.6f) Sfx.Roll(Mathf.InverseLerp(0.3f, 3.5f, Mathf.Abs(v.x)));
        ScrapSkip skip = ScrapSkip.Nearest(transform.position);
        if (skip == null) return;
        Vector2 d = skip.transform.position - transform.position;
        if (Mathf.Abs(d.x) < skip.halfWidth && Mathf.Abs(d.y) < 1.2f) StartCoroutine(Into(skip));
    }

    IEnumerator Into(ScrapSkip skip)
    {
        collected = true;
        body.simulated = false;
        Vector3 from = transform.position;
        Vector3 to = skip.transform.position + new Vector3(0f, 0.45f, 0f);
        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime / 0.35f;
            float k = Mathf.Clamp01(t);
            Vector3 p = Vector3.Lerp(from, to, k);
            p.y += Mathf.Sin(k * Mathf.PI) * 0.7f;
            transform.position = p;
            if (spriteRenderer != null)
            {
                Color c = spriteRenderer.color;
                c.a = 1f - k * k;
                spriteRenderer.color = c;
            }
            yield return null;
        }
        skip.Pop();
        Sfx.BarrelIn();
        if (CleanupManager.Instance != null) CleanupManager.Instance.Cleaned(to + new Vector3(0f, 0.4f, 0f));
        Destroy(gameObject);
    }
}
