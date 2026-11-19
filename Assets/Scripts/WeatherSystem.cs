using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum WeatherKind { Sereno, Neve, Pioggia }

/// <summary>
/// Meteo: sereno, neve o pioggia. Cambia da solo ogni tanto (o con il tasto M), con una transizione morbida.
/// Regola le particelle di neve e pioggia e l'aspetto delle nuvole; "Overcast" (0-1) viene letto dal ciclo
/// giorno/notte per ingrigire la luce e nascondere sole, luna e aurora.
/// </summary>
[DefaultExecutionOrder(-60)]
public class WeatherSystem : MonoBehaviour
{
    public WeatherKind current = WeatherKind.Sereno;
    [Tooltip("Se attivo il meteo cambia da solo")]
    public bool autoChange = true;
    [Tooltip("Durata minima e massima di ogni fase (secondi)")]
    public Vector2 durationRange = new Vector2(40f, 80f);
    public float transitionSeconds = 6f;

    [Header("Particelle")]
    public ParticleSystem snow;
    public ParticleSystem rain;
    public float snowRate = 60f;
    public float rainRate = 320f;

    [Header("Nuvole")]
    public SpriteRenderer[] clouds;
    [Range(0f, 1f)] public float clearCloudAlpha = 0.55f;
    public Color stormCloudColor = new Color(0.60f, 0.64f, 0.72f, 1f);

    public DayNightCycle cycle;

    /// <summary>0 = cielo sereno, 1 = coperto.</summary>
    public float Overcast { get; private set; }
    public float SnowAmount { get; private set; }
    public float RainAmount { get; private set; }

    float timer;
    float[] cloudBaseAlpha;

    public string Label
    {
        get
        {
            switch (current)
            {
                case WeatherKind.Neve: return "Neve";
                case WeatherKind.Pioggia: return "Pioggia";
                default: return "Sereno";
            }
        }
    }

    void Awake()
    {
        SnowAmount = current == WeatherKind.Neve ? 1f : 0f;
        RainAmount = current == WeatherKind.Pioggia ? 1f : 0f;
        Overcast = Mathf.Max(SnowAmount * 0.8f, RainAmount);
        timer = Random.Range(durationRange.x, durationRange.y);
        int n = clouds != null ? clouds.Length : 0;
        cloudBaseAlpha = new float[n];
        for (int i = 0; i < n; i++) cloudBaseAlpha[i] = clouds[i] != null ? clouds[i].color.a : 1f;
        ApplyParticles();
    }

    void Update()
    {
        if (NextPressed()) Next();
        if (autoChange)
        {
            timer -= Time.deltaTime;
            if (timer <= 0f) ChangeRandom();
        }

        float step = transitionSeconds > 0.01f ? Time.deltaTime / transitionSeconds : 1f;
        SnowAmount = Mathf.MoveTowards(SnowAmount, current == WeatherKind.Neve ? 1f : 0f, step);
        RainAmount = Mathf.MoveTowards(RainAmount, current == WeatherKind.Pioggia ? 1f : 0f, step);
        Overcast = Mathf.Max(SnowAmount * 0.8f, RainAmount);
        ApplyParticles();
        ApplyClouds();
    }

    /// <summary>Passa al meteo successivo (Sereno, Neve, Pioggia).</summary>
    public void Next()
    {
        Set((WeatherKind)(((int)current + 1) % 3));
    }

    public void Set(WeatherKind kind)
    {
        current = kind;
        timer = Random.Range(durationRange.x, durationRange.y);
    }

    void ChangeRandom()
    {
        int next = (int)current + Random.Range(1, 3);
        Set((WeatherKind)(next % 3));
    }

    void ApplyParticles()
    {
        if (snow != null)
        {
            ParticleSystem.EmissionModule e = snow.emission;
            e.rateOverTime = snowRate * SnowAmount;
        }
        if (rain != null)
        {
            ParticleSystem.EmissionModule e = rain.emission;
            e.rateOverTime = rainRate * RainAmount;
        }
    }

    void ApplyClouds()
    {
        if (clouds == null) return;
        Color tint = cycle != null ? cycle.CurrentTint : Color.white;
        Color baseColor = tint * Color.Lerp(Color.white, stormCloudColor, Overcast);
        float alpha = Mathf.Lerp(clearCloudAlpha, 1f, Overcast);
        for (int i = 0; i < clouds.Length; i++)
        {
            if (clouds[i] == null) continue;
            Color c = baseColor;
            c.a = cloudBaseAlpha[i] * alpha;
            clouds[i].color = c;
        }
    }

    static bool NextPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.M);
#endif
    }
}
