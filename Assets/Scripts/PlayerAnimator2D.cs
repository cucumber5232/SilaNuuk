using UnityEngine;

/// <summary>
/// Animazione a fotogrammi del protagonista, scelta in base allo stato del PlayerController2D.
/// Gli sprite si trovano in Assets/Art/Player e vengono assegnati dal costruttore della scena.
/// Il personaggio si gira scalando l'oggetto (non con flipX) cosi' anche le normal map si specchiano.
/// </summary>
public class PlayerAnimator2D : MonoBehaviour
{
    public PlayerController2D controller;
    public SpriteRenderer spriteRenderer;

    [Header("Fotogrammi")]
    public Sprite[] idle;
    public Sprite[] run;
    public Sprite[] sprint;
    public Sprite[] jump;   // 0 = salita, 1 = apice
    public Sprite[] fall;
    public Sprite[] land;
    public Sprite[] scrub;  // strofina un muro
    public Sprite[] pick;   // chinato: raccoglie o asciuga per terra

    [Tooltip("Facoltativo: serve per le pose di raccolta e pulizia")]
    public PlayerInteractor interactor;

    [Header("Velocita' (fotogrammi al secondo)")]
    public float idleFps = 5f;
    public float runFps = 13f;
    public float sprintFps = 17f;
    public float fallFps = 8f;
    public float scrubFps = 9f;
    [Tooltip("Durata della posa di atterraggio (s)")]
    public float landPoseTime = 0.09f;

    float clock;
    Sprite[] current;

    void Reset()
    {
        controller = GetComponentInParent<PlayerController2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    void LateUpdate()
    {
        if (controller == null || spriteRenderer == null) return;

        Vector2 v = controller.Velocity;
        Sprite[] clip;
        float fps;
        int fixedFrame = -1;

        if (!controller.IsGrounded)
        {
            if (v.y > 1.5f) { clip = jump; fps = 0f; fixedFrame = 0; }
            else if (v.y > -1.5f) { clip = jump; fps = 0f; fixedFrame = 1; }
            else { clip = fall; fps = fallFps; }
        }
        else if (interactor != null && interactor.IsScrubbing && Has(interactor.ScrubLow ? pick : scrub))
        {
            clip = interactor.ScrubLow ? pick : scrub;
            fps = scrubFps;
            if (interactor.ScrubLow) fixedFrame = 0;
        }
        else if (interactor != null && interactor.PickTimer > 0f && Has(pick))
        {
            clip = pick; fps = 0f; fixedFrame = 0;
        }
        else if (controller.TimeSinceLanded < landPoseTime && Has(land))
        {
            clip = land; fps = 0f; fixedFrame = 0;
        }
        else if (Mathf.Abs(v.x) > 0.25f)
        {
            bool fast = controller.IsSprinting && Has(sprint);
            clip = fast ? sprint : run;
            // la cadenza segue la velocita' reale, cosi' i piedi non "pattinano"
            float reference = fast ? controller.sprintSpeed : controller.runSpeed;
            float k = reference > 0.01f ? Mathf.Clamp(Mathf.Abs(v.x) / reference, 0.4f, 1.3f) : 1f;
            fps = (fast ? sprintFps : runFps) * k;
        }
        else
        {
            clip = idle; fps = idleFps;
        }

        if (!Has(clip)) return;
        if (clip != current) { current = clip; clock = 0f; }
        clock += Time.deltaTime * fps;

        int index = fixedFrame >= 0 ? Mathf.Min(fixedFrame, clip.Length - 1) : (int)clock % clip.Length;
        spriteRenderer.sprite = clip[index];

        Vector3 s = transform.localScale;
        float sign = controller.Facing >= 0 ? 1f : -1f;
        if (Mathf.Sign(s.x) != sign || Mathf.Abs(s.x) < 0.0001f)
        {
            s.x = Mathf.Abs(s.x) < 0.0001f ? sign : Mathf.Abs(s.x) * sign;
            transform.localScale = s;
        }
    }

    static bool Has(Sprite[] clip)
    {
        return clip != null && clip.Length > 0;
    }
}
