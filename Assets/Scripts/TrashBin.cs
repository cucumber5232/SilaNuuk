using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cassonetto: con E il pescatore ci svuota il sacco. Solo qui i rifiuti raccolti contano davvero come tolti di mezzo.
/// </summary>
public class TrashBin : Interactable
{
    float pop;
    Vector3 baseScale = Vector3.one;

    void Awake()
    {
        baseScale = transform.localScale;
    }

    public override bool Available(PlayerInteractor who)
    {
        return who.Carried > 0;
    }

    public override string Prompt(PlayerInteractor who)
    {
        return "Butta i rifiuti (" + who.Carried + ")";
    }

    public override void Use(PlayerInteractor who)
    {
        List<float> origins = who.Empty();
        if (origins.Count == 0) return;
        pop = 1f;
        Sfx.Bin();
        if (CleanupManager.Instance != null) CleanupManager.Instance.Dispose(origins, transform.position + new Vector3(0f, 1.0f, 0f));
    }

    void Update()
    {
        if (pop <= 0f) return;
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 4f);
        float k = Mathf.Sin(pop * Mathf.PI);
        transform.localScale = new Vector3(baseScale.x * (1f + 0.14f * k), baseScale.y * (1f - 0.12f * k), baseScale.z);
    }
}
