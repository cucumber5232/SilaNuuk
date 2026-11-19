using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Leggero tremolio dell'intensita' di una Light 2D (lampioni, finestre) o lenta pulsazione (aurora).
/// </summary>
[RequireComponent(typeof(Light2D))]
public class LightFlicker2D : MonoBehaviour
{
    [Range(0f, 1f)] public float amount = 0.06f;
    public float speed = 6f;

    Light2D target;
    float baseIntensity;
    float seed;

    void Awake()
    {
        target = GetComponent<Light2D>();
        baseIntensity = target.intensity;
        seed = Mathf.Abs(transform.position.x * 3.17f + transform.position.y * 1.31f) % 100f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * speed);
        target.intensity = baseIntensity * (1f + (n - 0.5f) * 2f * amount);
    }
}
