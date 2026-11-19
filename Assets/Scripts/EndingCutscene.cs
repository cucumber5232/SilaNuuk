using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Finale: quando tutto e' pulito i comandi si fermano, il cielo si apre, il tempo corre fino alla notte e sopra Nuuk
/// compare l'aurora, mentre il narratore chiude la storia. Poi il cartello "Fine" con il riepilogo:
/// INVIO ricomincia dal porto, ESC lascia passeggiare nella citta' pulita.
/// </summary>
[DefaultExecutionOrder(-15)]
public class EndingCutscene : MonoBehaviour
{
    public CleanupManager cleanup;
    public DayNightCycle cycle;
    public PlayerController2D player;
    public CameraFollow2D cameraFollow;

    public string title = "SILA";
    [TextArea] public string[] lines = new string[0];
    public float lettersPerSecond = 17f;
    [Tooltip("Secondi in cui ogni frase resta ferma dopo essere stata scritta")]
    public float holdSeconds = 1.8f;
    [Tooltip("Il suono delle lettere che compaiono")]
    public TypeSound typing;
    [Tooltip("Ora della notte a cui il tempo viene fatto correre, per l'aurora")]
    public float nightHour = 23.5f;
    [Tooltip("Di quanto si alza la camera per mostrare il cielo")]
    public float cameraRise = 0.25f;

    enum Phase { Waiting, Story, Card, Free }
    Phase phase = Phase.Waiting;
    float wait;
    float clock;
    float bars;
    float hoursLeft;
    float hoursPerSecond;
    float baseOffsetY;
    float rise;
    float sparkleTimer;
    float card;
    Narrator narrator;
    int shownLine = -1;
    int shownLetters;
    float shownAlpha;
    bool heldNight;      // l'orologio e' fermo sulla notte dell'aurora

    /// <summary>true da quando il finale e' partito.</summary>
    public bool Started { get { return phase != Phase.Waiting; } }

    void Update()
    {
        float dt = Time.deltaTime;
        switch (phase)
        {
            case Phase.Waiting:
                if (cleanup == null || !cleanup.Completed || Cinema.Active) return;
                wait += dt;
                if (wait > 1.6f) Begin();
                break;

            case Phase.Story:
                clock += dt;
                bars = Mathf.MoveTowards(bars, 1f, dt / 0.8f);
                RunTime(dt);
                RiseCamera(dt, 1f);
                Sparkles(dt);
                Tell();
                bool over = narrator == null || clock > narrator.Duration + 1.0f;
                if (over || (clock > 0.8f && Cinema.SkipPressed()))
                {
                    phase = Phase.Card;
                    card = 0f;
                    shownLine = -1;
                }
                break;

            case Phase.Card:
                card = Mathf.MoveTowards(card, 1f, dt / 0.8f);
                bars = Mathf.MoveTowards(bars, 1f, dt / 0.8f);
                RunTime(dt * 3f);
                RiseCamera(dt, 1f);
                Sparkles(dt);
                if (card > 0.6f && Cinema.EnterPressed())
                {
                    Cinema.Active = false;
                    SceneManager.LoadScene(SceneManager.GetActiveScene().name);
                }
                else if (card > 0.6f && Cinema.EscapePressed())
                {
                    phase = Phase.Free;
                    Cinema.Active = false;
                    if (player != null) player.inputLocked = false;
                    if (heldNight && cycle != null) cycle.paused = false;      // il tempo riprende a scorrere
                    heldNight = false;
                }
                break;

            case Phase.Free:
                bars = Mathf.MoveTowards(bars, 0f, dt / 0.8f);
                RiseCamera(dt, 0f);
                if (Cinema.EnterPressed() && !Cinema.Active)
                {
                    phase = Phase.Card;
                    card = 0f;
                    Cinema.Active = true;
                    if (player != null) player.inputLocked = true;
                }
                break;
        }
    }

    void Begin()
    {
        phase = Phase.Story;
        clock = 0f;
        narrator = new Narrator(lines, lettersPerSecond, holdSeconds);
        Cinema.Active = true;
        if (player != null) player.inputLocked = true;
        if (cameraFollow != null) baseOffsetY = cameraFollow.offset.y;
        if (cycle != null)
        {
            float now = Mathf.Repeat(cycle.timeOfDay, 24f);
            bool alreadyNight = now >= 21.5f || now <= 2.5f;
            hoursLeft = alreadyNight ? 0f : Mathf.Repeat(nightHour - now, 24f);
            hoursPerSecond = Mathf.Max(1.6f, hoursLeft / 9f);
        }
    }

    /// <summary>Fa avanzare il racconto e suona le lettere appena comparse.</summary>
    void Tell()
    {
        int line, letters;
        float alpha;
        if (narrator == null || !narrator.Sample(clock - 0.8f, out line, out letters, out alpha)) { shownLine = -1; return; }
        if (line != shownLine) shownLetters = 0;
        if (letters > shownLetters && typing != null) typing.Letters(narrator.Line(line), shownLetters, letters, 1f);
        shownLine = line;
        shownLetters = letters;
        shownAlpha = alpha;
    }

    /// <summary>Fa correre le ore fino alla notte.</summary>
    void RunTime(float dt)
    {
        if (cycle == null || heldNight) return;
        if (hoursLeft > 0f)
        {
            float step = Mathf.Min(hoursLeft, hoursPerSecond * dt);
            cycle.timeOfDay += step;
            hoursLeft -= step;
        }
        if (hoursLeft <= 0f)
        {
            // arrivati alla notte: l'orologio si ferma, cosi' l'aurora resta finche' si guarda il finale
            cycle.paused = true;
            heldNight = true;
        }
    }

    void RiseCamera(float dt, float target)
    {
        if (cameraFollow == null) return;
        rise = Mathf.MoveTowards(rise, target, dt / 5f);
        Vector2 offset = cameraFollow.offset;
        offset.y = baseOffsetY + cameraRise * Mathf.SmoothStep(0f, 1f, rise);
        cameraFollow.offset = offset;
    }

    void Sparkles(float dt)
    {
        if (cleanup == null || cameraFollow == null) return;
        sparkleTimer -= dt;
        if (sparkleTimer > 0f) return;
        sparkleTimer = 0.3f;
        Vector3 c = cameraFollow.transform.position;
        cleanup.Sparkle(new Vector3(c.x + Random.Range(-7f, 7f), c.y + Random.Range(-2.6f, 1.5f), 0f), 2, 0.8f);
    }

    void OnGUI()
    {
        if (phase == Phase.Waiting) return;
        Cinema.Bars(bars);
        float s = Hud.Scale;

        if (phase == Phase.Story)
        {
            if (shownLine >= 0 && narrator != null) Cinema.Narration(narrator.Line(shownLine), shownLetters, shownAlpha);
            Cinema.Hint("INVIO  salta", 0.9f * bars);
        }
        else if (phase == Phase.Card)
        {
            Hud.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.01f, 0.02f, 0.07f, 0.55f * card));
            Hud.Text(new Rect(0f, Screen.height * 0.24f, Screen.width, 34f * s), title, Hud.Label(26f, TextAnchor.MiddleCenter),
                new Color(1f, 1f, 1f, card));
            Hud.Text(new Rect(0f, Screen.height * 0.24f + 34f * s, Screen.width, 14f * s), "Fine", Hud.Label(10f, TextAnchor.MiddleCenter),
                new Color(0.72f, 0.84f, 1f, card));
            if (cleanup != null)
            {
                string days = cycle != null ? (cycle.Day == 1 ? "in un giorno" : "in " + cycle.Day + " giorni") : "";
                string stats = cleanup.TrashDisposed + " rifiuti buttati    " + cleanup.CleanDone + " lavori fatti    " + days;
                Hud.Text(new Rect(0f, Screen.height * 0.24f + 58f * s, Screen.width, 12f * s), stats, Hud.Label(7f, TextAnchor.MiddleCenter),
                    new Color(0.85f, 1f, 0.92f, card));
            }
            Hud.Text(new Rect(0f, Screen.height * 0.24f + 74f * s, Screen.width, 12f * s),
                "I fatti scritti sui cartelli sono veri: le fonti sono sul cartello stesso.", Hud.Label(6f, TextAnchor.MiddleCenter),
                new Color(0.80f, 0.86f, 1f, 0.9f * card));
            float blink = 0.65f + 0.35f * Mathf.Sin(Time.time * 4f);
            Hud.Text(new Rect(0f, Screen.height * 0.24f + 96f * s, Screen.width, 12f * s),
                "INVIO  ricomincia dal porto        ESC  resta a passeggiare nella Nuuk pulita", Hud.Label(7f, TextAnchor.MiddleCenter),
                new Color(1f, 0.95f, 0.62f, card * blink));
        }
        else if (phase == Phase.Free && bars <= 0.01f)
        {
            Hud.Text(new Rect(0f, Screen.height - 16f * s, Screen.width - 6f * s, 12f * s), "INVIO  rivedi il finale",
                Hud.Label(6f, TextAnchor.MiddleRight), new Color(1f, 0.95f, 0.62f, 0.8f));
        }
    }
}
