using UnityEngine;

/// <summary>
/// Mostra per qualche secondo i comandi in basso sullo schermo. Si puo' rimuovere senza conseguenze.
/// </summary>
public class ControlsHint : MonoBehaviour
{
    [TextArea] public string text = "A / D  muovi     SPAZIO  salta     SHIFT  sprint     W / S  guarda     T  tempo veloce     M  meteo";
    public float showSeconds = 9f;
    public float fadeSeconds = 1.5f;

    GUIStyle style;

    void OnGUI()
    {
        float t = Time.timeSinceLevelLoad;
        if (t > showSeconds + fadeSeconds) return;
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label);
            style.alignment = TextAnchor.MiddleCenter;
            style.fontStyle = FontStyle.Bold;
        }
        style.fontSize = Mathf.Max(11, Screen.height / 42);
        float alpha = t < showSeconds ? 1f : 1f - (t - showSeconds) / fadeSeconds;
        Rect r = new Rect(0f, Screen.height - style.fontSize * 3.2f, Screen.width, style.fontSize * 2f);

        Color old = GUI.color;
        GUI.color = new Color(0.03f, 0.04f, 0.12f, 0.8f * alpha);
        Rect shadow = r; shadow.x += 2f; shadow.y += 2f;
        GUI.Label(shadow, text, style);
        GUI.color = new Color(0.96f, 0.98f, 1f, alpha);
        GUI.Label(r, text, style);
        GUI.color = old;
    }
}
