using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>
/// L'umore del mondo: all'inizio di ogni livello tutto e' grigio, spento e velato di smog; piu' si pulisce, piu' tornano
/// i colori, la luce e il bel tempo. Agisce sul post-processing (saturazione, esposizione, filtro), sul velo di smog
/// davanti alla camera e sulla tendenza del meteo al sereno.
/// </summary>
[DefaultExecutionOrder(-30)]
public class WorldMood : MonoBehaviour
{
    public CleanupManager cleanup;
    public WeatherSystem weather;
    public DayNightCycle cycle;
    public Volume postProcessing;
    [Tooltip("Velo grigio davanti alla camera")]
    public SpriteRenderer smog;

    [Header("Da sporco a pulito")]
    public float saturationDirty = -58f;
    public float saturationClean = 8f;
    public float exposureDirty = -0.10f;
    public float exposureClean = 0.05f;
    public Color filterDirty = new Color(0.88f, 0.87f, 0.84f, 1f);
    [Range(0f, 1f)] public float smogAlpha = 0.30f;
    [Tooltip("Quanto in fretta l'atmosfera segue il progresso (frazione al secondo)")]
    public float followSpeed = 0.25f;

    /// <summary>0 = come lo si trova, 1 = tutto pulito.</summary>
    public float Cleanliness { get; private set; }

    ColorAdjustments grading;

    void Start()
    {
        if (postProcessing != null && postProcessing.profile != null) postProcessing.profile.TryGet(out grading);
        Apply();
    }

    void Update()
    {
        float target = cleanup != null ? cleanup.Progress : 1f;
        Cleanliness = Mathf.MoveTowards(Cleanliness, target, Time.deltaTime * followSpeed);
        Apply();
    }

    void Apply()
    {
        float p = Mathf.SmoothStep(0f, 1f, Cleanliness);
        if (grading != null)
        {
            grading.saturation.Override(Mathf.Lerp(saturationDirty, saturationClean, p));
            grading.postExposure.Override(Mathf.Lerp(exposureDirty, exposureClean, p));
            grading.colorFilter.Override(Color.Lerp(filterDirty, Color.white, p));
        }
        if (smog != null)
        {
            Color c = cycle != null ? cycle.CurrentTint : Color.white;
            c.a = smogAlpha * (1f - p);
            smog.color = c;
            smog.enabled = c.a > 0.004f;
        }
        if (weather != null) weather.clearBias = Cleanliness;
    }
}
