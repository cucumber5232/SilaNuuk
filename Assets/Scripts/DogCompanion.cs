using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Il cane del pescatore: segue le orme del padrone (ripercorre il suo stesso tragitto, salti compresi),
/// si ferma poco dietro di lui e torna vicino se resta troppo indietro.
/// </summary>
[DefaultExecutionOrder(20)]
public class DogCompanion : MonoBehaviour
{
    public PlayerController2D player;
    public Transform visual;
    public SpriteRenderer spriteRenderer;

    [Header("Fotogrammi")]
    public Sprite[] idle;
    public Sprite[] run;
    public Sprite[] jump;   // 0 = salita, 1 = discesa

    [Header("Comportamento")]
    [Tooltip("Distanza lungo il percorso a cui il cane si ferma dietro al padrone")]
    public float followDistance = 1.3f;
    public float minSpeed = 2.5f;
    public float maxSpeed = 11f;
    [Tooltip("Oltre questa distanza il cane riappare accanto al padrone")]
    public float teleportDistance = 16f;

    struct TrailPoint
    {
        public Vector2 position;
        public bool grounded;
        public TrailPoint(Vector2 position, bool grounded) { this.position = position; this.grounded = grounded; }
    }

    readonly List<TrailPoint> trail = new List<TrailPoint>();
    bool lastPassedGrounded = true;
    int facing = 1;
    float clock;
    bool started;
    const float Spacing = 0.07f;

    void LateUpdate()
    {
        if (player == null) return;
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector2 target = player.transform.position;
        bool targetGrounded = player.IsGrounded;
        if (!started)
        {
            if (!targetGrounded) return;        // aspetta che il padrone tocchi terra la prima volta
            started = true;
        }
        if (trail.Count == 0 || (target - trail[trail.Count - 1].position).sqrMagnitude > Spacing * Spacing
            || trail[trail.Count - 1].grounded != targetGrounded)
        {
            trail.Add(new TrailPoint(target, targetGrounded));
        }

        Vector2 position = transform.position;
        float remaining = 0f;
        Vector2 previous = position;
        for (int i = 0; i < trail.Count; i++)
        {
            remaining += Vector2.Distance(previous, trail[i].position);
            previous = trail[i].position;
        }

        if (remaining > teleportDistance)
        {
            trail.Clear();
            lastPassedGrounded = true;
            transform.position = new Vector3(target.x - player.Facing * 0.9f, target.y, transform.position.z);
            return;
        }

        bool airborne = !(lastPassedGrounded && (trail.Count == 0 || trail[0].grounded));
        float speed = Mathf.Lerp(minSpeed, maxSpeed, Mathf.InverseLerp(followDistance, followDistance + 4f, remaining));
        float step = 0f;
        if (airborne) step = Mathf.Max(speed, 6f) * dt;                      // mai fermo a mezz'aria
        else if (remaining > followDistance) step = Mathf.Min(speed * dt, remaining - followDistance);

        Vector2 before = position;
        while (step > 0f && trail.Count > 0)
        {
            Vector2 next = trail[0].position;
            float d = Vector2.Distance(position, next);
            if (d <= step)
            {
                position = next;
                step -= d;
                lastPassedGrounded = trail[0].grounded;
                trail.RemoveAt(0);
            }
            else
            {
                position = Vector2.MoveTowards(position, next, step);
                step = 0f;
            }
        }
        transform.position = new Vector3(position.x, position.y, transform.position.z);

        Vector2 velocity = (position - before) / dt;
        airborne = !(lastPassedGrounded && (trail.Count == 0 || trail[0].grounded));
        Animate(velocity, airborne, target.x - position.x);
    }

    void Animate(Vector2 velocity, bool airborne, float towardsPlayer)
    {
        if (Mathf.Abs(velocity.x) > 0.15f) facing = velocity.x > 0f ? 1 : -1;
        else if (Mathf.Abs(towardsPlayer) > 0.2f) facing = towardsPlayer > 0f ? 1 : -1;
        if (visual != null)
        {
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * facing;
            visual.localScale = s;
        }
        if (spriteRenderer == null) return;

        Sprite[] clip;
        float fps;
        int fixedFrame = -1;
        if (airborne && Has(jump)) { clip = jump; fps = 0f; fixedFrame = velocity.y >= 0f ? 0 : 1; }
        else if (velocity.magnitude > 0.4f && Has(run)) { clip = run; fps = Mathf.Lerp(9f, 16f, Mathf.InverseLerp(2f, 9f, velocity.magnitude)); }
        else { clip = idle; fps = 4f; }
        if (!Has(clip)) return;
        clock += Time.deltaTime * fps;
        int index = fixedFrame >= 0 ? Mathf.Min(fixedFrame, clip.Length - 1) : (int)clock % clip.Length;
        spriteRenderer.sprite = clip[index];
    }

    static bool Has(Sprite[] clip)
    {
        return clip != null && clip.Length > 0;
    }
}
