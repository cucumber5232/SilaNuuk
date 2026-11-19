using UnityEngine;

/// <summary>
/// Mostra per qualche secondo i comandi in basso sullo schermo. Si puo' rimuovere senza conseguenze.
/// </summary>
public class ControlsHint : MonoBehaviour
{
    [TextArea] public string line1 = "A / D  muovi      SPAZIO  salta      SHIFT  sprint      W / S  guarda";
    [TextArea] public string line2 = "E  raccogli, butta, tira      tieni premuto E  per pulire e riparare      spingi i fusti nel cassone      T  tempo      M  meteo";
    [Tooltip("Secondi di attesa, da quando il gioco lascia i comandi al giocatore")]
    public float startDelay = 0f;
    public float showSeconds = 14f;
    public float fadeSeconds = 1.5f;

    float since = -1f;

    void OnGUI()
    {
        if (Cinema.Active) return;
        if (since < 0f) since = Time.time;
        float t = Time.time - since - startDelay;
        if (t < 0f || t > showSeconds + fadeSeconds) return;
        float alpha = Mathf.Clamp01(t / 0.4f) * (t < showSeconds ? 1f : 1f - (t - showSeconds) / fadeSeconds);
        float s = Hud.Scale;
        Rect band = new Rect(0f, Screen.height - 27f * s, Screen.width, 23f * s);
        Hud.Fill(band, new Color(0.03f, 0.05f, 0.14f, 0.55f * alpha));
        Hud.Text(new Rect(0f, band.y + 1f * s, Screen.width, 11f * s), line1, Hud.Label(6.5f, TextAnchor.MiddleCenter),
            new Color(0.96f, 0.98f, 1f, alpha));
        Hud.Text(new Rect(0f, band.y + 11f * s, Screen.width, 11f * s), line2, Hud.Label(6.5f, TextAnchor.MiddleCenter),
            new Color(1f, 0.95f, 0.62f, alpha));
    }
}
