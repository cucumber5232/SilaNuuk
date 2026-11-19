using UnityEngine;

/// <summary>
/// La musica: un'unica frase calma divisa in quattro strati che suonano sempre insieme, a tempo.
/// All'inizio si sente solo un bordone spoglio e ovattato; man mano che Nuuk viene pulita entrano gli accordi,
/// poi l'arpeggio, infine la melodia, e il suono si fa piu' aperto e luminoso. A mondo pulito suona tutto.
/// Va messo su un oggetto a parte: il filtro passa-basso agisce su tutti gli AudioSource dello stesso oggetto.
/// </summary>
public class MusicDirector : MonoBehaviour
{
    [Range(0f, 1f)] public float volume = 0.30f;
    public AudioClip drone;
    public AudioClip pad;
    public AudioClip pluck;
    public AudioClip bells;
    public CleanupManager cleanup;
    [Tooltip("Quanto in fretta la musica segue la pulizia (frazione al secondo)")]
    public float followSpeed = 0.08f;
    [Tooltip("Taglio del filtro a mondo sporco e a mondo pulito (Hz)")]
    public Vector2 cutoff = new Vector2(650f, 9000f);

    /// <summary>La pulizia come la "sente" la musica, 0-1.</summary>
    public float Mood { get; private set; }

    readonly AudioSource[] layers = new AudioSource[4];
    AudioLowPassFilter filter;

    void Awake()
    {
        AudioClip[] clips = { drone, pad, pluck, bells };
        for (int i = 0; i < layers.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.clip = clips[i];
            source.spatialBlend = 0f;
            source.volume = 0f;
            layers[i] = source;
        }
        filter = gameObject.AddComponent<AudioLowPassFilter>();      // dopo le sorgenti: agisce su tutte
        filter.cutoffFrequency = cutoff.x;
    }

    void Start()
    {
        // tutti gli strati partono nello stesso istante, cosi' restano a tempo
        double when = AudioSettings.dspTime + 0.4;
        foreach (AudioSource source in layers)
            if (source.clip != null) source.PlayScheduled(when);
        Apply(10f);
    }

    void Update()
    {
        float target = cleanup != null ? cleanup.Progress : 0f;
        Mood = Mathf.MoveTowards(Mood, target, Time.deltaTime * followSpeed);
        Apply(Time.deltaTime);
    }

    /// <summary>Volume desiderato (0-1) di uno strato per una certa pulizia.</summary>
    public static float LayerLevel(int layer, float mood)
    {
        switch (layer)
        {
            case 0: return Mathf.Lerp(0.90f, 0.55f, mood);
            case 1: return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.03f, 0.28f, mood));
            case 2: return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 0.60f, mood));
            default: return Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.60f, 0.93f, mood));
        }
    }

    void Apply(float dt)
    {
        for (int i = 0; i < layers.Length; i++)
            if (layers[i] != null)
                layers[i].volume = Mathf.MoveTowards(layers[i].volume, volume * LayerLevel(i, Mood), dt * 0.5f);
        if (filter != null) filter.cutoffFrequency = Mathf.Lerp(cutoff.x, cutoff.y, Mathf.Pow(Mood, 0.7f));
    }
}
