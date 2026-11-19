using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Regia della pulizia: conta i rifiuti buttati nei cassonetti e i lavori fatti (macchie, perdite, roghi, reti, fusti...),
/// sia in totale sia per ogni luogo attraversato, e disegna l'interfaccia (progresso, sacco, ora e meteo).
/// Il progresso totale e' quello che schiarisce lo schermo (WorldMood); quello del singolo luogo decide l'umore dei suoi abitanti.
/// Man mano che si pulisce sparisce anche lo sporco che galleggia nel fiordo.
/// </summary>
[DefaultExecutionOrder(-40)]
public class CleanupManager : MonoBehaviour
{
    public static CleanupManager Instance { get; private set; }

    public DayNightCycle cycle;
    public WeatherSystem weather;
    public PlayerInteractor player;
    public WorldZones zones;
    [Tooltip("Sprite dello sporco nel fiordo: svaniscono con il progresso")]
    public SpriteRenderer[] pollution;

    public string worldName = "Nuuk";
    [TextArea] public string completedText = "Tutto pulito!";

    [Header("Scintille")]
    public Sprite sparkleSprite;
    public Material sparkleMaterial;

    public int TrashTotal { get; private set; }
    public int TrashDisposed { get; private set; }
    public int CleanTotal { get; private set; }
    public int CleanDone { get; private set; }
    public int Total { get { return TrashTotal + CleanTotal; } }
    public int Done { get { return TrashDisposed + CleanDone; } }
    /// <summary>Pulizia di tutto il mondo, da 0 a 1.</summary>
    public float Progress { get { return Total > 0 ? (float)Done / Total : 0f; } }
    public bool Completed { get { return completedAt >= 0f; } }

    int[] zoneTotal = new int[1];
    int[] zoneDone = new int[1];
    bool[] zoneAnnounced = new bool[1];
    float flash;
    float completedAt = -1f;
    float shownProgress;
    float[] pollutionBase;
    string toast = "";
    float toastStart = -100f;
    bool leaving;

    void Awake()
    {
        Instance = this;
        int n = pollution != null ? pollution.Length : 0;
        pollutionBase = new float[n];
        for (int i = 0; i < n; i++) pollutionBase[i] = pollution[i] != null ? pollution[i].color.a : 1f;
        int count = Mathf.Max(1, zones != null ? zones.Count : 1);
        zoneTotal = new int[count];
        zoneDone = new int[count];
        zoneAnnounced = new bool[count];
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    int ZoneIndex(float x)
    {
        int i = zones != null ? zones.IndexAt(x) : 0;
        return Mathf.Clamp(i, 0, zoneTotal.Length - 1);
    }

    public void RegisterTrash(float x) { TrashTotal++; zoneTotal[ZoneIndex(x)]++; }
    public void RegisterJob(float x) { CleanTotal++; zoneTotal[ZoneIndex(x)]++; }

    /// <summary>Pulizia (0-1) del luogo a cui appartiene la coordinata x.</summary>
    public float ZoneProgress(float x)
    {
        int i = ZoneIndex(x);
        return zoneTotal[i] > 0 ? (float)zoneDone[i] / zoneTotal[i] : 0f;
    }

    /// <summary>Rifiuti buttati in un cassonetto; origins = dove era stato raccolto ciascuno.</summary>
    public void Dispose(List<float> origins, Vector3 at)
    {
        for (int i = 0; i < origins.Count; i++)
        {
            if (TrashDisposed >= TrashTotal) break;
            TrashDisposed++;
            Credit(origins[i]);
        }
        flash = 1f;
        Sparkle(at, Mathf.Clamp(origins.Count + 2, 3, 8), 0.45f);
        CheckCompleted();
    }

    /// <summary>Un lavoro finito: una macchia pulita, una perdita chiusa, un fusto nel cassone...</summary>
    public void Cleaned(Vector3 at)
    {
        if (CleanDone < CleanTotal)
        {
            CleanDone++;
            Credit(at.x);
        }
        flash = 1f;
        Sparkle(at, 7, 0.55f);
        CheckCompleted();
    }

    void Credit(float x)
    {
        int i = ZoneIndex(x);
        zoneDone[i] = Mathf.Min(zoneTotal[i], zoneDone[i] + 1);
        if (!zoneAnnounced[i] && zoneTotal[i] > 0 && zoneDone[i] >= zoneTotal[i])
        {
            zoneAnnounced[i] = true;
            if (zones != null && i < zones.Count)
            {
                toast = zones.zones[i].doneText;
                toastStart = Time.time;
            }
        }
    }

    void CheckCompleted()
    {
        if (completedAt >= 0f || Total <= 0 || Done < Total) return;
        completedAt = Time.time;
        if (weather != null)
        {
            weather.autoChange = false;      // a mondo pulito il cielo resta sereno
            weather.Set(WeatherKind.Sereno);
        }
        if (player != null) Sparkle(player.transform.position + new Vector3(0f, 1.2f, 0f), 16, 2.2f);
    }

    /// <summary>Fa comparire qualche scintilla di pulito attorno a un punto.</summary>
    public void Sparkle(Vector3 at, int count, float spread)
    {
        if (sparkleSprite == null) return;
        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject("Sparkle");
            Vector2 offset = Random.insideUnitCircle * spread;
            go.transform.position = new Vector3(at.x + offset.x, at.y + offset.y * 0.7f, 0f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sparkleSprite;
            if (sparkleMaterial != null) renderer.sharedMaterial = sparkleMaterial;
            renderer.sortingOrder = 20;
            go.AddComponent<SparkleFx>().Begin(renderer, Random.Range(0f, 0.3f), Random.Range(0.5f, 0.85f));
        }
    }

    void Update()
    {
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 3f);
        shownProgress = Mathf.MoveTowards(shownProgress, Progress, Time.deltaTime * 0.6f);
        if (pollution != null)
        {
            for (int i = 0; i < pollution.Length; i++)
            {
                if (pollution[i] == null) continue;
                Color c = pollution[i].color;
                c.a = pollutionBase[i] * (1f - shownProgress);
                pollution[i].color = c;
            }
        }

        if (!leaving && Completed && Time.time - completedAt > 1.0f && EnterPressed())
        {
            leaving = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }

    static bool EnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
    }

    void OnGUI()
    {
        float s = Hud.Scale;
        float px = player != null ? player.transform.position.x : 0f;
        string place = zones != null ? zones.NameAt(px) : "";

        // --- progresso della pulizia
        Rect panel = new Rect(5f * s, 5f * s, 150f * s, 36f * s);
        Hud.Fill(panel, Hud.Panel);
        string heading = string.IsNullOrEmpty(place) ? worldName : worldName + "  ·  " + place;
        Hud.Text(new Rect(panel.x + 4f * s, panel.y + 1f * s, panel.width - 8f * s, 10f * s), heading,
            Hud.Label(7f, TextAnchor.MiddleLeft), Hud.Ink);
        Color count = Color.Lerp(new Color(0.75f, 0.95f, 0.85f), new Color(1f, 0.95f, 0.5f), flash);
        Hud.Text(new Rect(panel.x + 4f * s, panel.y + 1f * s, panel.width - 8f * s, 10f * s),
            Mathf.RoundToInt(shownProgress * 100f) + "%", Hud.Label(7f, TextAnchor.MiddleRight), count);
        Rect bar = new Rect(panel.x + 4f * s, panel.y + 13f * s, panel.width - 8f * s, 5f * s);
        Hud.Fill(bar, new Color(0.10f, 0.14f, 0.30f, 0.9f));
        Hud.Fill(new Rect(bar.x, bar.y, bar.width * shownProgress, bar.height), Color.Lerp(Hud.Accent, Color.white, flash * 0.6f));
        string detail = "Qui " + Mathf.RoundToInt(ZoneProgress(px) * 100f) + "%    Rifiuti " + TrashDisposed + "/" + TrashTotal +
                        "    Lavori " + CleanDone + "/" + CleanTotal;
        Hud.Text(new Rect(panel.x + 4f * s, panel.y + 21f * s, panel.width - 8f * s, 12f * s), detail,
            Hud.Label(6f, TextAnchor.MiddleLeft), new Color(0.82f, 0.88f, 1f, 1f));

        // --- il sacco
        if (player != null)
        {
            int capacity = Mathf.Max(1, player.capacity);
            Rect sack = new Rect(5f * s, panel.yMax + 2f * s, (31f + capacity * 7f) * s, 12f * s);
            Hud.Fill(sack, Hud.Panel);
            bool full = !player.HasRoom;
            Hud.Text(new Rect(sack.x + 4f * s, sack.y, 26f * s, sack.height), "Sacco", Hud.Label(6f, TextAnchor.MiddleLeft),
                full ? new Color(1f, 0.72f, 0.45f, 1f) : Hud.Ink);
            for (int i = 0; i < capacity; i++)
            {
                Rect slot = new Rect(sack.x + (28f + i * 7f) * s, sack.y + 3.5f * s, 5f * s, 5f * s);
                Hud.Fill(slot, i < player.Carried ? (full ? new Color(1f, 0.62f, 0.3f, 1f) : new Color(1f, 0.9f, 0.5f, 1f))
                                                  : new Color(0.10f, 0.14f, 0.30f, 0.9f));
            }
        }

        // --- ora e meteo
        if (cycle != null)
        {
            string info = "Giorno " + cycle.Day + "   " + cycle.ClockText;
            if (weather != null) info += "   " + weather.Label;
            Rect clock = new Rect(Screen.width - 109f * s, 5f * s, 104f * s, 12f * s);
            Hud.Fill(clock, Hud.Panel);
            Hud.Text(clock, info, Hud.Label(7f, TextAnchor.MiddleCenter), Hud.Ink);
        }

        // --- un luogo appena finito
        float toastTime = Time.time - toastStart;
        if (completedAt < 0f && toastTime < 5f && !string.IsNullOrEmpty(toast))
        {
            float a = Mathf.Clamp01(toastTime / 0.4f) * Mathf.Clamp01((5f - toastTime) / 0.8f);
            Rect box = new Rect(Screen.width * 0.5f - 100f * s, Screen.height * 0.22f, 200f * s, 22f * s);
            Hud.Fill(box, new Color(0.03f, 0.05f, 0.14f, 0.80f * a));
            Hud.Text(box, toast, Hud.Label(10f, TextAnchor.MiddleCenter), new Color(0.85f, 1f, 0.92f, a));
        }

        // --- tutto pulito
        if (completedAt >= 0f)
        {
            float a = Mathf.Clamp01((Time.time - completedAt) / 0.6f);
            Rect box = new Rect(Screen.width * 0.5f - 120f * s, Screen.height * 0.26f, 240f * s, 62f * s);
            Hud.Fill(box, new Color(0.03f, 0.05f, 0.14f, 0.80f * a));
            Hud.Text(new Rect(box.x, box.y + 4f * s, box.width, 38f * s), completedText, Hud.Label(11f, TextAnchor.MiddleCenter),
                new Color(0.85f, 1f, 0.92f, a));
            float blink = 0.65f + 0.35f * Mathf.Sin(Time.time * 4f);
            Hud.Text(new Rect(box.x, box.y + 44f * s, box.width, 14f * s), "Premi INVIO per ricominciare dal porto",
                Hud.Label(7f, TextAnchor.MiddleCenter), new Color(1f, 0.95f, 0.62f, a * blink));
        }
    }
}
