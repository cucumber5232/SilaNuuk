using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Movimento del protagonista: A/D (o frecce) per muoversi, SPAZIO per saltare, SHIFT per lo sprint.
/// W/S vengono letti e messi a disposizione (la camera li usa per guardare su/giu').
/// Tutti i valori sono regolabili dall'Inspector.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
[DefaultExecutionOrder(-10)]
public class PlayerController2D : MonoBehaviour
{
    [Header("Movimento")]
    [Tooltip("Velocita' di corsa normale (unita'/s)")]
    public float runSpeed = 4.4f;
    [Tooltip("Velocita' con SHIFT premuto (unita'/s)")]
    public float sprintSpeed = 7.4f;
    public float groundAcceleration = 55f;
    public float groundDeceleration = 65f;
    public float airAcceleration = 30f;
    public float airDeceleration = 12f;

    [Header("Salto")]
    [Tooltip("Altezza massima del salto tenendo premuto SPAZIO (unita')")]
    public float jumpHeight = 2.6f;
    [Tooltip("Tempo per arrivare in cima al salto (s)")]
    public float timeToApex = 0.36f;
    [Tooltip("Gravita' extra in caduta: rende il salto meno 'fluttuante'")]
    public float fallGravityMultiplier = 1.7f;
    [Tooltip("Gravita' extra se si rilascia SPAZIO in salita: salto corto")]
    public float shortJumpGravityMultiplier = 2.6f;
    public float maxFallSpeed = 18f;
    [Tooltip("Tolleranza dopo aver lasciato un bordo (s)")]
    public float coyoteTime = 0.10f;
    [Tooltip("Tolleranza se si preme SPAZIO poco prima di atterrare (s)")]
    public float jumpBufferTime = 0.12f;

    [Header("Terreno")]
    [Tooltip("Pendenza massima considerata 'terreno' (gradi)")]
    public float maxGroundAngle = 50f;

    // --- stato leggibile dagli altri script (animazione, camera, ombra) ---
    public Vector2 MoveInput { get; private set; }
    public bool IsGrounded { get; private set; }
    public bool IsSprinting { get; private set; }
    public int Facing { get; private set; } = 1;
    public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
    /// <summary>true = i comandi sono ignorati (per esempio mentre la barca arriva al molo).</summary>
    [HideInInspector] public bool inputLocked;

    /// <summary>Tempo trascorso dall'ultimo atterraggio (s).</summary>
    public float TimeSinceLanded { get; private set; } = 10f;

    Rigidbody2D body;
    ContactFilter2D groundFilter;
    float baseGravityScale;
    float jumpVelocity;
    float coyoteTimer;
    float jumpBufferTimer;
    bool jumpHeld;
    bool sprintHeld;
    bool wasGrounded;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        body.freezeRotation = true;
        groundFilter = new ContactFilter2D();
        groundFilter.useTriggers = false;
        groundFilter.SetNormalAngle(90f - maxGroundAngle, 90f + maxGroundAngle);
        RecalculateJump();
    }

    void OnValidate()
    {
        timeToApex = Mathf.Max(0.05f, timeToApex);
        jumpHeight = Mathf.Max(0.1f, jumpHeight);
        if (body != null) RecalculateJump();
    }

    /// <summary>Ricava gravita' e velocita' iniziale da altezza e durata del salto.</summary>
    void RecalculateJump()
    {
        float gravity = 2f * jumpHeight / (timeToApex * timeToApex);
        jumpVelocity = 2f * jumpHeight / timeToApex;
        float worldGravity = Mathf.Abs(Physics2D.gravity.y);
        baseGravityScale = worldGravity > 0.0001f ? gravity / worldGravity : 1f;
        body.gravityScale = baseGravityScale;
    }

    void Update()
    {
        ReadInput(out Vector2 move, out bool jumpPressed, out bool jumpDown, out bool sprintDown);
        if (inputLocked)
        {
            move = Vector2.zero;
            jumpPressed = false;
            jumpDown = false;
            sprintDown = false;
        }
        MoveInput = move;
        jumpHeld = jumpDown;
        sprintHeld = sprintDown;
        if (jumpPressed) jumpBufferTimer = jumpBufferTime;
        if (move.x > 0.01f) Facing = 1;
        else if (move.x < -0.01f) Facing = -1;
    }

    static void ReadInput(out Vector2 move, out bool jumpPressed, out bool jumpDown, out bool sprintDown)
    {
        move = Vector2.zero;
        jumpPressed = false;
        jumpDown = false;
        sprintDown = false;
#if ENABLE_INPUT_SYSTEM
        Keyboard kb = Keyboard.current;
        if (kb == null) return;
        if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
        if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
        if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
        if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
        jumpPressed = kb.spaceKey.wasPressedThisFrame;
        jumpDown = kb.spaceKey.isPressed;
        sprintDown = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
#else
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move.x -= 1f;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move.x += 1f;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move.y -= 1f;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move.y += 1f;
        jumpPressed = Input.GetKeyDown(KeyCode.Space);
        jumpDown = Input.GetKey(KeyCode.Space);
        sprintDown = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
#endif
    }

    /// <summary>Fa voltare il personaggio (1 = destra, -1 = sinistra) senza muoverlo.</summary>
    public void Face(int direction)
    {
        if (direction != 0) Facing = direction > 0 ? 1 : -1;
    }

    void FixedUpdate()
    {
        if (!body.simulated)
        {
            // trasportato (sulla barca): fermo in piedi
            IsGrounded = true;
            wasGrounded = true;
            IsSprinting = false;
            return;
        }

        float dt = Time.fixedDeltaTime;
        Vector2 v = body.linearVelocity;

        // --- terreno ---
        IsGrounded = body.IsTouching(groundFilter) && v.y <= 0.05f;
        if (IsGrounded)
        {
            coyoteTimer = coyoteTime;
            if (!wasGrounded) TimeSinceLanded = 0f;
        }
        else
        {
            coyoteTimer -= dt;
        }
        TimeSinceLanded += dt;
        wasGrounded = IsGrounded;

        // --- corsa / sprint ---
        float input = MoveInput.x;
        IsSprinting = sprintHeld && Mathf.Abs(input) > 0.01f;
        float targetSpeed = input * (IsSprinting ? sprintSpeed : runSpeed);
        bool speedingUp = Mathf.Abs(targetSpeed) > 0.01f;
        float rate;
        if (IsGrounded) rate = speedingUp ? groundAcceleration : groundDeceleration;
        else rate = speedingUp ? airAcceleration : airDeceleration;
        v.x = Mathf.MoveTowards(v.x, targetSpeed, rate * dt);

        // --- salto ---
        jumpBufferTimer -= dt;
        if (jumpBufferTimer > 0f && coyoteTimer > 0f)
        {
            v.y = jumpVelocity;
            jumpBufferTimer = 0f;
            coyoteTimer = 0f;
            IsGrounded = false;
        }

        // --- gravita' variabile ---
        float scale = baseGravityScale;
        if (v.y < -0.01f) scale *= fallGravityMultiplier;
        else if (v.y > 0.01f && !jumpHeld) scale *= shortJumpGravityMultiplier;
        body.gravityScale = scale;

        if (v.y < -maxFallSpeed) v.y = -maxFallSpeed;
        body.linearVelocity = v;
    }
}
