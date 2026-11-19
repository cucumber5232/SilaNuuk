using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cassone di raccolta: i fusti arrugginiti spinti fin qui dentro vengono portati via.
/// </summary>
public class ScrapSkip : MonoBehaviour
{
    public static readonly List<ScrapSkip> All = new List<ScrapSkip>();

    [Tooltip("Meta' della larghezza utile del cassone (unita')")]
    public float halfWidth = 0.95f;

    float pop;
    Vector3 baseScale = Vector3.one;

    void Awake() { baseScale = transform.localScale; }
    void OnEnable() { if (!All.Contains(this)) All.Add(this); }
    void OnDisable() { All.Remove(this); }

    /// <summary>Il cassone sobbalza quando ci cade dentro qualcosa.</summary>
    public void Pop() { pop = 1f; }

    void Update()
    {
        if (pop <= 0f) return;
        pop = Mathf.MoveTowards(pop, 0f, Time.deltaTime * 4f);
        float k = Mathf.Sin(pop * Mathf.PI);
        transform.localScale = new Vector3(baseScale.x * (1f + 0.06f * k), baseScale.y * (1f - 0.08f * k), baseScale.z);
    }

    /// <summary>Il cassone piu' vicino a un punto (null se non ce ne sono).</summary>
    public static ScrapSkip Nearest(Vector2 from)
    {
        ScrapSkip best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < All.Count; i++)
        {
            if (All[i] == null) continue;
            float d = Mathf.Abs(All[i].transform.position.x - from.x);
            if (d < bestDistance) { bestDistance = d; best = All[i]; }
        }
        return best;
    }
}
