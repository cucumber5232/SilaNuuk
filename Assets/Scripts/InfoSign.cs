using UnityEngine;

/// <summary>
/// Cartello informativo: quando il pescatore si avvicina mostra un fatto reale sull'inquinamento in Groenlandia, con la fonte.
/// </summary>
public class InfoSign : MonoBehaviour
{
    public Transform player;
    [TextArea] public string text = "";
    public string source = "";
    public float distance = 1.5f;

    float shown;
    bool wasNear;

    void Update()
    {
        bool near = false;
        if (player != null)
        {
            Vector3 d = player.position - transform.position;
            near = Mathf.Abs(d.x) < distance && Mathf.Abs(d.y) < 2.2f;
        }
        if (near && !wasNear && !Cinema.Active) Sfx.Sign();
        wasNear = near;
        shown = Mathf.MoveTowards(shown, near ? 1f : 0f, Time.deltaTime * 4f);
    }

    void OnGUI()
    {
        if (Cinema.Active || shown <= 0.01f || string.IsNullOrEmpty(text)) return;
        float s = Hud.Scale;
        float w = 250f * s;
        GUIStyle body = Hud.Label(6.5f, TextAnchor.UpperLeft, true);
        float textHeight = body.CalcHeight(new GUIContent(text), w - 12f * s);
        float h = textHeight + 27f * s;
        Rect box = new Rect((Screen.width - w) * 0.5f, 56f * s, w, h);
        Hud.Fill(box, new Color(0.03f, 0.05f, 0.14f, 0.86f * shown));
        Hud.Fill(new Rect(box.x, box.y, box.width, 11f * s), new Color(0.16f, 0.39f, 0.66f, 0.95f * shown));
        Hud.Text(new Rect(box.x + 6f * s, box.y, box.width - 12f * s, 11f * s), "FATTO REALE  ·  Groenlandia",
            Hud.Label(6.5f, TextAnchor.MiddleLeft), new Color(1f, 1f, 1f, shown));
        Hud.Text(new Rect(box.x + 6f * s, box.y + 14f * s, w - 12f * s, textHeight + 2f * s), text,
            Hud.Label(6.5f, TextAnchor.UpperLeft, true), new Color(0.94f, 0.97f, 1f, shown));
        Hud.Text(new Rect(box.x + 6f * s, box.yMax - 11f * s, w - 12f * s, 10f * s), "Fonte: " + source,
            Hud.Label(5.5f, TextAnchor.MiddleRight), new Color(1f, 0.95f, 0.62f, shown));
    }
}
