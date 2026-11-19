using UnityEngine;

/// <summary>
/// Il mondo e' un'unica camminata attraverso piu' luoghi (porto, citta', costa). Questo script sa dove comincia e finisce
/// ognuno: accende gli sfondi lontani del luogo in cui si trova la camera (lo scambio avviene dietro un promontorio,
/// quindi non si vede) e mostra il titolo del luogo quando il pescatore ci entra.
/// </summary>
[DefaultExecutionOrder(50)]
public class WorldZones : MonoBehaviour
{
    [System.Serializable]
    public class Zone
    {
        public string name = "";
        public string title = "";
        public string subtitle = "";
        public string doneText = "";
        public float fromX;
        public float toX;
        [Tooltip("Sfondi in parallasse visibili solo in questo luogo")]
        public SpriteRenderer[] backdrops;
    }

    public Zone[] zones = new Zone[0];
    public Transform cameraTransform;
    public Transform player;
    public float cardSeconds = 5.5f;

    public int Count { get { return zones != null ? zones.Length : 0; } }
    public int PlayerZone { get; private set; }

    int cameraZone = -1;
    int cardZone = -1;
    float cardStart;

    void Awake()
    {
        PlayerZone = -1;
    }

    /// <summary>Indice del luogo a cui appartiene una coordinata x.</summary>
    public int IndexAt(float x)
    {
        int n = Count;
        for (int i = 0; i < n; i++)
            if (x >= zones[i].fromX && x < zones[i].toX) return i;
        return n > 0 ? (x < zones[0].fromX ? 0 : n - 1) : 0;
    }

    public string NameAt(float x)
    {
        return Count > 0 ? zones[IndexAt(x)].name : "";
    }

    void LateUpdate()
    {
        if (Count == 0) return;
        if (cameraTransform != null)
        {
            int z = IndexAt(cameraTransform.position.x);
            if (z != cameraZone)
            {
                cameraZone = z;
                for (int i = 0; i < zones.Length; i++)
                {
                    SpriteRenderer[] list = zones[i].backdrops;
                    if (list == null) continue;
                    for (int k = 0; k < list.Length; k++)
                        if (list[k] != null) list[k].enabled = i == z;
                }
            }
        }
        if (player != null && !Cinema.Active)
        {
            int z = IndexAt(player.position.x);
            if (z != PlayerZone)
            {
                PlayerZone = z;
                cardZone = z;
                cardStart = Time.time;
            }
        }
    }

    void OnGUI()
    {
        if (Cinema.Active || cardZone < 0 || cardZone >= Count) return;
        float time = Time.time - cardStart;
        if (time > cardSeconds) return;
        Zone zone = zones[cardZone];
        if (string.IsNullOrEmpty(zone.title)) return;
        float a = Mathf.Clamp01(time / 0.5f) * Mathf.Clamp01((cardSeconds - time) / 1.0f);
        float s = Hud.Scale;
        Rect band = new Rect(0f, Screen.height * 0.30f, Screen.width, 46f * s);
        Hud.Fill(band, new Color(0.03f, 0.05f, 0.14f, 0.72f * a));
        Hud.Fill(new Rect(0f, band.y, Screen.width, s), new Color(0.56f, 0.76f, 0.93f, 0.8f * a));
        Hud.Fill(new Rect(0f, band.yMax - s, Screen.width, s), new Color(0.56f, 0.76f, 0.93f, 0.8f * a));
        Hud.Text(new Rect(0f, band.y + 5f * s, Screen.width, 20f * s), zone.title, Hud.Label(14f, TextAnchor.MiddleCenter),
            new Color(1f, 1f, 1f, a));
        Hud.Text(new Rect(0f, band.y + 26f * s, Screen.width, 14f * s), zone.subtitle, Hud.Label(7f, TextAnchor.MiddleCenter),
            new Color(0.80f, 0.90f, 1f, a));
    }
}
