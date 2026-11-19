using UnityEngine;

/// <summary>
/// L'aria del posto: vento, pioggia, mare e il motore della barca, come sottofondi che si alzano e si abbassano da soli.
/// La pioggia segue il meteo, il vento cresce con neve e cielo coperto, il mare si sente al porto e sulla costa.
/// </summary>
public class Ambience : MonoBehaviour
{
    [Range(0f, 1f)] public float volume = 0.35f;
    public AudioClip wind;
    public AudioClip rain;
    public AudioClip sea;
    public AudioClip boat;

    public WeatherSystem weather;
    public OpeningCutscene opening;
    public Transform listener;
    [Tooltip("Il mare si sente bene fino a questa x (il porto)...")]
    public float harbourUntilX = 34f;
    [Tooltip("...e di nuovo da questa x in poi (la costa)")]
    public float coastFromX = 126f;

    AudioSource windSource, rainSource, seaSource, boatSource;

    void Awake()
    {
        windSource = NewSource(wind);
        rainSource = NewSource(rain);
        seaSource = NewSource(sea);
        boatSource = NewSource(boat);
    }

    AudioSource NewSource(AudioClip clip)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = true;
        source.clip = clip;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    void Start()
    {
        foreach (AudioSource source in new AudioSource[] { windSource, rainSource, seaSource, boatSource })
            if (source.clip != null) source.Play();
    }

    void Update()
    {
        float dt = Time.deltaTime;
        float rainAmount = weather != null ? weather.RainAmount : 0f;
        float snowAmount = weather != null ? weather.SnowAmount : 0f;
        float overcast = weather != null ? weather.Overcast : 0f;
        float x = listener != null ? listener.position.x : 0f;
        float nearSea = Mathf.Max(1f - Mathf.Clamp01((x - harbourUntilX) / 12f), Mathf.Clamp01((x - coastFromX) / 10f));
        bool sailing = opening != null && opening.Sailing;

        Set(rainSource, rainAmount * 0.85f, dt);
        Set(windSource, 0.22f + 0.40f * snowAmount + 0.18f * overcast, dt);
        Set(seaSource, 0.15f + 0.60f * nearSea, dt);
        Set(boatSource, sailing ? 0.55f : 0f, dt);
    }

    void Set(AudioSource source, float level, float dt)
    {
        if (source == null) return;
        source.volume = Mathf.MoveTowards(source.volume, volume * Mathf.Clamp01(level), dt * 0.35f);
    }
}
