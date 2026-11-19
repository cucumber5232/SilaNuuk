using UnityEngine;

/// <summary>
/// Apertura del livello: mostra per qualche secondo titolo e sottotitolo e, nel primo livello, fa arrivare
/// il pescatore e il suo cane in barca da fuori schermo fino al molo. Finche' la barca non attracca i comandi sono bloccati.
/// </summary>
[DefaultExecutionOrder(-20)]
public class LevelIntro : MonoBehaviour
{
    [Header("Cartello del titolo")]
    public string title = "";
    public string subtitle = "";
    public float cardSeconds = 5.5f;

    [Header("Arrivo in barca (facoltativo)")]
    public Transform boat;
    [Tooltip("La parte disegnata della barca: dondola senza muovere il ponte su cui si cammina")]
    public Transform boatVisual;
    public float fromX;
    public float toX;
    public float seconds = 7f;
    public PlayerController2D player;
    public Rigidbody2D playerBody;
    public DogCompanion dog;
    public float playerOffsetX;
    public float dogOffsetX;

    /// <summary>true finche' la barca e' in viaggio.</summary>
    public bool Sailing { get; private set; }

    float t;

    void Start()
    {
        if (boat == null || player == null) return;
        Sailing = true;
        player.inputLocked = true;
        if (playerBody != null) playerBody.simulated = false;
        if (dog != null) dog.enabled = false;
        Place(0f);
    }

    void Update()
    {
        if (!Sailing) return;
        t += Time.deltaTime / Mathf.Max(0.1f, seconds);
        Place(Mathf.Clamp01(t));
        if (t >= 1f)
        {
            Sailing = false;
            Place(1f);
            if (playerBody != null)
            {
                playerBody.simulated = true;
                playerBody.linearVelocity = Vector2.zero;
            }
            player.inputLocked = false;
            if (dog != null) dog.enabled = true;
        }
    }

    void Place(float k)
    {
        float eased = 1f - Mathf.Pow(1f - k, 3f);
        float x = Mathf.Lerp(fromX, toX, eased);
        float y = boat.position.y;
        boat.position = new Vector3(x, y, 0f);
        // dondolio a passi di un pixel, che si spegne arrivando al molo
        float bob = Sailing && k < 1f ? Mathf.Round(Mathf.Sin(Time.time * 2.2f) * 1.4f * (1f - eased)) / 32f : 0f;
        if (boatVisual != null) boatVisual.localPosition = new Vector3(0f, bob, 0f);
        player.transform.position = new Vector3(x + playerOffsetX, y + bob, 0f);
        if (dog != null) dog.transform.position = new Vector3(x + dogOffsetX, y + bob, 0f);
    }

    void OnGUI()
    {
        float time = Time.timeSinceLevelLoad;
        if (string.IsNullOrEmpty(title) || time > cardSeconds) return;
        float a = Mathf.Clamp01(time / 0.5f) * Mathf.Clamp01((cardSeconds - time) / 1.0f);
        float s = Hud.Scale;
        Rect band = new Rect(0f, Screen.height * 0.30f, Screen.width, 46f * s);
        Hud.Fill(band, new Color(0.03f, 0.05f, 0.14f, 0.72f * a));
        Hud.Fill(new Rect(0f, band.y, Screen.width, s), new Color(0.56f, 0.76f, 0.93f, 0.8f * a));
        Hud.Fill(new Rect(0f, band.yMax - s, Screen.width, s), new Color(0.56f, 0.76f, 0.93f, 0.8f * a));
        Hud.Text(new Rect(0f, band.y + 5f * s, Screen.width, 20f * s), title, Hud.Label(14f, TextAnchor.MiddleCenter),
            new Color(1f, 1f, 1f, a));
        Hud.Text(new Rect(0f, band.y + 26f * s, Screen.width, 14f * s), subtitle, Hud.Label(7f, TextAnchor.MiddleCenter),
            new Color(0.80f, 0.90f, 1f, a));
    }
}
