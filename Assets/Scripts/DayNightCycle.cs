using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>
/// Ciclo giorno/notte. L'ora (0-24) avanza da sola e pilota: luce globale, tinta degli sfondi, cielo
/// (notte, alba/tramonto, giorno), sole e luna, aurora, lampioni e finestre accesi solo col buio.
/// Tenendo premuto T il tempo scorre veloce (utile per mostrare il ciclo).
/// </summary>
[DefaultExecutionOrder(-50)]
public class DayNightCycle : MonoBehaviour
{
    [Header("Tempo")]
    [Range(0f, 24f)] public float timeOfDay = 8.5f;
    [Tooltip("Durata di un giorno completo in secondi reali")]
    public float dayLengthSeconds = 240f;
    public bool paused = false;
    [Tooltip("Moltiplicatore del tempo mentre si tiene premuto T")]
    public float fastForwardMultiplier = 25f;

    [Header("Colori nelle 24 ore (0 = mezzanotte, 0.5 = mezzogiorno)")]
    public Gradient ambientColor = new Gradient();
    public AnimationCurve ambientIntensity = new AnimationCurve();
    public Gradient backdropTint = new Gradient();

    [Header("Sole e luna (posizione rispetto alla camera)")]
    public Vector2 orbitRadius = new Vector2(6.6f, 4.3f);
    public float horizonOffset = -0.6f;

    [Header("Riferimenti (assegnati da SceneBuilder)")]
    public WeatherSystem weather;
    public Transform cameraTransform;
    public Light2D globalLight;
    public Light2D[] nightLights;
    public Light2D[] auroraLights;
    public SpriteRenderer skyDusk;
    public SpriteRenderer skyDay;
    public SpriteRenderer[] tintedBackdrop;
    public SpriteRenderer[] nightSprites;
    public ParallaxLayer[] auroraLayers;
    public SpriteRenderer sun;
    public SpriteRenderer moon;

    [Header("Bloom (alone delle luci): forte di notte, quasi spento di giorno")]
    public Volume postProcessing;
    public float bloomAtNight = 0.32f;
    public float bloomAtDay = 0.02f;

    /// <summary>0 = pieno giorno, 1 = notte fonda.</summary>
    public float NightAmount { get; private set; }
    public float DayAmount { get; private set; }
    public int Day { get; private set; } = 1;
    public Color CurrentTint { get; private set; } = Color.white;

    float[] nightLightBase;
    LightFlicker2D[] nightLightFlicker;
    float[] auroraLightBase;
    LightFlicker2D[] auroraLightFlicker;
    float[] nightSpriteBase;
    Bloom bloom;
    static readonly Color overcastGrey = new Color(0.74f, 0.78f, 0.84f, 1f);

    void Reset()
    {
        ApplyDefaultColors();
    }

    /// <summary>Imposta i colori predefiniti: notte blu, alba e tramonto caldi, giorno neutro.</summary>
    public void ApplyDefaultColors()
    {
        Color night = new Color(0.50f, 0.60f, 1.00f);
        Color dawn = new Color(1.00f, 0.78f, 0.70f);
        Color day = new Color(1.00f, 0.98f, 0.94f);
        Color dusk = new Color(1.00f, 0.72f, 0.60f);
        ambientColor = Make(night, night, dawn, day, day, dusk, night, night);

        Color tintNight = new Color(0.36f, 0.45f, 0.80f);
        Color tintDawn = new Color(1.00f, 0.76f, 0.72f);
        Color tintDusk = new Color(1.00f, 0.72f, 0.64f);
        backdropTint = Make(tintNight, tintNight, tintDawn, Color.white, Color.white, tintDusk, tintNight, tintNight);

        ambientIntensity = new AnimationCurve(
            new Keyframe(0f, 0.62f), new Keyframe(5f / 24f, 0.62f), new Keyframe(6.5f / 24f, 0.82f),
            new Keyframe(9f / 24f, 0.96f), new Keyframe(16f / 24f, 0.96f), new Keyframe(18f / 24f, 0.84f),
            new Keyframe(19.5f / 24f, 0.64f), new Keyframe(1f, 0.62f));
    }

    static Gradient Make(Color h0, Color h5, Color h6, Color h8, Color h16, Color h18, Color h19, Color h24)
    {
        Gradient g = new Gradient();
        g.SetKeys(
            new GradientColorKey[]
            {
                new GradientColorKey(h0, 0f), new GradientColorKey(h5, 5f / 24f), new GradientColorKey(h6, 6.5f / 24f),
                new GradientColorKey(h8, 8.5f / 24f), new GradientColorKey(h16, 16f / 24f), new GradientColorKey(h18, 18f / 24f),
                new GradientColorKey(h19, 19.5f / 24f), new GradientColorKey(h24, 1f)
            },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        return g;
    }

    void Awake()
    {
        if (ambientIntensity == null || ambientIntensity.length == 0) ApplyDefaultColors();
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        Capture(nightLights, out nightLightBase, out nightLightFlicker);
        Capture(auroraLights, out auroraLightBase, out auroraLightFlicker);
        int n = nightSprites != null ? nightSprites.Length : 0;
        nightSpriteBase = new float[n];
        for (int i = 0; i < n; i++) nightSpriteBase[i] = nightSprites[i] != null ? nightSprites[i].color.a : 0f;
        // "profile" crea una copia del profilo valida solo per questa partita: l'asset su disco non viene toccato
        if (postProcessing != null && postProcessing.profile != null) postProcessing.profile.TryGet(out bloom);
        Apply();
    }

    static void Capture(Light2D[] lights, out float[] baseIntensity, out LightFlicker2D[] flicker)
    {
        int n = lights != null ? lights.Length : 0;
        baseIntensity = new float[n];
        flicker = new LightFlicker2D[n];
        for (int i = 0; i < n; i++)
        {
            if (lights[i] == null) continue;
            baseIntensity[i] = lights[i].intensity;
            flicker[i] = lights[i].GetComponent<LightFlicker2D>();
        }
    }

    void Update()
    {
        if (!paused && dayLengthSeconds > 0.01f)
        {
            float speed = FastForwardHeld() ? fastForwardMultiplier : 1f;
            timeOfDay += Time.deltaTime * 24f / dayLengthSeconds * speed;
            while (timeOfDay >= 24f) { timeOfDay -= 24f; Day++; }
        }
        Apply();
    }

    static bool FastForwardHeld()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.tKey.isPressed;
#else
        return Input.GetKey(KeyCode.T);
#endif
    }

    /// <summary>Ora in formato HH:MM.</summary>
    public string ClockText
    {
        get
        {
            int h = Mathf.FloorToInt(timeOfDay) % 24;
            int m = Mathf.FloorToInt((timeOfDay - Mathf.Floor(timeOfDay)) * 60f);
            return h.ToString("00") + ":" + m.ToString("00");
        }
    }

    void Apply()
    {
        float t = Mathf.Repeat(timeOfDay, 24f);
        float k = t / 24f;
        float angle = (t - 6f) / 12f * Mathf.PI;          // 6:00 alba, 12:00 mezzogiorno, 18:00 tramonto
        float elevation = Mathf.Sin(angle);
        float overcast = weather != null ? weather.Overcast : 0f;

        DayAmount = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.0f, 0.42f, elevation));
        NightAmount = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.30f, 0.10f, elevation));
        float duskAmount = Mathf.Clamp01(1f - Mathf.Abs(elevation - 0.02f) / 0.42f);

        // luce globale
        if (globalLight != null)
        {
            Color c = ambientColor.Evaluate(k);
            float grey = (c.r + c.g + c.b) / 3f;
            c = Color.Lerp(c, new Color(grey, grey, grey * 1.04f, 1f), overcast * 0.5f);
            globalLight.color = c;
            globalLight.intensity = ambientIntensity.Evaluate(k) * Mathf.Lerp(1f, 0.82f, overcast);
        }

        // sfondi dipinti con i colori del giorno e scuriti/colorati qui
        Color tint = backdropTint.Evaluate(k) * Color.Lerp(Color.white, overcastGrey, overcast);
        tint.a = 1f;
        CurrentTint = tint;
        if (tintedBackdrop != null)
        {
            for (int i = 0; i < tintedBackdrop.Length; i++)
            {
                SpriteRenderer r = tintedBackdrop[i];
                if (r == null) continue;
                Color c = tint;
                c.a = r.color.a;
                r.color = c;
            }
        }

        // cielo: la notte e' la base, sopra sfumano tramonto e giorno
        Color skyTint = Color.Lerp(Color.white, overcastGrey, overcast * 0.85f);
        if (skyDusk != null) { Color c = skyTint; c.a = duskAmount; skyDusk.color = c; }
        if (skyDay != null) { Color c = skyTint; c.a = DayAmount; skyDay.color = c; }

        // luci artificiali e sprite luminosi: solo col buio
        float lamps = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.8f, NightAmount));
        SetLights(nightLights, nightLightBase, nightLightFlicker, lamps);
        if (nightSprites != null)
        {
            for (int i = 0; i < nightSprites.Length; i++)
            {
                SpriteRenderer r = nightSprites[i];
                if (r == null) continue;
                Color c = r.color;
                c.a = nightSpriteBase[i] * lamps;
                r.color = c;
            }
        }

        // aurora: notte serena
        float aurora = Mathf.Pow(NightAmount, 1.5f) * (1f - 0.8f * overcast);
        SetLights(auroraLights, auroraLightBase, auroraLightFlicker, aurora);
        if (auroraLayers != null)
            for (int i = 0; i < auroraLayers.Length; i++)
                if (auroraLayers[i] != null) auroraLayers[i].alphaMultiplier = aurora;

        // di giorno la scena e' tutta chiara: senza questo il bloom la sbiadirebbe
        if (bloom != null) bloom.intensity.Override(Mathf.Lerp(bloomAtDay, bloomAtNight, NightAmount));

        // sole e luna su un arco davanti alla camera
        if (cameraTransform != null)
        {
            Vector3 cam = cameraTransform.position;
            float visible = 1f - 0.85f * overcast;
            Place(sun, cam, angle, elevation, visible);
            Place(moon, cam, angle + Mathf.PI, -elevation, visible);
        }
    }

    void Place(SpriteRenderer body, Vector3 cam, float angle, float elevation, float visible)
    {
        if (body == null) return;
        body.transform.position = new Vector3(cam.x + Mathf.Cos(angle) * orbitRadius.x,
            cam.y + horizonOffset + Mathf.Sin(angle) * orbitRadius.y, body.transform.position.z);
        Color c = body.color;
        c.a = Mathf.Clamp01((elevation + 0.25f) * 4f) * visible;
        body.color = c;
        body.enabled = c.a > 0.01f;
    }

    static void SetLights(Light2D[] lights, float[] baseIntensity, LightFlicker2D[] flicker, float amount)
    {
        if (lights == null || baseIntensity == null) return;
        for (int i = 0; i < lights.Length; i++)
        {
            Light2D l = lights[i];
            if (l == null) continue;
            if (flicker[i] != null) flicker[i].multiplier = amount;
            else l.intensity = baseIntensity[i] * amount;
            l.enabled = amount > 0.01f;
        }
    }
}
