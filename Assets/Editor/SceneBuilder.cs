using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Costruisce la scena del gioco a partire dagli sprite in Assets/Art e dai dati in LevelData: un unico mondo continuo
/// (porto, citta', costa) senza cambi di scena. Imposta l'importazione pixel art (32 px per unita', filtro Point,
/// normal map), crea sfondi in parallasse divisi per luogo, terreno, piattaforme, luci 2D, camera, meteo che si ferma
/// su tetti e oggetti, rifiuti, cassonetti, cose da pulire e riparare, fusti da spingere, cartelli, abitanti,
/// il pescatore con il suo cane, la barca con cui arriva, la cutscene iniziale e il finale.
/// Parte da sola la prima volta che il progetto viene aperto; poi dal menu Sila > Ricostruisci il mondo di Nuuk.
/// </summary>
[InitializeOnLoad]
public static class SceneBuilder
{
    const string ArtRoot = "Assets/Art/";
    const string SceneFolder = "Assets/Scenes/";
    // le scene separate della versione "a livelli": sostituite dal mondo continuo
    static readonly string[] OldScenes =
    {
        "Assets/Scenes/Livello1_Porto.unity", "Assets/Scenes/Livello2_Citta.unity", "Assets/Scenes/Livello3_Costa.unity"
    };
    const string AutoKey = "Sila.SceneBuilder.AutoTried.World";
    const string RoofLayerName = "Tetti";      // tetti delle case sullo sfondo: fermano solo la pioggia "dietro"
    const string LaneLayerName = "Meteo";      // cabine e cassonetti sul piano del giocatore: fermano tutta la pioggia

    static readonly Dictionary<string, Transform> groups = new Dictionary<string, Transform>();
    static readonly Dictionary<string, LevelData.Art> artByPath = new Dictionary<string, LevelData.Art>();
    static Material litMaterial;
    static Material unlitMaterial;
    static LevelData.Level level;      // il livello in costruzione
    static int roofLayer;
    static int laneLayer;

    // riferimenti raccolti durante la costruzione e passati a DayNightCycle / WeatherSystem / CleanupManager
    static readonly List<Light2D> nightLights = new List<Light2D>();
    static readonly List<Light2D> auroraLights = new List<Light2D>();
    static readonly List<SpriteRenderer> nightSprites = new List<SpriteRenderer>();
    static readonly List<SpriteRenderer> tintedBackdrop = new List<SpriteRenderer>();
    static readonly List<SpriteRenderer> cloudRenderers = new List<SpriteRenderer>();
    static readonly List<SpriteRenderer> pollutionRenderers = new List<SpriteRenderer>();
    static readonly List<ParallaxLayer> auroraLayers = new List<ParallaxLayer>();
    static SpriteRenderer skyDusk, skyDay, sunRenderer, moonRenderer;
    static Light2D globalLight;
    static List<SpriteRenderer>[] zoneRenderers = new List<SpriteRenderer>[0];

    static SceneBuilder()
    {
        EditorApplication.delayCall += AutoBuild;
    }

    static string ScenePath(LevelData.Level l)
    {
        return SceneFolder + l.scene + ".unity";
    }

    static void AutoBuild()
    {
        bool current = File.Exists(ScenePath(LevelData.Levels[0]));
        foreach (string old in OldScenes) if (File.Exists(old)) current = false;      // progetto ancora "a livelli": va rifatto
        if (current) return;
        if (SessionState.GetBool(AutoKey, false)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            EditorApplication.delayCall += AutoBuild;
            return;
        }
        if (!File.Exists(ArtRoot + "Player/idle_0.png") || !File.Exists(ArtRoot + "Props/headland.png")) return;
        SessionState.SetBool(AutoKey, true);
        Build();
    }

    [MenuItem("Sila/Ricostruisci il mondo di Nuuk")]
    static void BuildFromMenu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Sila", "Esci dalla modalita' Play prima di ricostruire la scena.", "OK");
            return;
        }
        if (File.Exists(ScenePath(LevelData.Levels[0])) && !EditorUtility.DisplayDialog("Sila",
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
            EditorUtility.DisplayProgressBar("Sila", "Importazione degli sprite (pixel art, normal map)...", 0.1f);
            ConfigureImports();
            roofLayer = EnsureLayer(RoofLayerName, 4);
            laneLayer = EnsureLayer(LaneLayerName, 4);
            litMaterial = GetLitMaterial();
            unlitMaterial = GetUnlitMaterial();
            EnsureFolder("Assets", "Scenes");

            LevelData.Level[] levels = LevelData.Levels;
            for (int i = 0; i < levels.Length; i++)
            {
                EditorUtility.DisplayProgressBar("Sila", "Costruzione del mondo di " + levels[i].scene + "...", 0.25f + 0.7f * i / levels.Length);
                BuildLevel(levels[i]);
            }

            // elenco delle scene della build: il gioco per primo, poi le eventuali altre scene gia' presenti
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            foreach (LevelData.Level l in levels) scenes.Add(new EditorBuildSettingsScene(ScenePath(l), true));
            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (System.Array.IndexOf(OldScenes, existing.path) >= 0) continue;
                if (scenes.Exists(s => s.path == existing.path)) continue;
                scenes.Add(existing);
            }
            EditorBuildSettings.scenes = scenes.ToArray();

            foreach (string old in OldScenes)
                if (File.Exists(old)) AssetDatabase.DeleteAsset(old);

            AssetDatabase.SaveAssets();
            EditorSceneManager.OpenScene(ScenePath(levels[0]), OpenSceneMode.Single);
            Debug.Log("Sila: scena creata in " + ScenePath(levels[0]) + ". Premi Play: A/D per muoverti, SPAZIO per saltare, " +
                      "SHIFT per lo sprint, E per raccogliere, buttare, pulire e riparare.");
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    static void BuildLevel(LevelData.Level l)
    {
        level = l;
        groups.Clear();
        nightLights.Clear(); auroraLights.Clear(); nightSprites.Clear(); tintedBackdrop.Clear();
        cloudRenderers.Clear(); pollutionRenderers.Clear(); auroraLayers.Clear();
        skyDusk = null; skyDay = null; sunRenderer = null; moonRenderer = null; globalLight = null;
        zoneRenderers = new List<SpriteRenderer>[l.zones.Length];
        for (int i = 0; i < zoneRenderers.Length; i++) zoneRenderers[i] = new List<SpriteRenderer>();

        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Camera cam = CreateCamera();
        CreateGlobalLight();
        Volume postProcessing = CreatePostProcessing();
        CreateItems(cam);
        CreateLights();
        CreateColliders();
        GameObject player = CreatePlayer();
        PlayerController2D controller = player.GetComponent<PlayerController2D>();
        PlayerInteractor interactor = player.GetComponent<PlayerInteractor>();
        DogCompanion dog = CreateDog(controller);
        CreateTrash();
        CreateBins();
        CreateCleanables();
        CreateNpcs(player.transform);
        CreatePushables();
        CreateSigns(player.transform);
        Transform boatVisual = null;
        Transform boat = l.boat != null ? CreateBoat(out boatVisual) : null;

        int frontMask = (1 << 0) | (1 << laneLayer);
        int backMask = frontMask | (1 << roofLayer);
        ParticleSystem snowBack = CreateSnow(cam, true, backMask);
        ParticleSystem snow = CreateSnow(cam, false, frontMask);
        ParticleSystem rainBack = CreateRain(cam, true, backMask);
        ParticleSystem rain = CreateRain(cam, false, frontMask);
        SpriteRenderer smog = CreateSmog(cam);

        CameraFollow2D follow = cam.GetComponent<CameraFollow2D>();
        follow.target = player.transform;
        follow.controller = controller;

        // regia: meteo, ciclo giorno/notte, pulizia, umore del mondo, apertura del livello
        GameObject game = new GameObject("Game");
        WeatherSystem weather = game.AddComponent<WeatherSystem>();
        DayNightCycle cycle = game.AddComponent<DayNightCycle>();
        CleanupManager cleanup = game.AddComponent<CleanupManager>();
        WorldMood mood = game.AddComponent<WorldMood>();
        WorldZones zones = game.AddComponent<WorldZones>();
        OpeningCutscene opening = game.AddComponent<OpeningCutscene>();
        EndingCutscene ending = game.AddComponent<EndingCutscene>();
        TypeSound typing = game.AddComponent<TypeSound>();
        typing.clips = LoadClips("tock", 8);
        typing.lowClips = LoadClips("tock_low", 3);

        // suoni delle azioni, sottofondi e musica (tutti a volume basso: si regolano da questi componenti)
        Sfx sfx = game.AddComponent<Sfx>();
        sfx.stepSnow = LoadClips("step_snow", 4);
        sfx.stepWood = LoadClips("step_wood", 3);
        sfx.jump = LoadClip("jump");
        sfx.land = LoadClip("land");
        sfx.pickup = LoadClips("pickup", 3);
        sfx.bin = LoadClip("bin");
        sfx.net = LoadClips("net", 3);
        sfx.barrelIn = LoadClip("barrel_in");
        sfx.sign = LoadClip("sign");
        sfx.workLoop = LoadClip("loop_scrub");
        sfx.rollLoop = LoadClip("loop_roll");
        sfx.done = LoadClip("done");
        sfx.zone = LoadClip("zone");
        sfx.finale = LoadClip("finale");
        sfx.sparkle = LoadClips("sparkle", 3);

        Ambience ambience = game.AddComponent<Ambience>();
        ambience.wind = LoadClip("amb_wind");
        ambience.rain = LoadClip("amb_rain");
        ambience.sea = LoadClip("amb_sea");
        ambience.boat = LoadClip("amb_boat");
        ambience.weather = weather;
        ambience.opening = opening;
        ambience.listener = cam.transform;
        if (l.zones.Length > 2) ambience.coastFromX = l.zones[2].fromX;

        GameObject musicObject = new GameObject("Music");
        musicObject.transform.SetParent(game.transform, false);
        MusicDirector music = musicObject.AddComponent<MusicDirector>();
        music.drone = LoadClip("music_drone");
        music.pad = LoadClip("music_pad");
        music.pluck = LoadClip("music_pluck");
        music.bells = LoadClip("music_bells");
        music.cleanup = cleanup;

        PlayerAudio steps = player.AddComponent<PlayerAudio>();
        steps.controller = controller;

        zones.cameraTransform = cam.transform;
        zones.player = player.transform;
        zones.zones = new WorldZones.Zone[l.zones.Length];
        for (int i = 0; i < l.zones.Length; i++)
        {
            WorldZones.Zone zone = new WorldZones.Zone();
            zone.name = l.zones[i].name;
            zone.title = l.zones[i].title;
            zone.subtitle = l.zones[i].subtitle;
            zone.doneText = l.zones[i].doneText;
            zone.fromX = l.zones[i].fromX;
            zone.toX = l.zones[i].toX;
            zone.backdrops = zoneRenderers[i].ToArray();
            zones.zones[i] = zone;
        }

        weather.current = (WeatherKind)Mathf.Clamp(l.startWeather, 0, 2);
        weather.snow = snow;
        weather.rain = rain;
        weather.snowBack = snowBack;
        weather.rainBack = rainBack;
        weather.clouds = cloudRenderers.ToArray();
        weather.cycle = cycle;
        weather.clearBias = 0f;
        weather.weatherOnlyLayers = roofLayer == laneLayer ? new int[] { roofLayer } : new int[] { roofLayer, laneLayer };

        cycle.ApplyDefaultColors();
        cycle.timeOfDay = l.startHour;
        cycle.weather = weather;
        cycle.cameraTransform = cam.transform;
        cycle.globalLight = globalLight;
        cycle.nightLights = nightLights.ToArray();
        cycle.auroraLights = auroraLights.ToArray();
        cycle.nightSprites = nightSprites.ToArray();
        cycle.tintedBackdrop = tintedBackdrop.ToArray();
        cycle.auroraLayers = auroraLayers.ToArray();
        cycle.skyDusk = skyDusk;
        cycle.skyDay = skyDay;
        cycle.sun = sunRenderer;
        cycle.moon = moonRenderer;
        cycle.postProcessing = postProcessing;

        cleanup.cycle = cycle;
        cleanup.weather = weather;
        cleanup.player = interactor;
        cleanup.pollution = pollutionRenderers.ToArray();
        cleanup.zones = zones;
        cleanup.worldName = l.scene;
        cleanup.sparkleSprite = LoadSprite("FX/sparkle");
        cleanup.sparkleMaterial = unlitMaterial;

        mood.cleanup = cleanup;
        mood.weather = weather;
        mood.cycle = cycle;
        mood.postProcessing = postProcessing;
        mood.smog = smog;

        // cutscene iniziale (l'arrivo in barca) e finale
        opening.title = l.storyTitle;
        opening.subtitle = l.storySubtitle;
        opening.lines = l.openingLines;
        opening.cameraFollow = follow;
        opening.typing = typing;
        if (boat != null)
        {
            opening.boat = boat;
            opening.boatVisual = boatVisual;
            opening.fromX = l.boat.fromX;
            opening.toX = l.boat.x;
            opening.seconds = l.boat.seconds;
            opening.player = controller;
            opening.playerBody = player.GetComponent<Rigidbody2D>();
            opening.dog = dog;
            opening.playerOffsetX = l.boat.playerOffsetX;
            opening.dogOffsetX = l.boat.dogOffsetX;
            opening.seaMinX = l.boat.fromX - 40f;
        }
        ending.cleanup = cleanup;
        ending.cycle = cycle;
        ending.player = controller;
        ending.cameraFollow = follow;
        ending.title = l.storyTitle;
        ending.lines = l.endingLines;
        ending.typing = typing;

        ControlsHint hint = new GameObject("Controls Hint").AddComponent<ControlsHint>();
        hint.startDelay = 1.0f;

        EditorSceneManager.SaveScene(scene, ScenePath(l));
    }

    /// <summary>Restituisce l'indice del livello fisico con quel nome, creandolo nelle impostazioni del progetto se manca.</summary>
    static int EnsureLayer(string name, int fallback)
    {
        int existing = LayerMask.NameToLayer(name);
        if (existing >= 0) return existing;
        Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
        if (assets != null && assets.Length > 0)
        {
            SerializedObject manager = new SerializedObject(assets[0]);
            SerializedProperty layers = manager.FindProperty("layers");
            if (layers != null && layers.isArray)
            {
                for (int i = 8; i < layers.arraySize; i++)
                {
                    SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                    if (!string.IsNullOrEmpty(slot.stringValue)) continue;
                    slot.stringValue = name;
                    manager.ApplyModifiedPropertiesWithoutUndo();
                    AssetDatabase.SaveAssets();
                    return i;
                }
            }
        }
        Debug.LogWarning("Sila: impossibile creare il livello fisico '" + name + "', uso il livello " + fallback + ".");
        return fallback;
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
        go.transform.position = new Vector3(level.cameraStart.x, level.cameraStart.y, -10f);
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
        follow.offset = new Vector2(0f, level.cameraStart.y);
        follow.groundY = 0f;
        follow.minX = level.minX;
        follow.maxX = level.maxX;
        follow.minY = level.cameraStart.y;
        return cam;
    }

    static void CreateGlobalLight()
    {
        GameObject go = new GameObject("Global Light 2D");
        go.transform.SetParent(Group("Lights"), false);
        Light2D light = go.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Global;
        light.color = LevelData.GlobalLightColor;
        light.intensity = LevelData.GlobalLightIntensity;
        TargetAllSortingLayers(light);
        globalLight = light;
    }

    static void CreateLights()
    {
        Sprite glow = LoadSprite("FX/glow");
        foreach (LevelData.PointLight data in level.lights)
        {
            GameObject go = new GameObject(data.group.EndsWith("s") ? data.group.Substring(0, data.group.Length - 1) : data.group);
            go.transform.SetParent(Group("Lights/" + data.group), false);
            go.transform.position = new Vector3(data.x, data.y, 0f);
            Light2D light = go.AddComponent<Light2D>();
            Color color = new Color(data.r, data.g, data.b, 1f);
            SetupPointLight(light, color, data.intensity, data.inner, data.outer, data.falloff, 2.2f);
            if (data.group == "AuroraLights") auroraLights.Add(light);
            else nightLights.Add(light);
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
                nightSprites.Add(renderer);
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

    static Volume CreatePostProcessing()
    {
        GameObject go = new GameObject("Post Processing");
        Volume volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 1f;
        volume.sharedProfile = GetOrCreateVolumeProfile();
        return volume;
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
        bloom.threshold.Override(1.0f);
        bloom.intensity.Override(0.3f);
        bloom.scatter.Override(0.5f);

        Vignette vignette = GetOrAddOverride<Vignette>(profile);
        vignette.intensity.Override(0.24f);
        vignette.smoothness.Override(0.45f);

        ColorAdjustments grading = GetOrAddOverride<ColorAdjustments>(profile);
        grading.contrast.Override(3f);
        grading.saturation.Override(0f);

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
        foreach (LevelData.Item item in level.items)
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
            if (item.zone >= 0 && item.zone < zoneRenderers.Length) zoneRenderers[item.zone].Add(renderer);

            bool celestial = item.group == "Sun" || item.group == "Moon";
            if (!celestial && (item.parallaxX != 0f || item.parallaxY != 0f))
            {
                ParallaxLayer parallax = go.AddComponent<ParallaxLayer>();
                parallax.cameraTransform = cam.transform;
                parallax.factor = new Vector2(item.parallaxX, item.parallaxY);
                if (item.group == "Aurora")
                {
                    parallax.driftAmplitude = new Vector2(0.9f, 0.18f);
                    parallax.driftSpeed = 0.11f;
                    parallax.alphaPulse = 0.28f;
                    auroraLayers.Add(parallax);
                }
                else if (item.group == "Clouds")
                {
                    parallax.wrapWidth = 48f;
                    parallax.scrollSpeed = 0.16f;
                }
            }

            switch (item.group)
            {
                case "Backdrop": tintedBackdrop.Add(renderer); break;
                case "Water": tintedBackdrop.Add(renderer); break;
                case "Pollution": tintedBackdrop.Add(renderer); pollutionRenderers.Add(renderer); break;
                case "SeaTrash": pollutionRenderers.Add(renderer); break;      // rifiuti alla deriva: svaniscono pulendo
                case "NightGlow": nightSprites.Add(renderer); break;
                case "Clouds": cloudRenderers.Add(renderer); break;
                case "SkyDusk": skyDusk = renderer; break;
                case "SkyDay": skyDay = renderer; break;
                case "Sun": sunRenderer = renderer; break;
                case "Moon": moonRenderer = renderer; break;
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

            AddEmissive(go.transform, item.sprite, item.order + 1);
        }
    }

    /// <summary>Se lo sprite ha una versione "_emit" (finestre accese, lampade) la aggiunge come figlio visibile di notte.</summary>
    static void AddEmissive(Transform parent, string spritePath, int order)
    {
        LevelData.Art art;
        if (!artByPath.TryGetValue(spritePath, out art) || !art.emit) return;
        Sprite emissive = LoadSprite(spritePath + "_emit");
        if (emissive == null) return;
        GameObject glow = new GameObject("Emissive");
        glow.transform.SetParent(parent, false);
        SpriteRenderer glowRenderer = glow.AddComponent<SpriteRenderer>();
        glowRenderer.sprite = emissive;
        glowRenderer.sharedMaterial = unlitMaterial;
        glowRenderer.sortingOrder = order;
        nightSprites.Add(glowRenderer);
    }

    static void CreateColliders()
    {
        Transform parent = Group("Colliders");
        for (int i = 0; i < level.ground.Length; i++)
            AddBox(parent, "Ground", level.ground[i].center, level.ground[i].size, 0);

        // i muri ai bordi fermano il personaggio ma non la pioggia (livello "Ignore Raycast")
        float wallHeight = 40f;
        AddBox(parent, "Wall Left", new Vector2(level.wallLeft - 0.5f, wallHeight * 0.5f - 2f), new Vector2(1f, wallHeight), 2);
        AddBox(parent, "Wall Right", new Vector2(level.wallRight + 0.5f, wallHeight * 0.5f - 2f), new Vector2(1f, wallHeight), 2);

        // profili su cui si fermano pioggia e neve: tetti delle case, cabine, cassonetti
        Transform roofs = Group("Colliders/Meteo");
        foreach (LevelData.Roof roof in level.roofs)
        {
            if (roof.points == null || roof.points.Length < 2) continue;
            GameObject go = new GameObject(roof.lane ? "Profilo oggetto" : "Tetto");
            go.transform.SetParent(roofs, false);
            go.layer = roof.lane ? laneLayer : roofLayer;
            EdgeCollider2D edge = go.AddComponent<EdgeCollider2D>();
            edge.points = roof.points;
        }
    }

    static void AddBox(Transform parent, string name, Vector2 center, Vector2 size, int layer)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3(center.x, center.y, 0f);
        go.layer = layer;
        BoxCollider2D box = go.AddComponent<BoxCollider2D>();
        box.size = size;
    }

    // ------------------------------------------------------------------ personaggi
    static GameObject CreatePlayer()
    {
        GameObject player = new GameObject("Player");
        player.transform.position = new Vector3(level.playerStart.x, level.playerStart.y, 0f);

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
        PlayerInteractor interactor = player.AddComponent<PlayerInteractor>();
        interactor.controller = controller;

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(player.transform, false);
        visual.transform.localPosition = new Vector3(0f, -2f / LevelData.PixelsPerUnit, 0f);
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = litMaterial;
        renderer.sortingOrder = 10;
        PlayerAnimator2D animator = visual.AddComponent<PlayerAnimator2D>();
        animator.controller = controller;
        animator.interactor = interactor;
        animator.spriteRenderer = renderer;
        animator.idle = FramesIn("Player", "idle", 4);
        animator.run = FramesIn("Player", "run", 8);
        animator.sprint = FramesIn("Player", "sprint", 8);
        animator.jump = FramesIn("Player", "jump", 2);
        animator.fall = FramesIn("Player", "fall", 2);
        animator.land = FramesIn("Player", "land", 1);
        animator.scrub = FramesIn("Player", "scrub", 4);
        animator.pick = FramesIn("Player", "pick", 1);
        if (animator.idle.Length > 0) renderer.sprite = animator.idle[0];

        AddShadow(player.transform, "FX/blob_shadow");

        // una luce tenue che segue il personaggio: lo tiene leggibile anche lontano dai lampioni
        GameObject rim = new GameObject("Soft Light");
        rim.transform.SetParent(player.transform, false);
        rim.transform.localPosition = new Vector3(0f, 0.9f, 0f);
        Light2D light = rim.AddComponent<Light2D>();
        SetupPointLight(light, new Color(0.72f, 0.82f, 1f, 1f), 0.34f, 0.3f, 2.8f, 0.75f, 2.5f);
        nightLights.Add(light);

        return player;
    }

    static void AddShadow(Transform owner, string spritePath)
    {
        GameObject shadow = new GameObject("Shadow");
        shadow.transform.SetParent(owner, false);
        SpriteRenderer shadowRenderer = shadow.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = LoadSprite(spritePath);
        shadowRenderer.sharedMaterial = unlitMaterial;
        shadowRenderer.sortingOrder = 5;
        BlobShadow blob = shadow.AddComponent<BlobShadow>();
        blob.target = owner;
        blob.spriteRenderer = shadowRenderer;
        blob.groundMask = 1;      // solo il livello fisico Default: terreno, casse, piattaforme, ponte della barca
    }

    static DogCompanion CreateDog(PlayerController2D owner)
    {
        GameObject dog = new GameObject("Dog");
        dog.transform.position = new Vector3(level.dogStart.x, level.dogStart.y, 0f);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(dog.transform, false);
        visual.transform.localPosition = new Vector3(0f, -1f / LevelData.PixelsPerUnit, 0f);
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sharedMaterial = litMaterial;
        renderer.sortingOrder = 9;

        DogCompanion companion = dog.AddComponent<DogCompanion>();
        companion.player = owner;
        companion.visual = visual.transform;
        companion.spriteRenderer = renderer;
        companion.idle = FramesIn("Dog", "idle", 4);
        companion.run = FramesIn("Dog", "run", 6);
        companion.jump = FramesIn("Dog", "jump", 2);
        if (companion.idle.Length > 0) renderer.sprite = companion.idle[0];

        AddShadow(dog.transform, "FX/blob_shadow_small");
        return companion;
    }

    static void CreateNpcs(Transform player)
    {
        foreach (LevelData.Npc data in level.npcs)
        {
            GameObject npc = new GameObject("Abitante " + data.style);
            npc.transform.SetParent(Group("Abitanti"), false);
            npc.transform.position = new Vector3(data.x, data.y, 0f);

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(npc.transform, false);
            visual.transform.localPosition = new Vector3(0f, -2f / LevelData.PixelsPerUnit, 0f);
            SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = litMaterial;
            renderer.sortingOrder = 8;

            NpcWalker walker = npc.AddComponent<NpcWalker>();
            walker.spriteRenderer = renderer;
            walker.visual = visual.transform;
            walker.player = player;
            walker.idle = FramesIn("Npc", data.style + "_idle", 4);
            walker.walk = FramesIn("Npc", data.style + "_walk", 8);
            walker.minX = data.minX;
            walker.maxX = data.maxX;
            walker.lines = data.lines;
            if (walker.idle.Length > 0) renderer.sprite = walker.idle[0];

            AddShadow(npc.transform, "FX/blob_shadow");
        }
    }

    /// <summary>La barca del pescatore: ponte su cui si cammina, profilo per la pioggia, parte disegnata che dondola.</summary>
    static Transform CreateBoat(out Transform visualTransform)
    {
        LevelData.Boat data = level.boat;
        GameObject boat = new GameObject("Barca");
        boat.transform.position = new Vector3(data.x, data.y, 0f);
        Rigidbody2D body = boat.AddComponent<Rigidbody2D>();
        body.bodyType = RigidbodyType2D.Kinematic;
        BoxCollider2D deck = boat.AddComponent<BoxCollider2D>();
        deck.size = new Vector2(data.colW, data.colH);
        deck.offset = new Vector2(data.colX, data.colY);

        GameObject visual = new GameObject("Visual");
        visual.transform.SetParent(boat.transform, false);
        SpriteRenderer renderer = visual.AddComponent<SpriteRenderer>();
        renderer.sprite = LoadSprite(data.sprite);
        renderer.sharedMaterial = litMaterial;
        renderer.sortingOrder = 1;
        AddEmissive(visual.transform, data.sprite, 2);

        if (data.roof != null && data.roof.Length >= 2)
        {
            GameObject profile = new GameObject("Profilo meteo");
            profile.transform.SetParent(boat.transform, false);
            profile.layer = laneLayer;
            EdgeCollider2D edge = profile.AddComponent<EdgeCollider2D>();
            edge.points = data.roof;
        }
        visualTransform = visual.transform;
        return boat.transform;
    }

    // ------------------------------------------------------------------ rifiuti, cassonetti, cose da pulire
    static void CreateTrash()
    {
        Sprite glow = LoadSprite("FX/glow");
        foreach (LevelData.Trash data in level.trash)
        {
            Sprite sprite = LoadSprite(data.sprite);
            if (sprite == null) continue;
            GameObject go = new GameObject(Path.GetFileName(data.sprite));
            go.transform.SetParent(Group("Trash"), false);
            go.transform.position = new Vector3(data.x, data.y, 0f);

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = litMaterial;
            renderer.sortingOrder = 6;

            TrashItem item = go.AddComponent<TrashItem>();
            item.spriteRenderer = renderer;
            item.reach = 0.95f;
            item.promptHeight = 0.85f;

            if (glow != null)
            {
                GameObject halo = new GameObject("Glow");
                halo.transform.SetParent(go.transform, false);
                halo.transform.localPosition = new Vector3(0f, 0.25f, 0f);
                SpriteRenderer haloRenderer = halo.AddComponent<SpriteRenderer>();
                haloRenderer.sprite = glow;
                haloRenderer.sharedMaterial = unlitMaterial;
                haloRenderer.color = new Color(1f, 0.95f, 0.62f, 0.22f);
                haloRenderer.sortingOrder = 5;
                item.glow = haloRenderer;
            }
        }
    }

    static void CreateBins()
    {
        Sprite sprite = LoadSprite("Props/bin");
        foreach (Vector2 position in level.bins)
        {
            GameObject go = new GameObject("Cassonetto");
            go.transform.SetParent(Group("Cassonetti"), false);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = litMaterial;
            renderer.sortingOrder = 3;
            TrashBin bin = go.AddComponent<TrashBin>();
            bin.reach = 1.2f;
            bin.promptHeight = 1.3f;
        }
    }

    static void CreateCleanables()
    {
        foreach (LevelData.Cleanable data in level.cleanables)
        {
            Sprite sprite = LoadSprite(data.sprite);
            if (sprite == null) continue;
            GameObject go = new GameObject("Da sistemare " + Path.GetFileName(data.sprite));
            go.transform.SetParent(Group("Da pulire"), false);
            go.transform.position = new Vector3(data.x, data.y, 0f);

            GameObject dirtObject = new GameObject("Sporco");
            dirtObject.transform.SetParent(go.transform, false);
            SpriteRenderer renderer = dirtObject.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = litMaterial;
            renderer.sortingOrder = data.order;

            Cleanable cleanable = go.AddComponent<Cleanable>();
            cleanable.dirt = renderer;
            cleanable.seconds = data.seconds;
            cleanable.mashCount = data.mash;
            cleanable.rise = data.rise;
            cleanable.label = data.label;
            cleanable.low = data.low;
            cleanable.reach = data.low ? 1.0f : 1.15f;
            // il suggerimento compare sopra lo sporco: l'altezza segue quella dello sprite
            float top = sprite.bounds.max.y;
            cleanable.promptHeight = Mathf.Max(data.low ? 0.75f : 1.0f, top + 0.25f);
            cleanable.sparkleArea = new Vector2(Mathf.Max(0.6f, sprite.bounds.size.x), Mathf.Max(0.3f, sprite.bounds.size.y));

            if (!string.IsNullOrEmpty(data.reveal))
            {
                Sprite clean = LoadSprite(data.reveal);
                if (clean != null)
                {
                    GameObject cleanObject = new GameObject("Pulito");
                    cleanObject.transform.SetParent(go.transform, false);
                    SpriteRenderer cleanRenderer = cleanObject.AddComponent<SpriteRenderer>();
                    cleanRenderer.sprite = clean;
                    cleanRenderer.sharedMaterial = litMaterial;
                    cleanRenderer.sortingOrder = data.order - 1;
                    cleanable.reveal = cleanRenderer;
                }
            }
            if (data.fx == "drip" || data.fx == "smoke")
                cleanable.stopParticles = CreateFx(go.transform, data.fx == "smoke", new Vector3(data.fxX, data.fxY, 0f), data.order + 1);
            // tono del suono di lavoro: valvola e pala sono piu' gravi della spazzola
            cleanable.workPitch = data.fx == "drip" ? 0.7f : (data.fx == "smoke" ? 0.85f : (data.low ? 0.9f : 1f));
            if (data.fx == "smoke")
            {
                AudioSource crackle = go.AddComponent<AudioSource>();
                crackle.clip = LoadClip("amb_fire");
                crackle.loop = true;
                crackle.playOnAwake = true;
                crackle.spatialBlend = 0f;
                crackle.volume = 0f;
                cleanable.hum = crackle;
            }
        }
    }

    /// <summary>Gocce scure che cadono da una perdita (smoke = false) oppure il fumo di un rogo (smoke = true).</summary>
    static ParticleSystem CreateFx(Transform parent, bool smoke, Vector3 localPosition, int order)
    {
        GameObject go = new GameObject(smoke ? "Fumo" : "Gocce");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPosition;
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);

        ParticleSystem particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.duration = 4f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.playOnAwake = true;
        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Cone;
        if (smoke)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.2f, 3.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.5f, 1.0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.5f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.30f, 0.30f, 0.33f, 0.55f), new Color(0.45f, 0.45f, 0.48f, 0.75f));
            main.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
            main.maxParticles = 80;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(9f);
            shape.angle = 14f;
            shape.radius = 0.35f;
            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.5f, -0.15f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.2f, 0.5f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            ParticleSystem.SizeOverLifetimeModule size = particles.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.6f, 1f, 1.8f));
        }
        else
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.0625f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.09f, 0.09f, 0.16f, 1f));
            main.gravityModifier = new ParticleSystem.MinMaxCurve(1.2f);
            main.maxParticles = 12;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(3.5f);
            shape.angle = 0f;
            shape.radius = 0.01f;
        }

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(smoke ? 0f : 1f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(smoke ? 0f : 1f, 1f) });
        fade.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = order;
        renderer.sharedMaterial = smoke ? GetOrCreateParticleMaterial("Smoke", LoadSprite("FX/smoke"))
                                        : GetOrCreateParticleMaterial("Rain", LoadSprite("FX/raindrop"));
        return particles;
    }

    /// <summary>Fusti arrugginiti da spingere e cassoni in cui farli finire.</summary>
    static void CreatePushables()
    {
        Sprite skipSprite = LoadSprite("Props/skip");
        foreach (Vector2 position in level.skips)
        {
            GameObject go = new GameObject("Cassone di raccolta");
            go.transform.SetParent(Group("Cassoni"), false);
            go.transform.position = new Vector3(position.x, position.y, 0f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = skipSprite;
            renderer.sharedMaterial = litMaterial;
            renderer.sortingOrder = 4;      // davanti al fusto, che cosi' "ci entra"
            go.AddComponent<ScrapSkip>();
        }

        Sprite barrelSprite = LoadSprite("Props/barrel_rust");
        foreach (Vector2 position in level.pushables)
        {
            GameObject go = new GameObject("Fusto arrugginito");
            go.transform.SetParent(Group("Fusti"), false);
            go.transform.position = new Vector3(position.x, position.y + 0.02f, 0f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = barrelSprite;
            renderer.sharedMaterial = litMaterial;
            renderer.sortingOrder = 3;

            Rigidbody2D body = go.AddComponent<Rigidbody2D>();
            body.mass = 2.5f;
            body.gravityScale = 3f;
            body.linearDamping = 2.5f;
            body.freezeRotation = true;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            float w = barrelSprite != null ? barrelSprite.bounds.size.x : 0.6f;
            float h = barrelSprite != null ? barrelSprite.bounds.size.y : 0.85f;
            box.size = new Vector2(w - 0.06f, h - 0.06f);
            box.offset = new Vector2(0f, h * 0.5f);

            PushableWaste pushable = go.AddComponent<PushableWaste>();
            pushable.spriteRenderer = renderer;
            pushable.reach = 1.3f;
            pushable.promptHeight = h + 0.3f;
        }
    }

    /// <summary>Cartelli con i fatti reali sull'inquinamento in Groenlandia.</summary>
    static void CreateSigns(Transform player)
    {
        Sprite sprite = LoadSprite("Props/sign");
        foreach (LevelData.Sign data in level.signs)
        {
            GameObject go = new GameObject("Cartello");
            go.transform.SetParent(Group("Cartelli"), false);
            go.transform.position = new Vector3(data.x, data.y, 0f);
            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sharedMaterial = litMaterial;
            renderer.sortingOrder = -6;
            InfoSign sign = go.AddComponent<InfoSign>();
            sign.player = player;
            sign.text = data.text;
            sign.source = data.source;
        }
    }

    static Sprite[] FramesIn(string folder, string clip, int count)
    {
        List<Sprite> list = new List<Sprite>();
        for (int i = 0; i < count; i++)
        {
            Sprite sprite = LoadSprite(folder + "/" + clip + "_" + i);
            if (sprite != null) list.Add(sprite);
        }
        return list.ToArray();
    }

    /// <summary>Carica i suoni Assets/Audio/&lt;name&gt;_0.wav, _1.wav... (generati da Tools/ArtGenerator/gen_audio.py).</summary>
    static AudioClip[] LoadClips(string name, int count)
    {
        List<AudioClip> list = new List<AudioClip>();
        for (int i = 0; i < count; i++)
        {
            string path = "Assets/Audio/" + name + "_" + i + ".wav";
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (clip != null) list.Add(clip);
            else Debug.LogWarning("Sila: suono mancante: " + path);
        }
        return list.ToArray();
    }

    static AudioClip LoadClip(string name)
    {
        string path = "Assets/Audio/" + name + ".wav";
        AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        if (clip == null) Debug.LogWarning("Sila: suono mancante: " + path);
        return clip;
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

    // ------------------------------------------------------------------ neve, pioggia, smog
    /// <summary>
    /// Fa urtare le particelle con i collider 2D dei livelli indicati: quando toccano terreno, tetti o oggetti spariscono
    /// (e, se c'e' un sotto-emettitore, lasciano uno schizzo o un fiocco posato).
    /// </summary>
    static void SetupCollision(ParticleSystem particles, int layerMask, ParticleSystem onHit)
    {
        ParticleSystem.CollisionModule collision = particles.collision;
        collision.enabled = true;
        collision.type = ParticleSystemCollisionType.World;
        collision.mode = ParticleSystemCollisionMode.Collision2D;
        collision.collidesWith = layerMask;
        collision.dampen = new ParticleSystem.MinMaxCurve(1f);
        collision.bounce = new ParticleSystem.MinMaxCurve(0f);
        collision.lifetimeLoss = new ParticleSystem.MinMaxCurve(1f);     // chi tocca sparisce
        collision.radiusScale = 0.5f;
        collision.quality = ParticleSystemCollisionQuality.High;
        collision.enableDynamicColliders = true;
        collision.maxCollisionShapes = 256;
        collision.sendCollisionMessages = false;

        if (onHit != null)
        {
            ParticleSystem.SubEmittersModule sub = particles.subEmitters;
            sub.enabled = true;
            sub.AddSubEmitter(onHit, ParticleSystemSubEmitterType.Collision, ParticleSystemSubEmitterProperties.InheritNothing);
        }
    }

    /// <summary>Schizzo di una goccia (rain = true) oppure fiocco che resta posato un attimo e si scioglie.</summary>
    static ParticleSystem CreateImpact(Transform parent, string name, bool rain, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);     // il cono punta verso l'alto

        ParticleSystem particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = false;
        main.playOnAwake = false;
        main.duration = 1f;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = rain ? 500 : 400;
        if (rain)
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.14f, 0.26f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.2f, 2.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.0625f, 0.09375f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(0.80f, 0.90f, 1f, 0.55f), new Color(0.92f, 0.96f, 1f, 0.9f));
            main.gravityModifier = new ParticleSystem.MinMaxCurve(1.4f);
        }
        else
        {
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.0625f, 0.125f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.7f), new Color(0.88f, 0.94f, 1f, 1f));
            main.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
        }

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(0f);
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)(rain ? 2 : 1)) });

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = rain;
        if (rain)
        {
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 50f;
            shape.radius = 0.02f;
        }

        ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
        fade.enabled = true;
        Gradient gradient = new Gradient();
        gradient.SetKeys(
            new GradientColorKey[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new GradientAlphaKey[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, rain ? 0.4f : 0.6f), new GradientAlphaKey(0f, 1f) });
        fade.color = new ParticleSystem.MinMaxGradient(gradient);

        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = order;
        renderer.sharedMaterial = rain ? GetOrCreateParticleMaterial("Splash", LoadSprite("FX/splash"))
                                       : GetOrCreateParticleMaterial("Snow", LoadSprite("FX/snowflake"));
        return particles;
    }

    static ParticleSystem CreateSnow(Camera cam, bool back, int layerMask)
    {
        Sprite flake = LoadSprite("FX/snowflake");
        GameObject go = new GameObject(back ? "Snow (dietro, si posa sui tetti)" : "Snow");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 7f, 10f);

        ParticleSystem particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = false;
        main.duration = 10f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(9f, 13f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
        main.startSize = back ? new ParticleSystem.MinMaxCurve(0.0625f) : new ParticleSystem.MinMaxCurve(0.0625f, 0.125f);
        main.startColor = back
            ? new ParticleSystem.MinMaxGradient(new Color(0.86f, 0.92f, 1f, 0.45f), new Color(0.92f, 0.96f, 1f, 0.8f))
            : new ParticleSystem.MinMaxGradient(new Color(1f, 1f, 1f, 0.55f), new Color(0.85f, 0.92f, 1f, 0.95f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 700;
        main.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
        main.playOnAwake = true;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(0f);   // lo decide WeatherSystem

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(44f, 0.5f, 0.1f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.9f, 0.2f);
        velocity.y = back ? new ParticleSystem.MinMaxCurve(-1.4f, -0.8f) : new ParticleSystem.MinMaxCurve(-1.7f, -0.9f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        ParticleSystem.NoiseModule noise = particles.noise;
        noise.enabled = true;
        noise.strength = new ParticleSystem.MinMaxCurve(0.25f);
        noise.frequency = 0.3f;

        int order = back ? -17 : 30;
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortingOrder = order;
        renderer.sharedMaterial = GetOrCreateParticleMaterial("Snow", flake);

        SetupCollision(particles, layerMask, CreateImpact(go.transform, "Fiocco posato", false, order));
        return particles;      // l'avvio lo da' WeatherSystem.Start
    }

    static ParticleSystem CreateRain(Camera cam, bool back, int layerMask)
    {
        Sprite drop = LoadSprite("FX/raindrop");
        GameObject go = new GameObject(back ? "Rain (dietro, batte sui tetti)" : "Rain");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(2f, 7f, 10f);

        ParticleSystem particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.prewarm = false;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.9f, 1.2f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.0625f);
        main.startColor = back
            ? new ParticleSystem.MinMaxGradient(new Color(0.70f, 0.82f, 0.98f, 0.30f), new Color(0.80f, 0.90f, 1f, 0.55f))
            : new ParticleSystem.MinMaxGradient(new Color(0.78f, 0.88f, 1f, 0.45f), new Color(0.88f, 0.94f, 1f, 0.8f));
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 900;
        main.gravityModifier = new ParticleSystem.MinMaxCurve(0f);
        main.playOnAwake = true;

        ParticleSystem.EmissionModule emission = particles.emission;
        emission.enabled = true;
        emission.rateOverTime = new ParticleSystem.MinMaxCurve(0f);   // lo decide WeatherSystem

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(46f, 0.5f, 0.1f);

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-3.4f, -2.4f);
        velocity.y = back ? new ParticleSystem.MinMaxCurve(-15f, -12.5f) : new ParticleSystem.MinMaxCurve(-17f, -14f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        int order = back ? -16 : 31;
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.Stretch;   // gocce allungate lungo la direzione di caduta
        renderer.lengthScale = back ? 4f : 5f;
        renderer.velocityScale = 0f;
        renderer.cameraVelocityScale = 0f;
        renderer.sortingOrder = order;
        renderer.sharedMaterial = GetOrCreateParticleMaterial("Rain", drop);

        SetupCollision(particles, layerMask, CreateImpact(go.transform, "Schizzo", true, order));
        return particles;
    }

    /// <summary>Velo grigio davanti a tutto: e' pieno a livello sporco e svanisce pulendo (lo regola WorldMood).</summary>
    static SpriteRenderer CreateSmog(Camera cam)
    {
        Sprite sprite = LoadSprite("Backgrounds/smog");
        if (sprite == null) return null;
        GameObject go = new GameObject("Smog");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, 0f, 10f);
        go.transform.localScale = new Vector3(1.04f, 1.04f, 1f);     // un filo piu' grande dell'inquadratura
        SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
        renderer.sprite = sprite;
        renderer.sharedMaterial = unlitMaterial;
        renderer.sortingOrder = 40;
        renderer.color = new Color(1f, 1f, 1f, 0.30f);
        return renderer;
    }

    static Material GetOrCreateParticleMaterial(string name, Sprite flake)
    {
        EnsureFolder("Assets", "Materials");
        string path = "Assets/Materials/" + name + ".mat";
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
}
