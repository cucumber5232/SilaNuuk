using UnityEngine;

/// <summary>
/// I suoni legati a cio' che il pescatore fa e a cio' che succede: passi, salto, raccolta, cassonetto, spazzola,
/// rete, fusto che rotola e cade nel cassone, campanelli di lavoro finito. Tutto a volume basso e con piccole
/// variazioni di tono, perche' resti rilassante. I file sono in Assets/Audio (Tools/ArtGenerator/gen_audio.py).
/// Si usa da qualunque script: Sfx.Pickup(), Sfx.Done(), Sfx.Work(1f)...
/// </summary>
public class Sfx : MonoBehaviour
{
    public static Sfx Instance { get; private set; }

    [Range(0f, 1f)] public float volume = 0.45f;

    [Header("Movimento")]
    public AudioClip[] stepSnow = new AudioClip[0];
    public AudioClip[] stepWood = new AudioClip[0];
    public AudioClip jump;
    public AudioClip land;

    [Header("Azioni")]
    public AudioClip[] pickup = new AudioClip[0];
    public AudioClip bin;
    public AudioClip[] net = new AudioClip[0];
    public AudioClip barrelIn;
    public AudioClip sign;
    [Tooltip("Suono continuo mentre si strofina, si chiude una valvola, si spala")]
    public AudioClip workLoop;
    [Tooltip("Suono continuo di un fusto che rotola")]
    public AudioClip rollLoop;

    [Header("Ricompense")]
    public AudioClip done;
    public AudioClip zone;
    public AudioClip finale;
    public AudioClip[] sparkle = new AudioClip[0];

    /// <summary>Quanti suoni sono partiti finora (utile per le prove).</summary>
    public int Played { get; private set; }

    AudioSource[] pool;
    AudioSource workSource;
    AudioSource rollSource;
    int next;
    float workWanted;
    float workPitch = 1f;
    float rollWanted;
    float sparkleWait;

    void Awake()
    {
        Instance = this;
        pool = new AudioSource[8];
        for (int i = 0; i < pool.Length; i++) pool[i] = NewSource(false, null);
        workSource = NewSource(true, workLoop);
        rollSource = NewSource(true, rollLoop);
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    AudioSource NewSource(bool loop, AudioClip clip)
    {
        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.clip = clip;
        source.spatialBlend = 0f;
        source.volume = 0f;
        return source;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        sparkleWait -= dt;
        Fade(workSource, workWanted > 0f ? volume * 0.75f : 0f, workPitch, dt);
        Fade(rollSource, volume * 0.8f * Mathf.Clamp01(rollWanted), 1f, dt);
        workWanted -= dt;
        rollWanted = 0f;
    }

    void Fade(AudioSource source, float target, float pitch, float dt)
    {
        if (source == null || source.clip == null) return;
        source.volume = Mathf.MoveTowards(source.volume, target, dt * 2.5f);
        if (source.volume > 0.001f)
        {
            source.pitch = pitch;
            if (!source.isPlaying) source.Play();
        }
        else if (source.isPlaying) source.Stop();
    }

    void PlayClip(AudioClip clip, float gain, float jitter)
    {
        if (clip == null || pool == null) return;
        AudioSource source = pool[next];
        next = (next + 1) % pool.Length;
        source.clip = clip;
        source.pitch = 1f + Random.Range(-jitter, jitter);
        source.volume = volume * gain;
        source.Play();
        Played++;
    }

    void PlayAny(AudioClip[] clips, float gain, float jitter)
    {
        if (clips == null || clips.Length == 0) return;
        PlayClip(clips[Random.Range(0, clips.Length)], gain, jitter);
    }

    // ------------------------------------------------------------------ chiamate brevi per gli altri script
    public static void Step(bool wood) { if (Instance != null) Instance.PlayAny(wood ? Instance.stepWood : Instance.stepSnow, Random.Range(0.55f, 0.75f), 0.08f); }
    public static void Jump() { if (Instance != null) Instance.PlayClip(Instance.jump, 0.7f, 0.05f); }
    public static void Land(float strength) { if (Instance != null) Instance.PlayClip(Instance.land, Mathf.Lerp(0.45f, 0.9f, Mathf.Clamp01(strength)), 0.05f); }
    public static void Pickup() { if (Instance != null) Instance.PlayAny(Instance.pickup, 0.8f, 0.04f); }
    public static void Bin() { if (Instance != null) Instance.PlayClip(Instance.bin, 0.9f, 0.04f); }
    public static void Net() { if (Instance != null) Instance.PlayAny(Instance.net, 0.9f, 0.06f); }
    public static void BarrelIn() { if (Instance != null) Instance.PlayClip(Instance.barrelIn, 0.9f, 0.03f); }
    public static void Sign() { if (Instance != null) Instance.PlayClip(Instance.sign, 0.7f, 0.02f); }
    public static void Done(float gain) { if (Instance != null) Instance.PlayClip(Instance.done, gain, 0.01f); }
    public static void Zone() { if (Instance != null) Instance.PlayClip(Instance.zone, 1f, 0f); }
    public static void Finale() { if (Instance != null) Instance.PlayClip(Instance.finale, 1f, 0f); }

    /// <summary>Scintilla di pulito: al massimo qualche tintinnio al secondo.</summary>
    public static void Sparkle()
    {
        if (Instance == null || Instance.sparkleWait > 0f) return;
        Instance.sparkleWait = 0.16f;
        Instance.PlayAny(Instance.sparkle, 0.8f, 0.03f);
    }

    /// <summary>Da chiamare a ogni fotogramma finche' si lavora (strofinare, chiudere, spalare): il suono sfuma da solo quando si smette.</summary>
    public static void Work(float pitch)
    {
        if (Instance == null) return;
        Instance.workWanted = 0.12f;
        Instance.workPitch = pitch;
    }

    /// <summary>Da chiamare finche' un fusto rotola; amount 0-1 secondo la velocita'.</summary>
    public static void Roll(float amount)
    {
        if (Instance != null) Instance.rollWanted = Mathf.Max(Instance.rollWanted, amount);
    }
}
