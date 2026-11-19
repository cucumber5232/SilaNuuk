using UnityEngine;

/// <summary>
/// Un abitante di Nuuk: passeggia avanti e indietro, si ferma ogni tanto e, quando il pescatore si avvicina,
/// si volta verso di lui e dice una frase che cambia con lo stato del luogo in cui vive (sporco, a meta', pulito).
/// </summary>
public class NpcWalker : MonoBehaviour
{
    public SpriteRenderer spriteRenderer;
    public Transform visual;
    public Transform player;

    [Header("Fotogrammi")]
    public Sprite[] idle;
    public Sprite[] walk;
    public float idleFps = 4f;
    public float walkFps = 9f;

    [Header("Passeggiata")]
    public float minX;
    public float maxX;
    public float speed = 1.1f;

    [Header("Chiacchiere")]
    [Tooltip("Tre frasi: livello sporco, a meta' pulizia, pulito")]
    [TextArea] public string[] lines;
    public float talkDistance = 2.1f;
    public float bubbleHeight = 1.75f;

    int direction = 1;
    float pause;
    float clock;
    float bubble;
    Sprite[] current;

    void Start()
    {
        direction = Random.value < 0.5f ? -1 : 1;
        pause = Random.Range(0.3f, 2f);
        clock = Random.Range(0f, 4f);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        Vector3 p = transform.position;
        bool near = false;
        if (player != null)
        {
            Vector3 d = player.position - p;
            near = Mathf.Abs(d.x) < talkDistance && Mathf.Abs(d.y) < 2.2f;
            if (near && Mathf.Abs(d.x) > 0.1f) direction = d.x > 0f ? 1 : -1;
        }

        bool moving = false;
        if (near)
        {
            // fermo ad ascoltare
        }
        else if (pause > 0f)
        {
            pause -= dt;
        }
        else
        {
            p.x += direction * speed * dt;
            moving = true;
            if (p.x >= maxX) { p.x = maxX; direction = -1; pause = Random.Range(0.8f, 2.5f); }
            else if (p.x <= minX) { p.x = minX; direction = 1; pause = Random.Range(0.8f, 2.5f); }
            else if (Random.value < dt * 0.12f) pause = Random.Range(1f, 3f);
            transform.position = p;
        }

        Sprite[] clip = moving && walk != null && walk.Length > 0 ? walk : idle;
        if (clip != null && clip.Length > 0 && spriteRenderer != null)
        {
            if (clip != current) { current = clip; clock = 0f; }
            clock += dt * (moving ? walkFps : idleFps);
            spriteRenderer.sprite = clip[(int)clock % clip.Length];
        }
        if (visual != null)
        {
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * direction;
            visual.localScale = s;
        }
        bubble = Mathf.MoveTowards(bubble, near ? 1f : 0f, dt * 5f);
    }

    void OnGUI()
    {
        if (Cinema.Active || bubble <= 0.01f || lines == null || lines.Length == 0) return;
        Vector2 at;
        if (!Hud.WorldToGui(transform.position + Vector3.up * bubbleHeight, out at)) return;

        float progress = CleanupManager.Instance != null ? CleanupManager.Instance.ZoneProgress(transform.position.x) : 0f;
        int index = progress >= 0.999f ? 2 : (progress >= 0.4f ? 1 : 0);
        string text = lines[Mathf.Min(index, lines.Length - 1)];

        float s = Hud.Scale;
        GUIStyle style = Hud.Label(6f, TextAnchor.MiddleCenter, true);
        float w = 124f * s;
        float h = style.CalcHeight(new GUIContent(text), w - 8f * s) + 6f * s;
        Rect box = new Rect(Mathf.Clamp(at.x - w * 0.5f, 2f * s, Screen.width - w - 2f * s), at.y - h - 3f * s, w, h);
        Color paper = new Color(0.97f, 0.98f, 1f, 0.94f * bubble);
        Hud.Fill(box, paper);
        Hud.Fill(new Rect(at.x - 2f * s, box.yMax, 4f * s, 2f * s), paper);
        Hud.Fill(new Rect(at.x - 1f * s, box.yMax + 2f * s, 2f * s, 1f * s), paper);
        Color old = GUI.color;
        GUI.color = new Color(0.10f, 0.11f, 0.22f, bubble);
        GUI.Label(new Rect(box.x + 4f * s, box.y + 3f * s, w - 8f * s, h - 6f * s), text, style);
        GUI.color = old;
    }
}
