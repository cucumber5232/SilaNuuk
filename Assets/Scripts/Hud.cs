using UnityEngine;

/// <summary>
/// Piccoli aiuti per l'interfaccia disegnata con OnGUI: scala "a pixel di gioco", riquadri pieni e testo con ombra.
/// </summary>
public static class Hud
{
    public static readonly Color Panel = new Color(0.03f, 0.05f, 0.14f, 0.66f);
    public static readonly Color Ink = new Color(0.96f, 0.98f, 1f, 1f);
    public static readonly Color Accent = new Color(0.18f, 0.77f, 0.68f, 1f);

    static GUIStyle label;

    /// <summary>1 unita' = 1 pixel dell'immagine di gioco (alta 270 pixel).</summary>
    public static float Scale { get { return Mathf.Max(1f, Screen.height / 270f); } }

    /// <summary>Stile di testo condiviso. Va chiamato solo dentro OnGUI.</summary>
    public static GUIStyle Label(float size, TextAnchor anchor, bool wrap = false)
    {
        if (label == null)
        {
            label = new GUIStyle(GUI.skin.label);
            label.fontStyle = FontStyle.Bold;
            label.richText = false;
            label.padding = new RectOffset(0, 0, 0, 0);
            label.margin = new RectOffset(0, 0, 0, 0);
        }
        label.fontSize = Mathf.Max(8, Mathf.RoundToInt(size * Scale));
        label.alignment = anchor;
        label.wordWrap = wrap;
        return label;
    }

    public static void Fill(Rect r, Color c)
    {
        Color old = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
    }

    public static void Text(Rect r, string text, GUIStyle style, Color c)
    {
        Color old = GUI.color;
        float d = Mathf.Max(1f, Scale * 0.5f);
        GUI.color = new Color(0f, 0f, 0f, 0.7f * c.a);
        GUI.Label(new Rect(r.x + d, r.y + d, r.width, r.height), text, style);
        GUI.color = c;
        GUI.Label(r, text, style);
        GUI.color = old;
    }

    /// <summary>Posizione sullo schermo (coordinate OnGUI, origine in alto a sinistra) di un punto del mondo.</summary>
    public static bool WorldToGui(Vector3 world, out Vector2 gui)
    {
        gui = Vector2.zero;
        Camera cam = Camera.main;
        if (cam == null) return false;
        Vector3 sp = cam.WorldToScreenPoint(world);
        if (sp.z < 0f) return false;
        gui = new Vector2(sp.x, Screen.height - sp.y);
        return true;
    }
}
