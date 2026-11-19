using UnityEngine;

/// <summary>
/// Camera che segue il protagonista con inerzia, guarda un po' avanti nella direzione di marcia,
/// resta dentro i limiti del livello e si sposta su/giu' con W/S quando il personaggio e' fermo.
/// </summary>
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(50)]
public class CameraFollow2D : MonoBehaviour
{
    public Transform target;
    public PlayerController2D controller;

    [Header("Inquadratura")]
    public Vector2 offset = new Vector2(0f, 2.9f);
    public float lookAhead = 1.4f;
    public float lookAheadSmooth = 0.45f;
    public float smoothTimeX = 0.16f;
    public float smoothTimeY = 0.22f;
    [Tooltip("Di quanto si sposta la camera tenendo W o S da fermi (unita')")]
    public float peekDistance = 1.6f;

    [Header("Limiti del livello")]
    public bool useBounds = true;
    public float minX = 0f;
    public float maxX = 64f;
    public float minY = 2.9f;

    Camera cam;
    Vector2 velocity;
    float aheadCurrent;
    float aheadVelocity;
    float peekCurrent;
    float peekVelocity;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    void Start()
    {
        if (target == null) return;
        Vector3 p = Desired(true);
        transform.position = new Vector3(p.x, p.y, transform.position.z);
    }

    void LateUpdate()
    {
        if (target == null) return;
        Vector3 d = Desired(false);
        Vector3 p = transform.position;
        p.x = Mathf.SmoothDamp(p.x, d.x, ref velocity.x, smoothTimeX);
        p.y = Mathf.SmoothDamp(p.y, d.y, ref velocity.y, smoothTimeY);
        p = Clamp(p);
        transform.position = p;
    }

    Vector3 Desired(bool instant)
    {
        float aheadTarget = 0f;
        float peekTarget = 0f;
        if (controller != null)
        {
            aheadTarget = controller.Facing * lookAhead;
            bool still = controller.IsGrounded && Mathf.Abs(controller.Velocity.x) < 0.2f;
            if (still) peekTarget = controller.MoveInput.y * peekDistance;
        }
        if (instant)
        {
            aheadCurrent = aheadTarget;
            peekCurrent = peekTarget;
        }
        else
        {
            aheadCurrent = Mathf.SmoothDamp(aheadCurrent, aheadTarget, ref aheadVelocity, lookAheadSmooth);
            peekCurrent = Mathf.SmoothDamp(peekCurrent, peekTarget, ref peekVelocity, 0.25f);
        }
        Vector3 p = target.position;
        p.x += offset.x + aheadCurrent;
        p.y += offset.y + peekCurrent;
        return Clamp(p);
    }

    Vector3 Clamp(Vector3 p)
    {
        if (!useBounds || cam == null) return p;
        float halfWidth = cam.orthographicSize * cam.aspect;
        if (maxX - minX > halfWidth * 2f) p.x = Mathf.Clamp(p.x, minX + halfWidth, maxX - halfWidth);
        else p.x = (minX + maxX) * 0.5f;
        if (p.y < minY) p.y = minY;
        return p;
    }
}
