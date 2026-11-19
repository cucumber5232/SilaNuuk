using UnityEngine;

/// <summary>
/// Qualcosa da ripulire o sistemare con E. Due modi di lavorare:
/// tenendo premuto (strofinare un muro o il WC, asciugare l'olio, chiudere una valvola, spegnere un rogo, bonificare scarti)
/// oppure premendo piu' volte (tirare a riva una rete fantasma).
/// Lo sporco sbiadisce a scatti, puo' sollevarsi (la rete), lasciare il posto a uno sprite "pulito" (tundra, cenere spenta)
/// e fermare delle particelle (le gocce della perdita, il fumo del rogo).
/// </summary>
public class Cleanable : Interactable
{
    [Tooltip("Lo sprite dello sporco")]
    public SpriteRenderer dirt;
    [Tooltip("Facoltativo: sprite che compare man mano che lo sporco sparisce")]
    public SpriteRenderer reveal;
    [Tooltip("Facoltativo: particelle che si fermano a lavoro finito (gocce, fumo)")]
    public ParticleSystem stopParticles;
    [Tooltip("Secondi di lavoro tenendo premuto E")]
    public float seconds = 2.5f;
    [Tooltip("Se maggiore di zero, E va premuto questo numero di volte invece di tenerlo premuto")]
    public int mashCount = 0;
    public string label = "Pulisci";
    [Tooltip("A terra: il pescatore si china invece di lavorare in piedi")]
    public bool low;
    [Tooltip("Di quanto sale lo sporco mentre si lavora (la rete tirata su)")]
    public float rise = 0f;
    [Tooltip("Zona in cui compaiono le scintille")]
    public Vector2 sparkleArea = new Vector2(0.9f, 0.7f);
    [Tooltip("Tono del suono di lavoro: 1 = spazzola, piu' basso per valvole e pale")]
    public float workPitch = 1f;
    [Tooltip("Facoltativo: suono continuo finche' il problema c'e' (il crepitio del rogo); si sente solo da vicino")]
    public AudioSource hum;
    public float humRange = 9f;

    public float Progress { get; private set; }
    public bool Done { get; private set; }

    float baseAlpha = 1f;
    float revealAlpha = 1f;
    float sparkleTimer;
    Vector3 dirtBase;

    void Start()
    {
        if (dirt != null)
        {
            baseAlpha = dirt.color.a;
            dirtBase = dirt.transform.localPosition;
        }
        if (reveal != null)
        {
            revealAlpha = reveal.color.a;
            SetAlpha(reveal, 0f);
        }
        if (stopParticles != null && !stopParticles.isPlaying) stopParticles.Play(true);
        if (CleanupManager.Instance != null) CleanupManager.Instance.RegisterJob(transform.position.x);
    }

    void Update()
    {
        if (hum == null) return;
        // si sente solo avvicinandosi, e si spegne insieme al problema
        float level = 0f;
        if (!Done && CleanupManager.Instance != null && CleanupManager.Instance.player != null)
        {
            float d = Mathf.Abs(CleanupManager.Instance.player.transform.position.x - transform.position.x);
            float near = Mathf.Clamp01(1f - d / Mathf.Max(0.1f, humRange));
            level = near * near * (1f - Progress) * (Sfx.Instance != null ? Sfx.Instance.volume : 0.45f);
        }
        hum.volume = Mathf.MoveTowards(hum.volume, level, Time.deltaTime * 0.8f);
    }

    public override bool Hold { get { return mashCount <= 0; } }
    public override bool Low { get { return low; } }
    public override float Progress01 { get { return Progress; } }

    public override bool Available(PlayerInteractor who)
    {
        return !Done;
    }

    public override string Prompt(PlayerInteractor who)
    {
        return mashCount > 0 ? label : label + " (tieni premuto)";
    }

    public override void Work(PlayerInteractor who, float deltaTime)
    {
        if (mashCount > 0) return;
        Sfx.Work(workPitch);
        Advance(deltaTime / Mathf.Max(0.1f, seconds), deltaTime);
    }

    public override void Use(PlayerInteractor who)
    {
        if (mashCount <= 0) return;
        if (who != null) who.Nudge();
        Sfx.Net();
        Advance(1f / mashCount, 1f);
    }

    /// <summary>Porta avanti il lavoro di una frazione (0-1).</summary>
    public void Advance(float amount, float sparkleTime)
    {
        if (Done) return;
        Progress = Mathf.Clamp01(Progress + amount);
        float stepped = Mathf.Ceil((1f - Progress) * 6f) / 6f;      // a scatti, come una spugna che passa
        if (dirt != null)
        {
            SetAlpha(dirt, baseAlpha * (rise > 0f ? Mathf.Lerp(1f, 0.55f, Progress) : stepped));
            if (rise > 0f) dirt.transform.localPosition = dirtBase + new Vector3(0f, Mathf.Round(rise * Progress * 32f) / 32f, 0f);
        }
        if (reveal != null) SetAlpha(reveal, revealAlpha * (1f - stepped));

        Vector3 centre = transform.position + new Vector3(0f, low ? 0.15f : sparkleArea.y * 0.6f, 0f);
        sparkleTimer -= sparkleTime;
        if (sparkleTimer <= 0f && CleanupManager.Instance != null)
        {
            sparkleTimer = 0.22f;
            CleanupManager.Instance.Sparkle(centre, 1, sparkleArea.x * 0.5f);
        }

        if (Progress >= 1f)
        {
            Done = true;
            if (dirt != null) dirt.enabled = false;
            if (stopParticles != null) stopParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (CleanupManager.Instance != null) CleanupManager.Instance.Cleaned(centre);
        }
    }

    static void SetAlpha(SpriteRenderer renderer, float alpha)
    {
        Color c = renderer.color;
        c.a = alpha;
        renderer.color = c;
    }
}
