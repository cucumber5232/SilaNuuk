using UnityEngine;

/// <summary>
/// Tiene il conto dei rifiuti raccolti e disegna l'interfaccia: progresso della pulizia in alto a sinistra,
/// ora e meteo in alto a destra, messaggio finale quando Nuuk e' pulita.
/// Man mano che si raccoglie, anche lo sporco che galleggia nel fiordo sparisce.
/// </summary>
[DefaultExecutionOrder(-40)]
public class CleanupManager : MonoBehaviour
{
    public static CleanupManager Instance { get; private set; }

    public DayNightCycle cycle;
    public WeatherSystem weather;
    [Tooltip("Sprite dello sporco nel fiordo: svaniscono con il progresso")]
    public SpriteRenderer[] pollution;
    public string title = "Rifiuti raccolti";
    [TextArea] public string completedText = "Nuuk è di nuovo pulita.\nQujanaq! (grazie)";

    public int Total { get; private set; }
    public int Collected { get; private set; }
    public float Progress { get { return Total > 0 ? (float)Collected / Total : 0f; } }

    float flash;
    float completedAt = -1f;
    float shownProgress;
    float[] pollutionBase;
    GUIStyle label;
    GUIStyle big;

    void Awake()
    {
        Instance = this;
        Total = 0;
        Collected = 0;
        int n = pollution != null ? pollution.Length : 0;
        pollutionBase = new float[n];
        for (int i = 0; i < n; i++) pollutionBase[i] = pollution[i] != null ? pollution[i].color.a : 1f;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Register(TrashItem item)
    {
        Total++;
    }

    public void Collect(TrashItem item)
    {
        Collected++;
        flash = 1f;
        if (Collected >= Total && completedAt < 0f) completedAt = Time.time;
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
    }

    void OnGUI()
    {
        float s = Mathf.Max(1f, Screen.height / 270f);      // 1 unita' = 1 pixel del gioco
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label);
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleLeft;
            big = new GUIStyle(label);
            big.alignment = TextAnchor.MiddleCenter;
        }
        label.fontSize = Mathf.RoundToInt(7f * s);
        big.fontSize = Mathf.RoundToInt(12f * s);

        // --- progresso della pulizia
        Rect panel = new Rect(5f * s, 5f * s, 104f * s, 24f * s);
        Fill(panel, new Color(0.03f, 0.05f, 0.14f, 0.62f));
        Text(new Rect(panel.x + 4f * s, panel.y + 1f * s, panel.width, 10f * s), title, label, Color.white);
        label.alignment = TextAnchor.MiddleRight;
        Color count = Color.Lerp(new Color(0.75f, 0.95f, 0.85f), new Color(1f, 0.95f, 0.5f), flash);
        Text(new Rect(panel.x, panel.y + 1f * s, panel.width - 4f * s, 10f * s), Collected + " / " + Total, label, count);
        label.alignment = TextAnchor.MiddleLeft;
        Rect bar = new Rect(panel.x + 4f * s, panel.y + 14f * s, panel.width - 8f * s, 5f * s);
        Fill(bar, new Color(0.10f, 0.14f, 0.30f, 0.9f));
        Fill(new Rect(bar.x, bar.y, bar.width * shownProgress, bar.height), Color.Lerp(new Color(0.18f, 0.77f, 0.68f), Color.white, flash * 0.6f));

        // --- ora e meteo
        if (cycle != null)
        {
            string info = "Giorno " + cycle.Day + "   " + cycle.ClockText;
            if (weather != null) info += "   " + weather.Label;
            Rect clock = new Rect(Screen.width - 109f * s, 5f * s, 104f * s, 12f * s);
            Fill(clock, new Color(0.03f, 0.05f, 0.14f, 0.62f));
            label.alignment = TextAnchor.MiddleCenter;
            Text(clock, info, label, Color.white);
            label.alignment = TextAnchor.MiddleLeft;
        }

        // --- messaggio finale
        if (completedAt >= 0f)
        {
            float a = Mathf.Clamp01((Time.time - completedAt) / 0.6f);
            Rect box = new Rect(Screen.width * 0.5f - 110f * s, Screen.height * 0.30f, 220f * s, 44f * s);
            Fill(box, new Color(0.03f, 0.05f, 0.14f, 0.78f * a));
            Text(box, completedText, big, new Color(0.85f, 1f, 0.92f, a));
        }
    }

    static void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    static void Text(Rect r, string text, GUIStyle style, Color c)
    {
        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.7f * c.a);
        GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
        GUI.color = c;
        GUI.Label(r, text, style);
        GUI.color = old;
    }
}
