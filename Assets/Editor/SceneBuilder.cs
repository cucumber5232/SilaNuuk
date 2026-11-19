using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Costruisce la scena "Nuuk" a partire dagli sprite in Assets/Art e dai dati in LevelData:
/// imposta l'importazione pixel art (32 px per unita', filtro Point, normal map), crea sfondi in parallasse,
/// terreno, piattaforme, luci 2D, camera, neve e il personaggio giocabile.
/// Parte da sola la prima volta che il progetto viene aperto; poi dal menu Sila > Ricostruisci la scena di Nuuk.
/// </summary>
[InitializeOnLoad]
public static class SceneBuilder
{
    const string ArtRoot = "Assets/Art/";
    const string ScenePath = "Assets/Scenes/Nuuk.unity";
    const string AutoKey = "Sila.SceneBuilder.AutoTried";

    static readonly Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
    static readonly Dictionary<string, LevelData.Art> artByPath = new Dictionary<string, LevelData.Art>();
    static Material litMaterial;
    static Material unlitMaterial;

    static SceneBuilder()
    {
        EditorApplication.delayCall += AutoBuild;
    }

    static void AutoBuild()
    {
        if (File.Exists(ScenePath)) return;
        if (SessionState.GetBool(AutoKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoBuild;
            return;
        }
        if (!File.Exists(ArtRoot + "Player/idle_0.png")) return;
        SessionState.SetBool(AutoKey, true);
        Build();
    }

    [MenuItem("Sila/Ricostruisci la scena di Nuuk")]
    static void BuildFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Sila", "Esci dalla modalita' Play prima di ricostruire la scena.", "OK");
            return;
        }
        if (File.Exists(ScenePath) && !EditorUtility.DisplayDialog("Sila",
                "La scena Assets/Scenes/Nuuk.unity verra' ricreata da zero: le modifiche fatte a mano in quella scena andranno perse.",
                "Ricostruisci", "Annulla"))
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Build();
    }

    [MenuItem("Sila/Reimposta importazione sprite")]
    static void ReimportFromMenu()
    {
        ConfigureImports();
        Debug.Log("Sila: impostazioni di importazione degli sprite aggiornate.");
    }

    public static void Build()
    {
        try
        {
            EditorUtility.DisplayProgressBar("Sila", "Importazione degli sprite (pixel art, normal map)...", 0.15f);
            ConfigureImports();

            EditorUtility.DisplayProgressBar("Sila", "Costruzione della scena di Nuuk...", 0.6f);
            groups.Clear();
            litMaterial = GetLitMaterial();
            unlitMaterial = GetUnlitMaterial();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Camera cam = CreateCamera();
            CreateGlobalLight();
            CreatePostProcessing();
            CreateItems(cam);
            CreateLights();
            CreateColliders();
            GameObject player = CreatePlayer();
            CreateSnow(cam);

            CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
            follow.target = player.transform;
            follow.controller = player.GetComponent<PlayerController2D>();

            new GameObject("Controls Hint").AddComponent<ControlsHint>();

            EnsureFolder("Assets", "Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("Sila: scena creata in " + ScenePath + ". Premi Play: A/D per muoverti, SPAZIO per saltare, SHIFT per lo sprint.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    // ------------------------------------------------------------------ importazione
    static void ConfigureImports()
    {
        AssetDatabase.Refresh();
        artByPath.Clear();
        foreach (LevelData.Art art in LevelData.Sprites) artByPath[art.path] = art;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (LevelData.Art art in LevelData.Sprites)
                if (art.normal) SetupNormalMap(ArtRoot + art.path + "_n.png");
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (LevelData.Art art in LevelData.Sprites)
            {
                Texture2D normal = art.normal ? AssetDatabase.LoadAssetAtPath<Texture2D>(ArtRoot + art.path + "_n.png") : null;
                SetupSprite(ArtRoot + art.path + ".png", art, normal);
                if (art.emit) SetupSprite(ArtRoot + art.path + "_emit.png", art, null);
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
        }
        AssetDatabase.Refresh();
    }

    static void SetupNormalMap(string path)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("Sila: normal map non trovata: " + path);
            return;
        }
        importer.textureType = TextureImporterType.NormalMap;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Point;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
    }

    static void SetupSprite(string path, LevelData.Art art, Texture2D normal)
    {
        TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null)
        {
            Debug.LogWarning("Sila: sprite non trovato: " + path);
            return;
        }
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;

        TextureImporterSettings settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spritePixelsPerUnit = LevelData.PixelsPerUnit;
        settings.spriteAlignment = (int)SpriteAlignment.Custom;
        settings.spritePivot = new Vector2(art.pivotX, art.pivotY);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        settings.spriteExtrude = 1;
        settings.spriteGenerateFallbackPhysicsShape = false;
        settings.alphaIsTransparency = true;
        settings.mipmapEnabled = false;
        settings.filterMode = FilterMode.Point;
        settings.wrapMode = TextureWrapMode.Clamp;
        importer.SetTextureSettings(settings);

        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        if (normal != null)
        {
            SecondarySpriteTexture secondary = new SecondarySpriteTexture();
            secondary.name = "_NormalMap";
            secondary.texture = normal;
            importer.secondarySpriteTextures = new SecondarySpriteTexture[] { secondary };
        }
        else
        {
            importer.secondarySpriteTextures = new SecondarySpriteTexture[0];
        }
        importer.SaveAndReimport();
    }

    // ------------------------------------------------------------------ materiali
    static Material GetLitMaterial()
    {
        RenderPipelineAsset pipeline = GraphicsSettings.currentRenderPipeline;
        if (pipeline != null && pipeline.default2DMaterial != null) return pipeline.default2DMaterial;
        return GetOrCreateMaterial("SpriteLit", "Universal Render Pipeline/2D/Sprite-Lit-Default");
    }

    static Material GetUnlitMaterial()
    {
        return GetOrCreateMaterial("SpriteUnlit", "Universal Render Pipeline/2D/Sprite-Unlit-Default");
    }

    static Material GetOrCreateMaterial(string name, string shaderName)
    {
        EnsureFolder("Assets", "Materials");
        string path = "Assets/Materials/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        Shader shader = Shader.Find(shaderName);
        if (shader == null)
        {
            Debug.LogWarning("Sila: shader '" + shaderName + "' non trovato, uso Sprites/Default.");
            shader = Shader.Find("Sprites/Default");
        }
        material = new Material(shader);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // ------------------------------------------------------------------ camera, luci, post
    static Camera CreateCamera()
    {
        GameObject go = new GameObject("Main Camera");
        go.tag = "MainCamera";
        go.transform.position = new Vector3(LevelData.CameraStart.x, LevelData.CameraStart.y, -10f);
        Camera cam = go.AddComponent<Camera>();
        cam.orthographic = true;
        cam.orthographicSize = LevelData.ReferenceHeight / (2f * LevelData.PixelsPerUnit);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.024f, 0.039f, 0.11f, 1f);
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 50f;
        go.AddComponent<AudioListener>();

        UniversalAdditionalCameraData data = cam.GetUniversalAdditionalCameraData();
        data.renderPostProcessing = true;

        PixelPerfectCamera pixelPerfect = go.AddComponent<PixelPerfectCamera>();
        pixelPerfect.assetsPPU = LevelData.PixelsPerUnit;
        pixelPerfect.refResolutionX = LevelData.ReferenceWidth;
        pixelPerfect.refResolutionY = LevelData.ReferenceHeight;

        CameraFollow2D follow = go.AddComponent<CameraFollow2D>();
        follow.offset = new Vector2(0f, LevelData.CameraStart.y - LevelData.PlayerStart.y);
        follow.minX = LevelData.LevelMinX;
        follow.maxX = LevelData.LevelMaxX;
        follow.minY = LevelData.CameraStart.y;
        return cam;
    }

    static void CreateGlobalLight()
    {
        GameObject go = new GameObject("Global Light 2D (notte polare)");
        go.transform.SetParent(Group("Lights"), false);
        Light2D light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.color = LevelData.GlobalLightColor;
        light.intensity = LevelData.GlobalLightIntensity;
        TargetAllSortingLayers(light);
    }

    static void CreateLights()
    {
        Sprite glow = LoadSprite("FX/glow");
        foreach (LevelData.PointLight data in LevelData.Lights)
        {
            GameObject go = new GameObject(data.group.EndsWith("s") ? data.group.Substring(0, data.group.Length - 1) : data.group);
            go.transform.SetParent(Group("Lights/" + data.group), false);
            go.transform.position = new Vector3(data.x, data.y, 0f);
            Light2D light = go.AddComponent<Light2D>();
            Color color = new Color(data.r, data.g, data.b, 1f);
            SetupPointLight(light, color, data.intensity, data.inner, data.outer, data.falloff, 2.2f);
            if (data.flicker > 0f)
            {
                LightFlicker2D flicker = go.AddComponent<LightFlicker2D>();
                flicker.amount = data.flicker;
                flicker.speed = data.group == "AuroraLights" ? 0.35f : 6f;
            }
            if (data.glow > 0f && glow != null)
            {
                GameObject halo = new GameObject("Glow");
                halo.transform.SetParent(go.transform, false);
                float scale = data.glow >= 1.5f ? 2f : 1f;
                halo.transform.localScale = new Vector3(scale, scale, 1f);
                SpriteRenderer renderer = halo.AddComponent<SpriteRenderer>();
                renderer.sprite = glow;
                renderer.sharedMaterial = unlitMaterial;
                renderer.color = new Color(data.r, data.g, data.b, 0.28f);
                renderer.sortingOrder = -8;
            }
        }
    }

    static void SetupPointLight(Light2D light, Color color, float intensity, float inner, float outer, float falloff, float normalDistance)
    {
        light.lightType = Light2D.LightType.Point;
        light.color = color;
        light.intensity = intensity;
        light.pointLightInnerRadius = inner;
        light.pointLightOuterRadius = outer;
        light.pointLightInnerAngle = 360f;
        light.pointLightOuterAngle = 360f;
        light.falloffIntensity = falloff;
        light.shadowsEnabled = false;
        TargetAllSortingLayers(light);

        // qualita' e distanza delle normal map non hanno un setter pubblico: si impostano dai campi serializzati
        SerializedObject so = new SerializedObject(light);
        SerializedProperty quality = so.FindProperty("m_NormalMapQuality");
        if (quality != null && quality.propertyType == SerializedPropertyType.Enum)
        {
            int index = System.Array.IndexOf(quality.enumNames, "Accurate");
            if (index >= 0) quality.enumValueIndex = index;
        }
        SerializedProperty distance = so.FindProperty("m_NormalMapDistance");
        if (distance != null) distance.floatValue = normalDistance;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    static void TargetAllSortingLayers(Light2D light)
    {
        foreach (SortingLayer layer in SortingLayer.layers) light.AddTargetSortingLayer(layer.id);
    }

    static void CreatePostProcessing()
    {
        GameObject go = new GameObject("Post Processing");
        Volume volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = GetOrCreateVolumeProfile();
    }

    static VolumeProfile GetOrCreateVolumeProfile()
    {
        EnsureFolder("Assets", "Settings");
        const string path = "Assets/Settings/NuukPostProcess.asset";
        VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
        }

        // bloom leggero: fa "respirare" lampioni, finestre e aurora senza sbiadire la notte
        Bloom bloom = GetOrAddOverride<Bloom>(profile);
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.3f);
        bloom.scatter.Override(0.5f);

        Vignette vignette = GetOrAddOverride<Vignette>(profile);
        vignette.intensity.Override(0.24f);
        vignette.smoothness.Override(0.45f);

        ColorAdjustments grading = GetOrAddOverride<ColorAdjustments>(profile);
        grading.contrast.Override(6f);
        grading.saturation.Override(4f);

        EditorUtility.SetDirty(profile);
        AssetDatabase.SaveAssets();
        return profile;
    }

    static T GetOrAddOverride<T>(VolumeProfile profile) where T : VolumeComponent
    {
        T component;
        if (!profile.TryGet(out component))
        {
            component = profile.Add<T>(false);
            AssetDatabase.AddObjectToAsset(component, profile);
        }
        EditorUtility.SetDirty(component);
        return component;
    }

    // ------------------------------------------------------------------ oggetti del livello
    static void CreateItems(Camera cam)
    {
        foreach (LevelData.Item item in LevelData.Items)
        {
            Sprite sprite = LoadSprite(item.sprite);
            if (sprite == null) continue;

            GameObject go = new GameObject(Path.GetFileName(item.sprite));
            go.transform.SetParent(Group(item.group), false);
            go.transform.position = new Vector3(item.x, item.y, 0f);
            if (item.flip) go.transform.localScale = new Vector3(-1f, 1f, 1f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingOrder = item.order;
            renderer.sharedMaterial = item.lit ? litMaterial : unlitMaterial;
            renderer.color = new Color(1f, 1f, 1f, item.alpha);

            if (item.parallaxX != 0f || item.parallaxY != 0f)
            {
                ParallaxLayer parallax = go.AddComponent<ParallaxLayer>();
                parallax.cameraTransform = cam.transform;
                parallax.factor = new Vector2(item.parallaxX, item.parallaxY);
                if (item.group == "Aurora")
                {
                    parallax.driftAmplitude = new Vector2(0.9f, 0.18f);
                    parallax.driftSpeed = 0.11f;
                    parallax.alphaPulse = 0.28f;
                }
            }

            if (item.colW > 0f && item.colH > 0f)
            {
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(item.colW, item.colH);
                box.offset = new Vector2(item.colX, item.colY);
                if (item.oneWay)
                {
                    box.usedByEffector = true;
                    PlatformEffector2D effector = go.AddComponent<PlatformEffector2D>();
                    effector.useOneWay = true;
                    effector.surfaceArc = 160f;
                    effector.useSideFriction = false;
                }
            }

            LevelData.Art art;
            if (artByPath.TryGetValue(item.sprite, out art) && art.emit)
            {
                Sprite emissive = LoadSprite(item.sprite + "_emit");
                if (emissive != null)
                {
                    GameObject glow = new GameObject("Emissive");
                    glow.transform.SetParent(go.transform, false);
                    SpriteRenderer glowRenderer = glow.AddComponent<SpriteRenderer>();
                    glowRenderer.sprite = emissive;
                    glowRenderer.sharedMaterial = unlitMaterial;
                    glowRenderer.sortingOrder = item.order + 1;
                }
            }
        }
    }

    static void CreateColliders()
    {
        Transform parent = Group("Colliders");
        Rect ground = LevelData.GroundCollider;
        AddBox(parent, "Ground", ground.center, ground.size);
        float wallHeight = 40f;
        AddBox(parent, "Wall Left", new Vector2(LevelData.LevelMinX - 0.5f, wallHeight * 0.5f - 2f), new Vector2(1f, wallHeight));
        AddBox(parent, "Wall Right", new Vector2(LevelData.LevelMaxX + 0.5f, wallHeight * 0.5f - 2f), new Vector2(1f, wallHeight));
    }

    static void AddBox(Transform parent, string name, Vector2 center, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = size;
    }

    // ------------------------------------------------------------------ personaggio
    static GameObject CreatePlayer()
    {
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(LevelData.PlayerStart.x, LevelData.PlayerStart.y, 0f);

        Rigidbody2D body = player.AddComponent<Rigidbody2D>();
        body.freezeRotation = true;
        body.interpolation = RigidbodyInterpolation2D.Interpolate;
        body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        body.sleepMode = RigidbodySleepMode2D.NeverSleep;

        CapsuleCollider2D capsule = player.AddComponent<CapsuleCollider2D>();
        capsule.direction = CapsuleDirection2D.Vertical;
        capsule.size = new Vector2(0.56f, 1.22f);
        capsule.offset = new Vector2(0f, 0.61f);
        capsule.sharedMaterial = GetOrCreateNoFriction();

        PlayerController2D controller = player.AddComponent<PlayerController2D>();

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = new Vector3(0f, -2f / LevelData.PixelsPerUnit, 0f);
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = litMaterial;
        renderer.sortingOrder = 10;
        PlayerAnimator2D animator = visual.AddComponent<PlayerAnimator2D>();
        animator.controller = controller;
        animator.spriteRenderer = renderer;
        animator.idle = Frames("idle", 4);
        animator.run = Frames("run", 8);
        animator.sprint = Frames("sprint", 8);
        animator.jump = Frames("jump", 2);
        animator.fall = Frames("fall", 2);
        animator.land = Frames("land", 1);
        if (animator.idle.Length > 0) renderer.sprite = animator.idle[0];

        GameObject shadow = new GameObject("Shadow");
        shadow.transform.SetParent(player.transform, false);
        SpriteRenderer shadowRenderer = shadow.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = LoadSprite("FX/blob_shadow");
        shadowRenderer.sharedMaterial = unlitMaterial;
        shadowRenderer.sortingOrder = 5;
        BlobShadow blob = shadow.AddComponent<BlobShadow>();
        blob.source = capsule;
        blob.spriteRenderer = shadowRenderer;

        // una luce tenue che segue il personaggio: lo tiene leggibile anche lontano dai lampioni
        GameObject rim = new GameObject("Soft Light");
        rim.transform.SetParent(player.transform, false);
        rim.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        Light2D light = rim.AddComponent<Light2D>();
        SetupPointLight(light, new Color(0.72f, 0.82f, 1f, 1f), 0.32f, 0.3f, 2.6f, 0.75f, 2.5f);

        return player;
    }

    static Sprite[] Frames(string clip, int count)
    {
        List<Sprite> list = new List<Sprite>();
        for (int i = 0; i < count; i++)
        {
            Sprite sprite = LoadSprite("Player/" + clip + "_" + i);
            if (sprite != null) list.Add(sprite);
        }
        return list.ToArray();
    }

    static PhysicsMaterial2D GetOrCreateNoFriction()
    {
        EnsureFolder("Assets", "Settings");
        const string path = "Assets/Settings/PlayerNoFriction.physicsMaterial2D";
        PhysicsMaterial2D material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(path);
        if (material != null) return material;
        material = new PhysicsMaterial2D("PlayerNoFriction");
        material.friction = 0f;
        material.bounciness = 0f;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // ------------------------------------------------------------------ neve
    static void CreateSnow(Camera cam)
    {
        Sprite flake = LoadSprite("FX/snowflake");
        GameObject go = new GameObject("Snow");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 7f, 10f);

        ParticleSystem particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = true;
        main.duration = 10f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 13f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.0625f, 0.125f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.55f), new Color(0.85f, 0.92f, 1f, 0.95f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 900;
        main.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
        main.playOnAwake = true;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(55f);

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(44f, 0.5f, 0.1f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.9f, 0.2f);
        velocity.y = new ParticleSystem.MinMaxCurve(-1.7f, -0.9f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = new ParticleSystem.MinMaxCurve(0.25f);
        noise.frequency = 0.3f;

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = 30;
        renderer.sharedMaterial = GetOrCreateSnowMaterial(flake);
    }

    static Material GetOrCreateSnowMaterial(Sprite flake)
    {
        EnsureFolder("Assets", "Materials");
        const string path = "Assets/Materials/Snow.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
        }
        if (flake != null) material.mainTexture = flake.texture;
        EditorUtility.SetDirty(material);
        return material;
    }

    // ------------------------------------------------------------------ utilita'
    static Sprite LoadSprite(string artPath)
    {
        Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(ArtRoot + artPath + ".png");
        if (sprite == null) Debug.LogWarning("Sila: sprite mancante: " + ArtRoot + artPath + ".png");
        return sprite;
    }

    /// <summary>Restituisce (creandolo se serve) un oggetto vuoto usato come cartella nella Hierarchy. Accetta "A/B".</summary>
    static Transform Group(string path)
    {
        Transform existing;
        if (groups.TryGetValue(path, out existing) && existing != null) return existing;
        Transform parent = null;
        string name = path;
        int slash = path.LastIndexOf('/');
        if (slash >= 0)
        {
            parent = Group(path.Substring(0, slash));
            name = path.Substring(slash + 1);
        }
        GameObject go = new GameObject(name);
        if (parent != null) go.transform.SetParent(parent, false);
        groups[path] = go.transform;
        return go.transform;
    }

    static void EnsureFolder(string parent, string name)
    {
        if (!AssetDatabase.IsValidFolder(parent + "/" + name)) AssetDatabase.CreateFolder(parent, name);
    }

    static void AddToBuildSettings(string scenePath)
    {
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
        scenes.RemoveAll(s => s.path == scenePath);
        scenes.Insert(0, new EditorBuildSettingsScene(scenePath, true));
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
