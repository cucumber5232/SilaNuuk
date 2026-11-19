using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Attrezzi comuni alle scene narrate (cutscene iniziale e finale): bande nere sopra e sotto, testo del narratore,
/// dissolvenza e tasto per saltare. Mentre Active e' vero il resto dell'interfaccia si nasconde.
/// </summary>
public static class Cinema
{
    /// <summary>true mentre una cutscene e' in corso.</summary>
    public static bool Active;

    const float BarHeight = 27f;        // in pixel di gioco

    /// <summary>Bande nere in alto e in basso; amount da 0 (assenti) a 1 (intere).</summary>
    public static void Bars(float amount)
    {
        if (amount <= 0.001f) return;
        float h = BarHeight * Hud.Scale * Mathf.Clamp01(amount);
        Hud.Fill(new Rect(0f, 0f, Screen.width, h), Color.black);
        Hud.Fill(new Rect(0f, Screen.height - h, Screen.width, h), Color.black);
    }

    /// <summary>
    /// Frase del narratore nella banda in basso; visible = quanti caratteri sono gia' comparsi.
    /// La frase e' centrata per intero e le lettere la riempiono da sinistra, cosi' il testo non si sposta mentre si scrive.
    /// </summary>
    public static void Narration(string text, int visible, float alpha)
    {
        if (string.IsNullOrEmpty(text) || alpha <= 0.01f) return;
        string shown = visible < text.Length ? text.Substring(0, Mathf.Max(0, visible)) : text;
        float s = Hud.Scale;
        Rect r = new Rect(12f * s, Screen.height - BarHeight * s, Screen.width - 24f * s, BarHeight * s);
        Color color = new Color(0.95f, 0.97f, 1f, alpha);
        GUIStyle line = Hud.Label(8f, TextAnchor.MiddleLeft);
        float width = line.CalcSize(new GUIContent(text)).x;
        if (width <= r.width)
            Hud.Text(new Rect((Screen.width - width) * 0.5f, r.y, width + 4f * s, r.height), shown, line, color);
        else
            Hud.Text(r, shown, Hud.Label(8f, TextAnchor.MiddleCenter, true), color);      // frase troppo lunga: va a capo
    }

    /// <summary>Velo nero su tutto lo schermo.</summary>
    public static void Fade(float alpha)
    {
        if (alpha <= 0.001f) return;
        Hud.Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, Mathf.Clamp01(alpha)));
    }

    /// <summary>Piccolo suggerimento nella banda in alto, a destra.</summary>
    public static void Hint(string text, float alpha)
    {
        if (alpha <= 0.01f) return;
        float s = Hud.Scale;
        Hud.Text(new Rect(0f, 0f, Screen.width - 8f * s, BarHeight * s), text, Hud.Label(6f, TextAnchor.MiddleRight),
            new Color(0.72f, 0.78f, 0.9f, alpha));
    }

    public static bool SkipPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space);
#endif
    }

    public static bool EnterPressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
#else
        return Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
    }

    public static bool EscapePressed()
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        return kb != null && kb.escapeKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Escape);
#endif
    }
}
