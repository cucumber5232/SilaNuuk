using UnityEngine;

/// <summary>
/// I suoni del corpo del pescatore: passi (sul legno di barca e molo, sulla neve altrove), lo stacco del salto, l'atterraggio.
/// </summary>
[DefaultExecutionOrder(5)]
public class PlayerAudio : MonoBehaviour
{
    public PlayerController2D controller;
    [Tooltip("Distanza percorsa tra un passo e l'altro (unita')")]
    public float stepDistance = 0.85f;
    [Tooltip("Fino a questa x si cammina sul legno (barca e molo)")]
    public float woodUntilX = 33f;

    float travelled;
    float lastX;
    bool wasGrounded = true;
    float lowestSpeed;

    void Start()
    {
        lastX = transform.position.x;
    }

    void Update()
    {
        if (controller == null) return;
        float x = transform.position.x;
        float dx = Mathf.Abs(x - lastX);
        lastX = x;
        bool grounded = controller.IsGrounded;
        Vector2 v = controller.Velocity;
        if (controller.inputLocked || Cinema.Active || dx > 1f)
        {
            // trasportato dalla barca o riposizionato: niente passi
            travelled = 0f;
            wasGrounded = grounded;
            return;
        }

        if (grounded && wasGrounded && Mathf.Abs(v.x) > 0.6f)
        {
            travelled += dx;
            float stride = controller.IsSprinting ? stepDistance * 1.3f : stepDistance;
            if (travelled >= stride)
            {
                travelled = 0f;
                Sfx.Step(x < woodUntilX);
            }
        }
        if (!grounded)
        {
            if (wasGrounded && v.y > 1f) Sfx.Jump();
            lowestSpeed = Mathf.Min(lowestSpeed, v.y);
        }
        else if (!wasGrounded)
        {
            Sfx.Land(Mathf.InverseLerp(-4f, -16f, lowestSpeed));
            lowestSpeed = 0f;
            travelled = stepDistance * 0.5f;
        }
        wasGrounded = grounded;
    }
}
