using UnityEngine;

/// <summary>
/// Cutscene iniziale: titolo su schermo nero, poi la barca di Malik attraversa il fiordo sporco fino al molo di Nuuk
/// mentre il narratore racconta chi e' e perche' torna. La camera segue la barca; i comandi sono bloccati finche' non attracca.
/// INVIO o SPAZIO saltano direttamente all'attracco.
/// </summary>
[DefaultExecutionOrder(-20)]
public class OpeningCutscene : MonoBehaviour
{
    [Header("Titolo")]
    public string title = "SILA";
    public string subtitle = "";
    [Tooltip("Secondi di schermo nero con il titolo")]
    public float titleSeconds = 3.4f;

    [Header("Racconto")]
    [TextArea] public string[] lines = new string[0];
    public float lettersPerSecond = 17f;
    [Tooltip("Secondi in cui ogni frase resta ferma dopo essere stata scritta")]
    public float holdSeconds = 1.4f;
    [Tooltip("Il suono delle lettere che compaiono")]
    public TypeSound typing;

    [Header("Viaggio in barca")]
    public Transform boat;
    [Tooltip("La parte disegnata della barca: dondola senza muovere il ponte su cui si cammina")]
    public Transform boatVisual;
    public float fromX;
    public float toX;
    public float seconds = 30f;
    public PlayerController2D player;
    public Rigidbody2D playerBody;
    public DogCompanion dog;
    public float playerOffsetX;
    public float dogOffsetX;
    public CameraFollow2D cameraFollow;
    [Tooltip("Limite sinistro della camera durante il viaggio (in mare aperto)")]
    public float seaMinX = -100f;

    /// <summary>true finche' la barca e' in viaggio.</summary>
    public bool Sailing { get; private set; }

    float t;                 // avanzamento del viaggio, 0-1
    float clock;
    float settle = -1f;      // dopo l'attracco: 0-1 mentre le bande si ritirano
    float normalMinX;
    float settleFromMinX;
    bool skipped;
    Narrator narrator;
    float storyClock = -1.2f;     // il racconto comincia poco dopo che lo schermo si e' aperto sul mare
    int shownLine = -1;
    int shownLetters;
    float shownAlpha;

    void Awake()
    {
        Cinema.Active = boat != null && player != null;
    }

    void Start()
    {
        if (!Cinema.Active) { enabled = false; return; }
        narrator = new Narrator(lines, lettersPerSecond, holdSeconds);
        seconds = Mathf.Max(seconds, narrator.Duration + 3.5f);       // il viaggio dura almeno quanto il racconto
        Sailing = true;
        player.inputLocked = true;
        if (playerBody != null) playerBody.simulated = false;
        if (dog != null) dog.enabled = false;
        if (cameraFollow != null)
        {
            normalMinX = cameraFollow.minX;
            cameraFollow.minX = seaMinX;
        }
        Place(0f);
    }

    void OnDestroy()
    {
        Cinema.Active = false;
    }

    void Update()
    {
        clock += Time.deltaTime;
        if (Sailing)
        {
            if (!skipped && t < 0.93f && clock > 0.5f && Cinema.SkipPressed())
            {
                skipped = true;
                t = 0.93f;
                clock = Mathf.Max(clock, titleSeconds);
            }
            if (clock > titleSeconds * 0.5f) t += Time.deltaTime / Mathf.Max(0.1f, seconds);
            Tell();
            Place(Mathf.Clamp01(t));
            if (t >= 1f) Dock();
        }
        else if (settle >= 0f && settle < 1f)
        {
            settle = Mathf.Min(1f, settle + Time.deltaTime / 1.2f);
            if (cameraFollow != null) cameraFollow.minX = Mathf.Lerp(settleFromMinX, normalMinX, Mathf.SmoothStep(0f, 1f, settle));
            if (settle >= 1f)
            {
                Cinema.Active = false;
                enabled = false;
            }
        }
    }

    /// <summary>Fa avanzare il racconto e suona le lettere appena comparse.</summary>
    void Tell()
    {
        if (skipped || narrator == null) { shownLine = -1; return; }
        if (clock > titleSeconds - 1.0f) storyClock += Time.deltaTime;
        int line, letters;
        float alpha;
        if (!narrator.Sample(storyClock, out line, out letters, out alpha)) { shownLine = -1; return; }
        if (line != shownLine) shownLetters = 0;
        if (letters > shownLetters && typing != null) typing.Letters(narrator.Line(line), shownLetters, letters, 1f);
        shownLine = line;
        shownLetters = letters;
        shownAlpha = alpha;
    }

    void Dock()
    {
        Sailing = false;
        Place(1f);
        if (playerBody != null)
        {
            playerBody.simulated = true;
            playerBody.linearVelocity = Vector2.zero;
        }
        player.inputLocked = false;
        if (dog != null) dog.enabled = true;
        settle = 0f;
        settleFromMinX = normalMinX;
        if (cameraFollow != null)
        {
            // la camera torna dolcemente dentro i confini del mondo
            Camera cam = cameraFollow.GetComponent<Camera>();
            float half = cam != null ? cam.orthographicSize * cam.aspect : 7.5f;
            settleFromMinX = Mathf.Min(normalMinX, cameraFollow.transform.position.x - half);
            cameraFollow.minX = settleFromMinX;
        }
    }

    void Place(float k)
    {
        float eased = 1f - Mathf.Pow(1f - k, 1.7f);
        float x = Mathf.Lerp(fromX, toX, eased);
        float y = boat.position.y;
        boat.position = new Vector3(x, y, 0f);
        // dondolio a passi di un pixel, che si spegne arrivando al molo
        float bob = Sailing && k < 1f ? Mathf.Round(Mathf.Sin(Time.time * 2.2f) * 1.4f * Mathf.Clamp01((1f - k) * 6f)) / 32f : 0f;
        if (boatVisual != null) boatVisual.localPosition = new Vector3(0f, bob, 0f);
        player.transform.position = new Vector3(x + playerOffsetX, y + bob, 0f);
        if (dog != null) dog.transform.position = new Vector3(x + dogOffsetX, y + bob, 0f);
    }

    void OnGUI()
    {
        float bars = Sailing ? 1f : (settle >= 0f ? 1f - settle : 0f);
        Cinema.Bars(bars);

        if (Sailing && !skipped && shownLine >= 0) Cinema.Narration(narrator.Line(shownLine), shownLetters, shownAlpha);
        if (Sailing && !skipped) Cinema.Hint("INVIO  salta", Mathf.Clamp01((clock - titleSeconds) / 0.6f) * 0.9f);

        // schermo nero con il titolo, che si apre sul mare
        float black = 1f - Mathf.Clamp01((clock - (titleSeconds - 1.4f)) / 1.4f);
        if (black > 0.001f)
        {
            Cinema.Fade(black);
            float s = Hud.Scale;
            float a = Mathf.Clamp01(clock / 0.8f) * Mathf.Clamp01((titleSeconds - 0.9f - clock) / 0.7f);
            Hud.Text(new Rect(0f, Screen.height * 0.36f, Screen.width, 34f * s), title, Hud.Label(26f, TextAnchor.MiddleCenter),
                new Color(1f, 1f, 1f, a));
            Hud.Text(new Rect(0f, Screen.height * 0.36f + 36f * s, Screen.width, 14f * s), subtitle, Hud.Label(8f, TextAnchor.MiddleCenter),
                new Color(0.72f, 0.84f, 1f, a));
        }
    }
}
