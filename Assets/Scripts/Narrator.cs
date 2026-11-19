using UnityEngine;

/// <summary>
/// Tempi del racconto scritto lettera per lettera: ogni frase compare con un ritmo leggermente irregolare, come battuta
/// a macchina, con un respiro dopo virgole e punti; poi resta ferma qualche istante e lascia il posto alla successiva.
/// </summary>
public class Narrator
{
    readonly string[] lines;
    readonly float[][] times;      // per ogni frase, il momento (s) in cui compare ciascun carattere
    readonly float[] start;        // inizio di ogni frase (s dall'inizio del racconto)
    readonly float[] length;       // durata di ogni frase, pausa finale compresa

    /// <summary>Durata totale del racconto in secondi.</summary>
    public float Duration { get; private set; }
    public int Count { get { return lines.Length; } }

    public Narrator(string[] text, float lettersPerSecond, float holdSeconds)
    {
        lines = text ?? new string[0];
        times = new float[lines.Length][];
        start = new float[lines.Length];
        length = new float[lines.Length];
        float t = 0f;
        for (int i = 0; i < lines.Length; i++)
        {
            float typed;
            times[i] = Schedule(lines[i] ?? "", lettersPerSecond, out typed);
            start[i] = t;
            length[i] = typed + holdSeconds;
            t += length[i];
        }
        Duration = t;
    }

    public string Line(int index)
    {
        return index >= 0 && index < lines.Length ? lines[index] : "";
    }

    /// <summary>Il momento in cui compare ogni carattere di una frase; typed = quando e' scritta tutta.</summary>
    public static float[] Schedule(string text, float lettersPerSecond, out float typed)
    {
        float[] result = new float[text.Length];
        float step0 = 1f / Mathf.Max(1f, lettersPerSecond);
        float t = 0f;
        for (int i = 0; i < text.Length; i++)
        {
            result[i] = t;
            char c = text[i];
            float jitter = ((i * 7919 + 13) % 101) / 100f;                 // sempre uguale per la stessa frase
            float step = step0 * (0.85f + 0.30f * jitter);
            if (c == ' ') step *= 0.6f;
            else if (c == ',' || c == ';' || c == ':') step += 0.16f;
            else if (c == '.' || c == '!' || c == '?') step += 0.30f;
            t += step;
        }
        typed = t;
        return result;
    }

    /// <summary>Quanti caratteri di una frase sono visibili dopo "seconds" secondi da quando e' cominciata.</summary>
    public static int Visible(float[] schedule, float seconds)
    {
        int n = 0;
        while (n < schedule.Length && schedule[n] <= seconds) n++;
        return n;
    }

    /// <summary>
    /// Cosa mostrare al secondo "time" del racconto: quale frase, quanti caratteri, con che opacita'.
    /// Restituisce false prima dell'inizio e dopo la fine.
    /// </summary>
    public bool Sample(float time, out int line, out int visible, out float alpha)
    {
        line = -1; visible = 0; alpha = 0f;
        if (time < 0f || time >= Duration) return false;
        for (int i = 0; i < lines.Length; i++)
        {
            if (time >= start[i] + length[i]) continue;
            float local = time - start[i];
            line = i;
            visible = Visible(times[i], local);
            alpha = Mathf.Clamp01((length[i] - local) / 0.5f);
            return true;
        }
        return false;
    }
}
