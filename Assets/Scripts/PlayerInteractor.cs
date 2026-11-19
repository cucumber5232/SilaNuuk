using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Le azioni del pescatore con il tasto E: raccoglie i rifiuti nel sacco, li butta nel cassonetto,
/// strofina via lo sporco (tenendo premuto). Sceglie l'oggetto piu' vicino a portata di mano e ne mostra il suggerimento.
/// </summary>
[DefaultExecutionOrder(-5)]
public class PlayerInteractor : MonoBehaviour
{
    public PlayerController2D controller;
    [Tooltip("Quanti rifiuti entrano nel sacco prima di doverlo svuotare")]
    public int capacity = 5;

    public int Carried { get { return carriedFrom.Count; } }
    public bool HasRoom { get { return Carried < capacity; } }
    public bool IsScrubbing { get; private set; }
    public bool ScrubLow { get; private set; }
    /// <summary>Maggiore di zero per un attimo dopo aver raccolto o buttato qualcosa (posa chinata).</summary>
    public float PickTimer { get; private set; }
    public Interactable Target { get; private set; }

    // la posizione in cui e' stato raccolto ogni rifiuto nel sacco: serve a sapere quale luogo si sta ripulendo
    readonly List<float> carriedFrom = new List<float>();

    void Reset()
    {
        controller = GetComponent<PlayerController2D>();
    }

    public bool TryPickUp(float fromX)
    {
        if (!HasRoom) return false;
        carriedFrom.Add(fromX);
        PickTimer = 0.2f;
        return true;
    }

    /// <summary>Svuota il sacco e restituisce dove era stato raccolto ogni rifiuto.</summary>
    public List<float> Empty()
    {
        List<float> origins = new List<float>(carriedFrom);
        carriedFrom.Clear();
        PickTimer = 0.2f;
        return origins;
    }

    /// <summary>Fa chinare il pescatore per un attimo (uno strattone alla rete, per esempio).</summary>
    public void Nudge()
    {
        PickTimer = 0.2f;
    }

    void Update()
    {
        PickTimer = Mathf.Max(0f, PickTimer - Time.deltaTime);
        IsScrubbing = false;
        Target = null;
        if (controller == null || controller.inputLocked) return;

        Target = FindTarget();
        if (Target == null) return;

        bool pressed, held;
        ReadKey(out pressed, out held);
        if (Target.Hold)
        {
            bool calm = controller.IsGrounded && Mathf.Abs(controller.MoveInput.x) < 0.1f;
            if (held && calm)
            {
                float dx = Target.transform.position.x - transform.position.x;
                if (Mathf.Abs(dx) > 0.15f) controller.Face(dx > 0f ? 1 : -1);
                Target.Work(this, Time.deltaTime);
                IsScrubbing = true;
                ScrubLow = Target.Low;
            }
        }
        else if (pressed)
        {
            Target.Use(this);
        }
    }

    Interactable FindTarget()
    {
        Vector2 me = transform.position;
        Interactable best = null;
        float bestScore = float.MaxValue;
        for (int i = 0; i < Interactable.All.Count; i++)
        {
            Interactable it = Interactable.All[i];
            if (it == null || !it.isActiveAndEnabled || !it.Available(this)) continue;
            Vector2 d = (Vector2)it.transform.position - me;
            if (Mathf.Abs(d.x) > it.reach || d.y < -1.0f || d.y > 1.3f) continue;
            float score = Mathf.Abs(d.x) + Mathf.Abs(d.y) * 0.5f + (it.Hold ? 0.2f : 0f);
            if (score < bestScore) { bestScore = score; best = it; }
        }
        return best;
    }

    static void ReadKey(out bool pressed, out bool held)
    {
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        pressed = kb != null && kb.eKey.wasPressedThisFrame;
        held = kb != null && kb.eKey.isPressed;
#else
        pressed = Input.GetKeyDown(KeyCode.E);
        held = Input.GetKey(KeyCode.E);
#endif
    }

    void OnGUI()
    {
        if (Target == null || !Target.Available(this)) return;
        Vector2 at;
        if (!Hud.WorldToGui(Target.PromptPosition, out at)) return;
        float s = Hud.Scale;
        string text = Target.Prompt(this);
        GUIStyle style = Hud.Label(6f, TextAnchor.MiddleLeft);
        Vector2 size = style.CalcSize(new GUIContent(text));
        bool showKey = Target.ShowKey;
        float key = showKey ? 9f * s : 0f;
        float w = size.x + key + 8f * s;
        float h = 11f * s;
        Rect box = new Rect(Mathf.Clamp(at.x - w * 0.5f, 2f * s, Screen.width - w - 2f * s), at.y - h, w, h);
        Hud.Fill(box, Hud.Panel);
        if (showKey)
        {
            Rect keyBox = new Rect(box.x + 2f * s, box.y + 2f * s, key - 2f * s, h - 4f * s);
            Hud.Fill(keyBox, new Color(1f, 0.95f, 0.62f, 0.95f));
            GUIStyle keyStyle = Hud.Label(6f, TextAnchor.MiddleCenter);
            Color old = GUI.color;
            GUI.color = new Color(0.08f, 0.08f, 0.16f, 1f);
            GUI.Label(keyBox, "E", keyStyle);
            GUI.color = old;
        }
        Hud.Text(new Rect(box.x + key + 4f * s, box.y, size.x + 2f * s, h), text, Hud.Label(6f, TextAnchor.MiddleLeft), Hud.Ink);

        float progress = Target.Progress01;
        if (progress >= 0f)
        {
            Rect bar = new Rect(box.x, box.yMax + s, box.width, 2f * s);
            Hud.Fill(bar, new Color(0.10f, 0.14f, 0.30f, 0.9f));
            Hud.Fill(new Rect(bar.x, bar.y, bar.width * progress, bar.height), Hud.Accent);
        }
    }
}
