using UnityEngine;

/// <summary>
/// Il suono delle lettere che compaiono: un "tock" morbido e profondo per ogni carattere, come una tastiera ben
/// lubrificata sentita da vicino. Sceglie ogni volta una variante diversa, con piccole differenze di tono e volume,
/// cosi' il ritmo non suona meccanico. Punti e virgole hanno un colpo piu' basso.
/// I suoni sono in Assets/Audio (generati da Tools/ArtGenerator/gen_audio.py) e si possono sostituire.
/// </summary>
public class TypeSound : MonoBehaviour
{
    public static TypeSound Instance { get; private set; }

    [Tooltip("Varianti del colpo normale")]
    public AudioClip[] clips = new AudioClip[0];
    [Tooltip("Varianti piu' basse, per la punteggiatura")]
    public AudioClip[] lowClips = new AudioClip[0];
    [Range(0f, 1f)] public float volume = 0.6f;
    [Tooltip("Variazione casuale del tono (0.06 = 6% in su o in giu')")]
    public float pitchJitter = 0.06f;
    [Tooltip("Quanti colpi possono sovrapporsi")]
    public int voices = 5;

    /// <summary>Quanti colpi sono stati suonati finora (utile per le prove).</summary>
    public int Played { get; private set; }

    AudioSource[] sources;
    int next;
    AudioClip lastClip;

    void Awake()
    {
        Instance = this;
        sources = new AudioSource[Mathf.Max(1, voices)];
        for (int i = 0; i < sources.Length; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;       // suono "in cuffia", non nello spazio della scena
            sources[i] = source;
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    /// <summary>Suona i colpi delle lettere di text da from (compresa) a to (esclusa).</summary>
    public void Letters(string text, int from, int to, float gain)
    {
        if (string.IsNullOrEmpty(text)) return;
        to = Mathf.Min(to, text.Length);
        from = Mathf.Max(from, to - 3);       // mai piu' di tre colpi nello stesso istante
        for (int i = Mathf.Max(0, from); i < to; i++) Letter(text[i], gain);
    }

    /// <summary>Suona il colpo di un carattere (gli spazi sono muti).</summary>
    public void Letter(char c, float gain)
    {
        if (char.IsWhiteSpace(c) || sources == null) return;
        bool punctuation = c == '.' || c == ',' || c == ';' || c == ':' || c == '!' || c == '?';
        AudioClip[] pool = punctuation && lowClips != null && lowClips.Length > 0 ? lowClips : clips;
        if (pool == null || pool.Length == 0) return;
        AudioClip clip = pool[Random.Range(0, pool.Length)];
        if (clip == lastClip && pool.Length > 1) clip = pool[(System.Array.IndexOf(pool, clip) + 1) % pool.Length];
        if (clip == null) return;
        lastClip = clip;

        AudioSource source = sources[next];
        next = (next + 1) % sources.Length;
        source.clip = clip;
        source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        source.volume = volume * gain * Random.Range(0.8f, 1f) * (punctuation ? 0.8f : 1f);
        source.Play();
        Played++;
    }
}
