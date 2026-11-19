using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public enum WeatherKind { Sereno, Neve, Pioggia }

/// <summary>
/// Meteo: sereno, neve o pioggia. Cambia da solo ogni tanto (o con il tasto M), con una transizione morbida.
/// Regola le particelle di neve e pioggia e l'aspetto delle nuvole; "Overcast" (0-1) viene letto dal ciclo
/// giorno/notte per ingrigire la luce e nascondere sole, luna e aurora.
/// Neve e pioggia cadono su due piani: quello davanti si ferma su terreno, casse, piattaforme e personaggio;
/// quello dietro si ferma anche sui tetti delle case. Finche' il livello e' sporco il cielo resta cupo e piove
/// o nevica piu' spesso (clearBias, impostato da WorldMood).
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
    [Tooltip("Piano davanti al giocatore")]
    public ParticleSystem snow;
    public ParticleSystem rain;
    [Tooltip("Piano dietro: si ferma anche sui tetti")]
    public ParticleSystem snowBack;
    public ParticleSystem rainBack;
    public float snowRate = 60f;
    public float rainRate = 320f;
    [Range(0f, 1f)] public float backShare = 0.45f;

    [Header("Legame con la pulizia")]
    [Tooltip("0 = livello sporco (cielo cupo, brutto tempo frequente), 1 = pulito (quasi sempre sereno)")]
    [Range(0f, 1f)] public float clearBias = 1f;
    [Tooltip("Quanto resta coperto il cielo a livello sporco, anche senza pioggia")]
    [Range(0f, 1f)] public float gloomWhenDirty = 0.55f;
    [Tooltip("Livelli fisici dei profili (tetti, cabine) che fermano solo pioggia e neve: non urtano nient'altro")]
    public int[] weatherOnlyLayers;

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
        if (weatherOnlyLayers != null)
        {
            foreach (int layer in weatherOnlyLayers)
            {
                if (layer < 0 || layer > 31) continue;
                for (int other = 0; other < 32; other++) Physics2D.IgnoreLayerCollision(layer, other, true);
            }
        }
        SnowAmount = current == WeatherKind.Neve ? 1f : 0f;
        RainAmount = current == WeatherKind.Pioggia ? 1f : 0f;
        Overcast = ComputeOvercast();
        timer = Random.Range(durationRange.x, durationRange.y);
        int n = clouds != null ? clouds.Length : 0;
        cloudBaseAlpha = new float[n];
        for (int i = 0; i < n; i++) cloudBaseAlpha[i] = clouds[i] != null ? clouds[i].color.a : 1f;
        ApplyParticles();
    }

    void Start()
    {
        // le particelle partono da qui: con i sotto-emettitori (schizzi) "Play On Awake" non e' affidabile
        StartPlaying(snow);
        StartPlaying(snowBack);
        StartPlaying(rain);
        StartPlaying(rainBack);
    }

    static void StartPlaying(ParticleSystem particles)
    {
        if (particles != null && !particles.isPlaying) particles.Play(true);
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
        Overcast = ComputeOvercast();
        ApplyParticles();
        ApplyClouds();
    }

    float ComputeOvercast()
    {
        float gloom = (1f - Mathf.Clamp01(clearBias)) * gloomWhenDirty;
        return Mathf.Max(Mathf.Max(SnowAmount * 0.8f, RainAmount), gloom);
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

    /// <summary>Sceglie il prossimo meteo: piu' il livello e' pulito, piu' e' probabile il sereno.</summary>
    void ChangeRandom()
    {
        float bias = Mathf.Clamp01(clearBias);
        float[] weight = new float[3];
        weight[(int)WeatherKind.Sereno] = 0.15f + 1.9f * bias;
        weight[(int)WeatherKind.Neve] = 0.75f - 0.25f * bias;
        weight[(int)WeatherKind.Pioggia] = 1.1f - 0.85f * bias;
        weight[(int)current] = 0f;
        float roll = Random.value * (weight[0] + weight[1] + weight[2]);
        int pick = 0;
        for (int i = 0; i < 3; i++)
        {
            pick = i;
            if (weight[i] <= 0f) continue;
            roll -= weight[i];
            if (roll <= 0f) break;
        }
        if (pick == (int)current) pick = (pick + 1) % 3;
        Set((WeatherKind)pick);
    }

    void ApplyParticles()
    {
        SetRate(snow, snowRate * SnowAmount * (snowBack != null ? 1f - backShare : 1f));
        SetRate(snowBack, snowRate * SnowAmount * backShare);
        SetRate(rain, rainRate * RainAmount * (rainBack != null ? 1f - backShare : 1f));
        SetRate(rainBack, rainRate * RainAmount * backShare);
    }

    static void SetRate(ParticleSystem particles, float rate)
    {
        if (particles == null) return;
        ParticleSystem.EmissionModule e = particles.emission;
        e.rateOverTime = rate;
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
