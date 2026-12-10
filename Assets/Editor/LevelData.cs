// Descrive gli sprite e, per ogni livello, disposizione, luci, rifiuti, cose da pulire e abitanti usati da SceneBuilder.
using UnityEngine;

public static class LevelData
{
    public const int PixelsPerUnit = 32;
    public const int ReferenceWidth = 480;
    public const int ReferenceHeight = 270;
    public static readonly Color GlobalLightColor = new Color(0.5f, 0.6f, 1f, 1f);
    public const float GlobalLightIntensity = 0.62f;

    public struct Art
    {
        public string path; public float pivotX, pivotY; public bool normal, emit;
        public Art(string path, float pivotX, float pivotY, bool normal, bool emit)
        { this.path = path; this.pivotX = pivotX; this.pivotY = pivotY; this.normal = normal; this.emit = emit; }
    }

    public struct Item
    {
        public string sprite, group; public float x, y; public int order; public bool lit, flip, oneWay;
        public float parallaxX, parallaxY, alpha, colW, colH, colX, colY;
        public int zone;                    // -1 = sempre visibile, altrimenti lo sfondo di quel luogo
        public Item(string sprite, string group, float x, float y, int order, bool lit, bool flip, float parallaxX, float parallaxY,
            float alpha, float colW, float colH, float colX, float colY, bool oneWay, int zone)
        {
            this.sprite = sprite; this.group = group; this.x = x; this.y = y; this.order = order; this.lit = lit; this.flip = flip;
            this.parallaxX = parallaxX; this.parallaxY = parallaxY; this.alpha = alpha;
            this.colW = colW; this.colH = colH; this.colX = colX; this.colY = colY; this.oneWay = oneWay; this.zone = zone;
        }
    }

    public struct Trash
    {
        public string sprite; public float x, y;
        public Trash(string sprite, float x, float y) { this.sprite = sprite; this.x = x; this.y = y; }
    }

    /// <summary>
    /// Qualcosa da ripulire o sistemare con E. mash > 0: va premuto piu' volte (tirare una rete); altrimenti si tiene premuto.
    /// reveal: sprite che compare a lavoro finito; rise: di quanto sale lo sporco mentre si lavora;
    /// fx: "drip" (gocce che smettono) o "smoke" (fumo che smette), nel punto fxX, fxY.
    /// </summary>
    public struct Cleanable
    {
        public string sprite, label, reveal, fx; public float x, y, seconds, rise, fxX, fxY; public int order, mash; public bool low;
        public Cleanable(string sprite, float x, float y, int order, float seconds, string label, bool low, int mash, string reveal,
            float rise, string fx, float fxX, float fxY)
        {
            this.sprite = sprite; this.x = x; this.y = y; this.order = order; this.seconds = seconds; this.label = label; this.low = low;
            this.mash = mash; this.reveal = reveal; this.rise = rise; this.fx = fx; this.fxX = fxX; this.fxY = fxY;
        }
    }

    /// <summary>Cartello con un fatto reale sull'inquinamento in Groenlandia e la sua fonte.</summary>
    public struct Sign
    {
        public float x, y; public string text, source;
        public Sign(float x, float y, string text, string source) { this.x = x; this.y = y; this.text = text; this.source = source; }
    }

    /// <summary>Uno dei luoghi attraversati camminando: da fromX a toX.</summary>
    public struct Zone
    {
        public string name, title, subtitle, doneText; public float fromX, toX;
        public Zone(string name, string title, string subtitle, string doneText, float fromX, float toX)
        { this.name = name; this.title = title; this.subtitle = subtitle; this.doneText = doneText; this.fromX = fromX; this.toX = toX; }
    }

    /// <summary>Abitante che passeggia tra minX e maxX; le tre frasi dipendono da quanto e' pulito il livello.</summary>
    public struct Npc
    {
        public string style; public float x, y, minX, maxX; public string[] lines;
        public Npc(string style, float x, float y, float minX, float maxX, string[] lines)
        { this.style = style; this.x = x; this.y = y; this.minX = minX; this.maxX = maxX; this.lines = lines; }
    }

    /// <summary>Profilo su cui si fermano pioggia e neve. lane = oggetto sul piano del giocatore (ferma anche la pioggia davanti).</summary>
    public struct Roof
    {
        public bool lane; public Vector2[] points;
        public Roof(bool lane, Vector2[] points) { this.lane = lane; this.points = points; }
    }

    public struct PointLight
    {
        public string group; public float x, y, r, g, b, intensity, inner, outer, falloff, flicker, glow;
        public PointLight(string group, float x, float y, float r, float g, float b, float intensity, float inner, float outer,
            float falloff, float flicker, float glow)
        {
            this.group = group; this.x = x; this.y = y; this.r = r; this.g = g; this.b = b; this.intensity = intensity;
            this.inner = inner; this.outer = outer; this.falloff = falloff; this.flicker = flicker; this.glow = glow;
        }
    }

    /// <summary>La barca con cui il pescatore arriva (solo nel primo livello).</summary>
    public class Boat
    {
        public string sprite; public float x, y, fromX, seconds, playerOffsetX, dogOffsetX;
        public float colW, colH, colX, colY; public Vector2[] roof;
    }

    public class Level
    {
        public string key, scene, doneText;
        public string storyTitle, storySubtitle;
        public string[] openingLines, endingLines;      // frasi della cutscene iniziale e del finale
        public Vector2 cameraStart, playerStart, dogStart;
        public float minX, maxX, wallLeft, wallRight, startHour;
        public int startWeather;            // 0 sereno, 1 neve, 2 pioggia
        public Rect[] ground;
        public Boat boat;
        public Zone[] zones;
        public Item[] items; public Trash[] trash; public Vector2[] bins; public Cleanable[] cleanables; public Npc[] npcs;
        public Vector2[] pushables; public Vector2[] skips; public Sign[] signs;
        public Roof[] roofs; public PointLight[] lights;
    }

    /// <summary>Tutti gli sprite in Assets/Art (percorso senza estensione, pivot normalizzato).</summary>
    public static readonly Art[] Sprites =
    {
        new Art("Backgrounds/aurora_a", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/aurora_b", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/cloud_0", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/cloud_1", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/cloud_2", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/coast_mid", 0f, 0.5714f, false, false),
        new Art("Backgrounds/coast_mid_lights", 0f, 0.5714f, false, false),
        new Art("Backgrounds/fjord", 0.5f, 1f, false, false),
        new Art("Backgrounds/fjord_debris", 0f, 1f, false, false),
        new Art("Backgrounds/harbor_far", 0f, 0.6512f, false, false),
        new Art("Backgrounds/harbor_far_lights", 0f, 0.6512f, false, false),
        new Art("Backgrounds/icebergs_far", 0.5f, 0f, false, false),
        new Art("Backgrounds/icebergs_near", 0.5f, 0f, false, false),
        new Art("Backgrounds/moon", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/mount_far", 0.5f, 0f, false, false),
        new Art("Backgrounds/mount_near", 0.5f, 0f, false, false),
        new Art("Backgrounds/sky_day", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/sky_dusk", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/sky_night", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/smog", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/sun", 0.5f, 0.5f, false, false),
        new Art("Backgrounds/town_far", 0f, 0.6512f, false, false),
        new Art("Backgrounds/town_far_lights", 0f, 0.6512f, false, false),
        new Art("Backgrounds/town_mid", 0f, 0.5714f, false, false),
        new Art("Backgrounds/town_mid_lights", 0f, 0.5714f, false, false),
        new Art("Dog/idle_0", 0.4688f, 0.0833f, true, false),
        new Art("Dog/idle_1", 0.4688f, 0.0833f, true, false),
        new Art("Dog/idle_2", 0.4688f, 0.0833f, true, false),
        new Art("Dog/idle_3", 0.4688f, 0.0833f, true, false),
        new Art("Dog/jump_0", 0.4688f, 0.0833f, true, false),
        new Art("Dog/jump_1", 0.4688f, 0.0833f, true, false),
        new Art("Dog/run_0", 0.4688f, 0.0833f, true, false),
        new Art("Dog/run_1", 0.4688f, 0.0833f, true, false),
        new Art("Dog/run_2", 0.4688f, 0.0833f, true, false),
        new Art("Dog/run_3", 0.4688f, 0.0833f, true, false),
        new Art("Dog/run_4", 0.4688f, 0.0833f, true, false),
        new Art("Dog/run_5", 0.4688f, 0.0833f, true, false),
        new Art("FX/blob_shadow", 0.5f, 0.5f, false, false),
        new Art("FX/blob_shadow_small", 0.5f, 0.5f, false, false),
        new Art("FX/glow", 0.5f, 0.5f, false, false),
        new Art("FX/raindrop", 0.5f, 0.5f, false, false),
        new Art("FX/smoke", 0.5f, 0.5f, false, false),
        new Art("FX/snowflake", 0.5f, 0.5f, false, false),
        new Art("FX/sparkle", 0.5f, 0.5f, false, false),
        new Art("FX/splash", 0.5f, 0.5f, false, false),
        new Art("Npc/npc_red_idle_0", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_idle_1", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_idle_2", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_idle_3", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_walk_0", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_walk_1", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_walk_2", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_walk_3", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_walk_4", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_walk_5", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_walk_6", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_red_walk_7", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_idle_0", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_idle_1", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_idle_2", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_idle_3", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_walk_0", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_walk_1", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_walk_2", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_walk_3", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_walk_4", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_walk_5", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_walk_6", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_teal_walk_7", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_idle_0", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_idle_1", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_idle_2", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_idle_3", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_walk_0", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_walk_1", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_walk_2", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_walk_3", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_walk_4", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_walk_5", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_walk_6", 0.4766f, 0.0469f, true, false),
        new Art("Npc/npc_worker_walk_7", 0.4766f, 0.0469f, true, false),
        new Art("Player/fall_0", 0.4766f, 0.0469f, true, false),
        new Art("Player/fall_1", 0.4766f, 0.0469f, true, false),
        new Art("Player/idle_0", 0.4766f, 0.0469f, true, false),
        new Art("Player/idle_1", 0.4766f, 0.0469f, true, false),
        new Art("Player/idle_2", 0.4766f, 0.0469f, true, false),
        new Art("Player/idle_3", 0.4766f, 0.0469f, true, false),
        new Art("Player/jump_0", 0.4766f, 0.0469f, true, false),
        new Art("Player/jump_1", 0.4766f, 0.0469f, true, false),
        new Art("Player/land_0", 0.4766f, 0.0469f, true, false),
        new Art("Player/pick_0", 0.4766f, 0.0469f, true, false),
        new Art("Player/run_0", 0.4766f, 0.0469f, true, false),
        new Art("Player/run_1", 0.4766f, 0.0469f, true, false),
        new Art("Player/run_2", 0.4766f, 0.0469f, true, false),
        new Art("Player/run_3", 0.4766f, 0.0469f, true, false),
        new Art("Player/run_4", 0.4766f, 0.0469f, true, false),
        new Art("Player/run_5", 0.4766f, 0.0469f, true, false),
        new Art("Player/run_6", 0.4766f, 0.0469f, true, false),
        new Art("Player/run_7", 0.4766f, 0.0469f, true, false),
        new Art("Player/scrub_0", 0.4766f, 0.0469f, true, false),
        new Art("Player/scrub_1", 0.4766f, 0.0469f, true, false),
        new Art("Player/scrub_2", 0.4766f, 0.0469f, true, false),
        new Art("Player/scrub_3", 0.4766f, 0.0469f, true, false),
        new Art("Player/sprint_0", 0.4766f, 0.0469f, true, false),
        new Art("Player/sprint_1", 0.4766f, 0.0469f, true, false),
        new Art("Player/sprint_2", 0.4766f, 0.0469f, true, false),
        new Art("Player/sprint_3", 0.4766f, 0.0469f, true, false),
        new Art("Player/sprint_4", 0.4766f, 0.0469f, true, false),
        new Art("Player/sprint_5", 0.4766f, 0.0469f, true, false),
        new Art("Player/sprint_6", 0.4766f, 0.0469f, true, false),
        new Art("Player/sprint_7", 0.4766f, 0.0469f, true, false),
        new Art("Props/barrel_blue", 0.5f, 0f, true, false),
        new Art("Props/barrel_red", 0.5f, 0f, true, false),
        new Art("Props/barrel_rust", 0.5f, 0f, true, false),
        new Art("Props/bin", 0.5f, 0f, true, false),
        new Art("Props/boat", 0f, 0.2881f, true, true),
        new Art("Props/bollard", 0.5f, 0f, true, false),
        new Art("Props/container_blue", 0.5f, 0f, true, false),
        new Art("Props/container_red", 0.5f, 0f, true, false),
        new Art("Props/crate", 0.5f, 0f, true, false),
        new Art("Props/fence", 0.5f, 0f, true, false),
        new Art("Props/ghost_net", 0.5f, 0.2f, false, false),
        new Art("Props/headland", 0.5f, 0.2542f, false, false),
        new Art("Props/heap_ash", 0.5f, 0.025f, true, false),
        new Art("Props/heap_fire", 0.5f, 0.025f, false, false),
        new Art("Props/house_blue", 0.5f, 0f, true, true),
        new Art("Props/house_green", 0.5f, 0f, true, true),
        new Art("Props/house_red", 0.5f, 0f, true, true),
        new Art("Props/house_teal", 0.5f, 0f, true, true),
        new Art("Props/house_yellow", 0.5f, 0f, true, true),
        new Art("Props/lamp", 0.5f, 0f, true, true),
        new Art("Props/oil", 0.5f, 0.4444f, true, false),
        new Art("Props/rack", 0.5f, 0f, true, false),
        new Art("Props/rock_a", 0.5f, 0f, true, false),
        new Art("Props/rock_b", 0.5f, 0f, true, false),
        new Art("Props/sign", 0.5f, 0f, true, false),
        new Art("Props/skip", 0.5f, 0f, true, false),
        new Art("Props/sled", 0.5f, 0f, true, false),
        new Art("Props/snowpile_a", 0.5f, 0f, true, false),
        new Art("Props/snowpile_b", 0.5f, 0f, true, false),
        new Art("Props/stain_0", 0.5f, 0f, false, false),
        new Art("Props/stain_1", 0.5f, 0f, false, false),
        new Art("Props/stain_2", 0.5f, 0f, false, false),
        new Art("Props/tailings", 0.5f, 0.0385f, false, false),
        new Art("Props/tank", 0.5f, 0.02f, true, false),
        new Art("Props/tank_leak", 0.5f, 0.02f, false, false),
        new Art("Props/tundra", 0.5f, 0.0385f, true, false),
        new Art("Props/wc", 0.5f, 0.0179f, true, false),
        new Art("Props/wc_dirt", 0.5f, 0.0179f, false, false),
        new Art("Tiles/ground_chunk_0", 0f, 1f, true, false),
        new Art("Tiles/ground_chunk_1", 0f, 1f, true, false),
        new Art("Tiles/ground_chunk_2", 0f, 1f, true, false),
        new Art("Tiles/ground_fill_0", 0.5f, 0.5f, true, false),
        new Art("Tiles/ground_fill_1", 0.5f, 0.5f, true, false),
        new Art("Tiles/ground_top_0", 0.5f, 0.5f, true, false),
        new Art("Tiles/ground_top_1", 0.5f, 0.5f, true, false),
        new Art("Tiles/ground_top_2", 0.5f, 0.5f, true, false),
        new Art("Tiles/ground_top_3", 0.5f, 0.5f, true, false),
        new Art("Tiles/pier_chunk_0", 0f, 0.9896f, true, false),
        new Art("Tiles/pier_chunk_1", 0f, 0.9896f, true, false),
        new Art("Tiles/plat_wood_3", 0.5f, 0.875f, true, false),
        new Art("Tiles/plat_wood_4", 0.5f, 0.875f, true, false),
        new Art("Tiles/plat_wood_5", 0.5f, 0.875f, true, false),
        new Art("Tiles/plat_wood_l", 0.5f, 0.5f, true, false),
        new Art("Tiles/plat_wood_m", 0.5f, 0.5f, true, false),
        new Art("Tiles/plat_wood_r", 0.5f, 0.5f, true, false),
        new Art("Tiles/water_chunk", 0f, 0.9896f, true, false),
        new Art("Tiles/water_front", 0f, 1f, false, false),
        new Art("Trash/bag", 0.5f, 0f, true, false),
        new Art("Trash/bottle", 0.5f, 0f, true, false),
        new Art("Trash/can", 0.5f, 0f, true, false),
        new Art("Trash/drum", 0.5f, 0f, true, false),
        new Art("Trash/net", 0.5f, 0f, true, false),
        new Art("Trash/tire", 0.5f, 0f, true, false),
    };

    /// <summary>I livelli, nell'ordine in cui si giocano.</summary>
    public static readonly Level[] Levels = { Build0() };

    static Level Build0()
    {
        Level l = new Level();
        l.key = "nuuk"; l.scene = "Nuuk";
        l.doneText = "Nuuk è di nuovo pulita.\nQujanaq! (grazie)";
        l.storyTitle = "SILA"; l.storySubtitle = "Nuuk  ·  Groenlandia";
        l.openingLines = new string[]
        {
            "Malik ha pescato in questi fiordi per tutta la vita.",
            "Poi è andato a sud, con il suo cane Nanoq. Sono passati anni.",
            "Oggi torna a casa: Nuuk.",
            "Ma l'acqua non è più quella che ricordava.",
            "In groenlandese «sila» è il tempo, l'aria, il mondo intero. Ed è anche il giudizio.",
            "Quando la gente perde il giudizio, il tempo si guasta.",
            "Malik non sa aggiustare il mondo. Ma sa da dove cominciare.",
        };
        l.endingLines = new string[]
        {
            "L'ultimo sacco è nel cassonetto. L'ultima macchia è sparita.",
            "Il porto, le strade, la costa: Nuuk è di nuovo pulita.",
            "Malik non ha aggiustato il mondo. Ha cominciato da casa sua.",
            "E quando la gente ritrova il giudizio, anche il tempo torna buono.",
            "Sila è serena. Qujanaq, Malik. Qujanaq, Nanoq.",
        };
        l.zones = new Zone[]
        {
            new Zone("Il porto", "Capitolo 1  ·  Il porto", "L'arrivo a Nuuk: tutto è grigio e sporco.", "Il porto è pulito!", -100f, 59.5f),
            new Zone("La città", "Capitolo 2  ·  La città", "Le strade di Nuuk aspettano una mano.", "La città respira di nuovo!", 59.5f, 125.5f),
            new Zone("La costa", "Capitolo 3  ·  La costa", "Tra gli iceberg il mare porta a riva di tutto.", "La costa è tornata limpida!", 125.5f, 1000f),
        };
        l.cameraStart = new Vector2(7.5f, 2.9f); l.playerStart = new Vector2(6.5f, 0.25f); l.dogStart = new Vector2(5.6f, 0.25f);
        l.minX = 0f; l.maxX = 184f; l.wallLeft = 5.3f; l.wallRight = 184f; l.startHour = 7.5f; l.startWeather = 2;
        l.ground = new Rect[] { new Rect(9f, -6f, 201f, 6f) };
        l.boat = new Boat();
        l.boat.sprite = "Props/boat"; l.boat.x = 3.3f; l.boat.y = 0.25f; l.boat.fromX = -52f; l.boat.seconds = 31f;
        l.boat.playerOffsetX = 3.2f; l.boat.dogOffsetX = 2.3f;
        l.boat.colW = 5.6f; l.boat.colH = 0.3f; l.boat.colX = 3f; l.boat.colY = -0.15f;
        l.boat.roof = new Vector2[] { new Vector2(0.2f, 0f), new Vector2(0.6f, 0f), new Vector2(0.6f, 1.0625f), new Vector2(2.06f, 1.0625f), new Vector2(2.06f, 0f), new Vector2(5.4f, 0f) };
        l.items = new Item[]
        {
            new Item("Backgrounds/sky_night", "SkyNight", 7.5f, 3.3687f, -100, false, false, 1f, 1f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/sky_dusk", "SkyDusk", 7.5f, 3.3687f, -99, false, false, 1f, 1f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/sky_day", "SkyDay", 7.5f, 3.3687f, -98, false, false, 1f, 1f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/moon", "Moon", 3.5f, 5.8688f, -97, false, false, 1f, 1f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/sun", "Sun", 11.5f, 5.8688f, -97, false, false, 1f, 1f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/aurora_b", "Aurora", 11.7675f, 5.4938f, -96, false, false, 0.985f, 1f, 0.7f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/aurora_a", "Aurora", 9.035f, 4.9313f, -95, false, false, 0.97f, 1f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/cloud_0", "Clouds", -11.5f, 6.1813f, -93, false, false, 0.96f, 1f, 0.9f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/cloud_1", "Clouds", -2f, 5.1188f, -93, false, false, 0.96f, 1f, 0.9f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/cloud_2", "Clouds", 6.5f, 6.4313f, -93, false, false, 0.96f, 1f, 0.9f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/cloud_0", "Clouds", 14f, 4.4938f, -93, false, false, 0.96f, 1f, 0.9f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/cloud_1", "Clouds", 22.5f, 5.8688f, -93, false, false, 0.96f, 1f, 0.9f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/cloud_2", "Clouds", 28.5f, 4.1188f, -93, false, false, 0.96f, 1f, 0.9f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/cloud_0", "Clouds", -7.5f, 3.8687f, -93, false, false, 0.96f, 1f, 0.9f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/cloud_2", "Clouds", 17.5f, 5.3688f, -93, false, false, 0.96f, 1f, 0.9f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/mount_far", "Backdrop", 13.035f, 2.3687f, -90, false, false, 0.97f, 0.97f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/mount_near", "Backdrop", 10.225f, 2.1812f, -88, false, false, 0.95f, 0.95f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/fjord", "Backdrop", -20.67f, 2.4312f, -85, false, false, 0.86f, 0.94f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/fjord", "Backdrop", 19.33f, 2.4312f, -85, false, false, 0.86f, 0.94f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/fjord", "Backdrop", 59.33f, 2.4312f, -85, false, false, 0.86f, 0.94f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/icebergs_far", "Backdrop", 21.33f, 2.15f, -84, false, false, 0.86f, 0.94f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/fjord_debris", "Pollution", -11.23f, 2.3375f, -83, false, false, 0.86f, 0.94f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/fjord_debris", "Pollution", 8.77f, 2.3375f, -83, false, false, 0.86f, 0.94f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/fjord_debris", "Pollution", 28.77f, 2.3375f, -83, false, false, 0.86f, 0.94f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Backgrounds/harbor_far", "Backdrop", -1.5f, 0.4312f, -80, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 0),
            new Item("Backgrounds/harbor_far_lights", "NightGlow", -1.5f, 0.4312f, -79, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 0),
            new Item("Backgrounds/harbor_far", "Backdrop", 18.5f, 0.4312f, -80, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 0),
            new Item("Backgrounds/harbor_far_lights", "NightGlow", 18.5f, 0.4312f, -79, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 0),
            new Item("Backgrounds/town_far", "Backdrop", 9.78f, -0.6313f, -80, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_far_lights", "NightGlow", 9.78f, -0.6313f, -79, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_far", "Backdrop", 29.78f, -0.6313f, -80, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_far_lights", "NightGlow", 29.78f, -0.6313f, -79, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_far", "Backdrop", 49.78f, -0.6313f, -80, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_far_lights", "NightGlow", 49.78f, -0.6313f, -79, false, false, 0.72f, 0.9f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_mid", "Backdrop", 26.04f, -0.8188f, -70, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_mid_lights", "NightGlow", 26.04f, -0.8188f, -69, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_mid", "Backdrop", 46.04f, -0.8188f, -70, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_mid_lights", "NightGlow", 46.04f, -0.8188f, -69, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_mid", "Backdrop", 66.04f, -0.8188f, -70, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/town_mid_lights", "NightGlow", 66.04f, -0.8188f, -69, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 1),
            new Item("Backgrounds/coast_mid", "Backdrop", 61.68f, -0.8813f, -70, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 2),
            new Item("Backgrounds/coast_mid_lights", "NightGlow", 61.68f, -0.8813f, -69, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 2),
            new Item("Backgrounds/coast_mid", "Backdrop", 81.68f, -0.8813f, -70, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 2),
            new Item("Backgrounds/coast_mid_lights", "NightGlow", 81.68f, -0.8813f, -69, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 2),
            new Item("Backgrounds/coast_mid", "Backdrop", 101.68f, -0.8813f, -70, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 2),
            new Item("Backgrounds/coast_mid_lights", "NightGlow", 101.68f, -0.8813f, -69, false, false, 0.46f, 0.8f, 1f, 0f, 0f, 0f, 0f, false, 2),
            new Item("Backgrounds/icebergs_near", "Backdrop", 37.95f, 1.1187f, -82, false, false, 0.8f, 0.92f, 1f, 0f, 0f, 0f, 0f, false, 2),
            new Item("Props/headland", "Headlands", 59.5f, 0f, -25, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/headland", "Headlands", 125.5f, 0f, -25, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", 1f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", 1f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -7f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -7f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -15f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -15f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -23f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -23f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -31f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -31f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -39f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -39f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -47f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -47f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -55f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -55f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -63f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -63f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -71f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -71f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -79f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -79f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_chunk", "Ground", -87f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/water_front", "Water", -87f, -0.75f, 3, false, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/bottle", "SeaTrash", -44f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/bag", "SeaTrash", -40.5f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/can", "SeaTrash", -36.2f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/drum", "SeaTrash", -31f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/net", "SeaTrash", -27.4f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/bottle", "SeaTrash", -23.6f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/tire", "SeaTrash", -19.8f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/bag", "SeaTrash", -15.5f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/can", "SeaTrash", -12f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/drum", "SeaTrash", -8.4f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/bottle", "SeaTrash", -4.6f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/net", "SeaTrash", -1.2f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Trash/can", "SeaTrash", 1.8f, -0.98f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/oil", "SeaTrash", -38f, -0.8f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/oil", "SeaTrash", -25f, -0.8f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/oil", "SeaTrash", -10.5f, -0.8f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/oil", "SeaTrash", 0.4f, -0.8f, 2, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/pier_chunk_0", "Ground", 9f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/pier_chunk_1", "Ground", 17f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/pier_chunk_0", "Ground", 25f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_0", "Ground", 33f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_1", "Ground", 41f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_2", "Ground", 49f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_0", "Ground", 57f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_1", "Ground", 65f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_2", "Ground", 73f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_0", "Ground", 81f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_1", "Ground", 89f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_2", "Ground", 97f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_0", "Ground", 105f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_1", "Ground", 113f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_2", "Ground", 121f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_0", "Ground", 129f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_1", "Ground", 137f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_2", "Ground", 145f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_0", "Ground", 153f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_1", "Ground", 161f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_2", "Ground", 169f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_0", "Ground", 177f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_1", "Ground", 185f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_2", "Ground", 193f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Tiles/ground_chunk_0", "Ground", 201f, 0f, 0, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_yellow", "Houses", 39.4f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_red", "Houses", 52.6f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 16.4f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 35.4f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 46.6f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 57f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/bollard", "Decor", 11.7f, 0f, -12, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/bollard", "Decor", 20.3f, 0f, -12, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 44.6f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 45.6f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 55.4f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 56.4f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/barrel_blue", "Decor", 11f, 0f, -12, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/barrel_red", "Decor", 36.6f, 0f, -12, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/rack", "Decor", 48.4f, 0f, -14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_a", "Decor", 37.2f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_b", "Decor", 50.2f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/crate", "Solid", 13f, 0f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/crate", "Solid", 13.78f, 0f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/crate", "Solid", 13.4f, 0.78f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/container_blue", "Solid", 23.6f, 0f, 2, true, false, 0f, 0f, 1f, 3.5675f, 1.75f, 0f, 0.875f, false, -1),
            new Item("Tiles/plat_wood_3", "Solid", 27.6f, 2.45f, 2, true, false, 0f, 0f, 1f, 3f, 0.25f, 0f, -0.125f, true, -1),
            new Item("Props/container_red", "Solid", 42.9f, 0f, 2, true, false, 0f, 0f, 1f, 3.5675f, 1.75f, 0f, 0.875f, false, -1),
            new Item("Props/crate", "Solid", 46f, 0f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/rock_a", "Solid", 55f, 0f, 2, true, false, 0f, 0f, 1f, 1.3f, 0.72f, 0f, 0.36f, false, -1),
            new Item("Props/snowpile_b", "Foreground", 28.2f, -0.12f, 14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_a", "Foreground", 49f, -0.12f, 14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/wc", "Decor", 29.6f, 0f, -9, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/tank", "Decor", 32.6f, 0f, -9, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_red", "Houses", 66.2f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_yellow", "Houses", 76.6f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_blue", "Houses", 88.4f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_green", "Houses", 100.5f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_teal", "Houses", 111f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_red", "Houses", 121f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 62.6f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 71.6f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 81.9f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 94.6f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 106.2f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 116.4f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 69.6f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 70.6f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 80.4f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 81.4f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 82.4f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 96.6f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 97.6f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 104f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 118.2f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 119.2f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/rack", "Decor", 73.6f, 0f, -14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/rack", "Decor", 107.6f, 0f, -14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/sled", "Decor", 105.5f, 0f, -13, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/sled", "Decor", 114f, 0f, -13, true, true, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/barrel_blue", "Decor", 61.2f, 0f, -12, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_a", "Decor", 63.4f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_b", "Decor", 75f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_a", "Decor", 109.6f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_b", "Decor", 122.6f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/crate", "Solid", 68.6f, 0f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/crate", "Solid", 78f, 0f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/crate", "Solid", 78.78f, 0f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/crate", "Solid", 78.4f, 0.78f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Tiles/plat_wood_4", "Solid", 73f, 1.55f, 2, true, false, 0f, 0f, 1f, 4f, 0.25f, 0f, -0.125f, true, -1),
            new Item("Props/rock_b", "Solid", 84.3f, 0f, 2, true, false, 0f, 0f, 1f, 2.1f, 1.1f, 0f, 0.55f, false, -1),
            new Item("Tiles/plat_wood_5", "Solid", 93f, 1.9f, 2, true, false, 0f, 0f, 1f, 5f, 0.25f, 0f, -0.125f, true, -1),
            new Item("Tiles/plat_wood_3", "Solid", 98.4f, 3.3f, 2, true, false, 0f, 0f, 1f, 3f, 0.25f, 0f, -0.125f, true, -1),
            new Item("Props/rock_a", "Solid", 103.2f, 0f, 2, true, false, 0f, 0f, 1f, 1.3f, 0.72f, 0f, 0.36f, false, -1),
            new Item("Props/crate", "Solid", 110.2f, 0f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Tiles/plat_wood_4", "Solid", 114f, 1.6f, 2, true, false, 0f, 0f, 1f, 4f, 0.25f, 0f, -0.125f, true, -1),
            new Item("Tiles/plat_wood_3", "Solid", 118.6f, 2.9f, 2, true, false, 0f, 0f, 1f, 3f, 0.25f, 0f, -0.125f, true, -1),
            new Item("Props/snowpile_b", "Foreground", 66.4f, -0.12f, 14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_a", "Foreground", 105.4f, -0.12f, 14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_b", "Foreground", 117f, -0.12f, 14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/wc", "Decor", 97.2f, 0f, -9, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_teal", "Houses", 138.4f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/house_green", "Houses", 171f, 0f, -20, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 134.2f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/lamp", "Lamps", 175.4f, 0f, -10, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 142f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 143f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 144f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 166.2f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/fence", "Decor", 167.2f, 0f, -15, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/rack", "Decor", 132f, 0f, -14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/rack", "Decor", 146.6f, 0f, -14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/rack", "Decor", 163f, 0f, -14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/sled", "Decor", 178.4f, 0f, -13, true, true, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/barrel_blue", "Decor", 174f, 0f, -12, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_b", "Decor", 141f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_a", "Decor", 150.6f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_a", "Decor", 169f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_b", "Decor", 181.6f, -0.06f, -11, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/rock_a", "Solid", 135f, 0f, 2, true, false, 0f, 0f, 1f, 1.3f, 0.72f, 0f, 0.36f, false, -1),
            new Item("Props/rock_b", "Solid", 149f, 0f, 2, true, false, 0f, 0f, 1f, 2.1f, 1.1f, 0f, 0.55f, false, -1),
            new Item("Tiles/plat_wood_4", "Solid", 153.4f, 2.3f, 2, true, false, 0f, 0f, 1f, 4f, 0.25f, 0f, -0.125f, true, -1),
            new Item("Props/rock_b", "Solid", 157.6f, 0f, 2, true, false, 0f, 0f, 1f, 2.1f, 1.1f, 0f, 0.55f, false, -1),
            new Item("Tiles/plat_wood_3", "Solid", 161.2f, 2.5f, 2, true, false, 0f, 0f, 1f, 3f, 0.25f, 0f, -0.125f, true, -1),
            new Item("Props/crate", "Solid", 164.6f, 0f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/crate", "Solid", 165.38f, 0f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/crate", "Solid", 165f, 0.78f, 2, true, false, 0f, 0f, 1f, 0.75f, 0.8f, 0f, 0.4f, false, -1),
            new Item("Props/rock_a", "Solid", 176.6f, 0f, 2, true, false, 0f, 0f, 1f, 1.3f, 0.72f, 0f, 0.36f, false, -1),
            new Item("Tiles/plat_wood_4", "Solid", 180f, 1.7f, 2, true, false, 0f, 0f, 1f, 4f, 0.25f, 0f, -0.125f, true, -1),
            new Item("Props/snowpile_b", "Foreground", 131f, -0.12f, 14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/snowpile_a", "Foreground", 167.6f, -0.12f, 14, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
            new Item("Props/wc", "Decor", 168.4f, 0f, -9, true, false, 0f, 0f, 1f, 0f, 0f, 0f, 0f, false, -1),
        };
        l.trash = new Trash[]
        {
            new Trash("Trash/can", 11f, 0f),
            new Trash("Trash/bottle", 12.2f, 0f),
            new Trash("Trash/can", 13.4f, 1.58f),
            new Trash("Trash/bag", 15f, 0f),
            new Trash("Trash/drum", 17.2f, 0f),
            new Trash("Trash/tire", 19.6f, 0f),
            new Trash("Trash/can", 22.8f, 1.75f),
            new Trash("Trash/bottle", 24.4f, 1.75f),
            new Trash("Trash/net", 26.4f, 0f),
            new Trash("Trash/bag", 27.6f, 2.45f),
            new Trash("Trash/bottle", 31.4f, 0f),
            new Trash("Trash/can", 34.2f, 0f),
            new Trash("Trash/tire", 36.2f, 0f),
            new Trash("Trash/bag", 40.4f, 0f),
            new Trash("Trash/net", 42.4f, 1.75f),
            new Trash("Trash/can", 43.6f, 1.75f),
            new Trash("Trash/bottle", 45f, 0f),
            new Trash("Trash/drum", 48f, 0f),
            new Trash("Trash/bag", 50.8f, 0f),
            new Trash("Trash/can", 55f, 0.72f),
            new Trash("Trash/bottle", 56.6f, 0f),
            new Trash("Trash/bottle", 62f, 0f),
            new Trash("Trash/bag", 65.4f, 0f),
            new Trash("Trash/can", 67.3f, 0f),
            new Trash("Trash/can", 68.6f, 0.8f),
            new Trash("Trash/bottle", 72.3f, 0f),
            new Trash("Trash/can", 72f, 1.55f),
            new Trash("Trash/bag", 74.2f, 1.55f),
            new Trash("Trash/tire", 74.6f, 0f),
            new Trash("Trash/bottle", 78.4f, 1.58f),
            new Trash("Trash/can", 82.6f, 0f),
            new Trash("Trash/net", 84.3f, 1.1f),
            new Trash("Trash/drum", 87.4f, 0f),
            new Trash("Trash/can", 91.6f, 1.9f),
            new Trash("Trash/bag", 94.4f, 1.9f),
            new Trash("Trash/bottle", 95.8f, 0f),
            new Trash("Trash/tire", 98.6f, 0f),
            new Trash("Trash/can", 98.4f, 3.3f),
            new Trash("Trash/can", 103.2f, 0.72f),
            new Trash("Trash/net", 105.2f, 0f),
            new Trash("Trash/bottle", 109.4f, 0f),
            new Trash("Trash/drum", 112f, 0f),
            new Trash("Trash/net", 113.2f, 1.6f),
            new Trash("Trash/can", 115.4f, 1.6f),
            new Trash("Trash/bag", 117.2f, 0f),
            new Trash("Trash/bottle", 118.6f, 2.9f),
            new Trash("Trash/tire", 122.4f, 0f),
            new Trash("Trash/can", 123.4f, 0f),
            new Trash("Trash/drum", 131.6f, 0f),
            new Trash("Trash/tire", 135f, 0.72f),
            new Trash("Trash/net", 136.8f, 0f),
            new Trash("Trash/bottle", 139.2f, 0f),
            new Trash("Trash/bag", 142f, 0f),
            new Trash("Trash/drum", 145f, 0f),
            new Trash("Trash/net", 149f, 1.1f),
            new Trash("Trash/tire", 151.2f, 0f),
            new Trash("Trash/can", 152.4f, 2.3f),
            new Trash("Trash/bag", 154.4f, 2.3f),
            new Trash("Trash/bottle", 157.6f, 1.1f),
            new Trash("Trash/net", 160.4f, 2.5f),
            new Trash("Trash/can", 163.6f, 0f),
            new Trash("Trash/bottle", 165f, 1.58f),
            new Trash("Trash/drum", 166.8f, 0f),
            new Trash("Trash/tire", 170f, 0f),
            new Trash("Trash/net", 174.8f, 0f),
            new Trash("Trash/bag", 176.6f, 0.72f),
            new Trash("Trash/can", 179.2f, 1.7f),
            new Trash("Trash/bottle", 181f, 1.7f),
            new Trash("Trash/tire", 182.6f, 0f),
        };
        l.bins = new Vector2[] { new Vector2(18.4f, 0f), new Vector2(37.4f, 0f), new Vector2(53.6f, 0f), new Vector2(70.6f, 0f), new Vector2(86.2f, 0f), new Vector2(101.6f, 0f), new Vector2(120.2f, 0f), new Vector2(133.2f, 0f), new Vector2(155.6f, 0f), new Vector2(173f, 0f) };
        l.cleanables = new Cleanable[]
        {
            new Cleanable("Props/wc_dirt", 29.6f, 0f, -8, 3.2f, "Pulisci il WC", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/oil", 21.3f, 0f, 3, 2f, "Asciuga la chiazza di olio", true, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/oil", 35.2f, 0f, 3, 2f, "Asciuga la chiazza di olio", true, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/stain_1", 38.3f, 0.55f, -18, 2.4f, "Pulisci il muro", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/stain_0", 52f, 0.3f, -18, 2.4f, "Pulisci il muro", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/ghost_net", 9.9f, 0f, 4, 0f, "Tira su la rete fantasma (premi più volte)", true, 8, "", 0.5f, "", 0f, 0f),
            new Cleanable("Props/tank_leak", 32.6f, 0f, -8, 2.6f, "Chiudi la valvola che perde", false, 0, "", 0f, "drip", 0.9688f, 0.4375f),
            new Cleanable("Props/wc_dirt", 97.2f, 0f, -8, 3.2f, "Pulisci il WC", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/stain_0", 65.3f, 0.3f, -18, 2.4f, "Pulisci il muro", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/stain_1", 77.6f, 0.6f, -18, 2.4f, "Pulisci il muro", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/stain_2", 88.2f, 0.35f, -18, 2.4f, "Pulisci il muro", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/stain_1", 100f, 0.6f, -18, 2.4f, "Pulisci il muro", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/stain_0", 111.6f, 0.3f, -18, 2.4f, "Pulisci il muro", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/oil", 75.9f, 0f, 3, 2f, "Asciuga la chiazza di olio", true, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/oil", 107.4f, 0f, 3, 2f, "Asciuga la chiazza di olio", true, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/heap_fire", 80.9f, 0f, -7, 3f, "Spegni il rogo con la neve", true, 0, "Props/heap_ash", 0f, "smoke", 0f, 0.9f),
            new Cleanable("Props/wc_dirt", 168.4f, 0f, -8, 3.2f, "Pulisci il WC", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/oil", 147f, 0f, 3, 2f, "Asciuga la chiazza di olio", true, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/oil", 159.6f, 0f, 3, 2f, "Asciuga la chiazza di olio", true, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/oil", 178.2f, 0f, 3, 2f, "Asciuga la chiazza di olio", true, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/oil", 130.6f, 0f, 3, 2f, "Asciuga la chiazza di olio", true, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/stain_2", 137.6f, 0.35f, -18, 2.4f, "Pulisci il muro", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/stain_1", 170.6f, 0.6f, -18, 2.4f, "Pulisci il muro", false, 0, "", 0f, "", 0f, 0f),
            new Cleanable("Props/ghost_net", 128.6f, 0f, 4, 0f, "Tira su la rete fantasma (premi più volte)", true, 8, "", 0.5f, "", 0f, 0f),
            new Cleanable("Props/ghost_net", 162.4f, 0f, 4, 0f, "Tira su la rete fantasma (premi più volte)", true, 8, "", 0.5f, "", 0f, 0f),
            new Cleanable("Props/tailings", 153f, 0f, -6, 3.6f, "Bonifica gli scarti di miniera", true, 0, "Props/tundra", 0f, "", 0f, 0f),
        };
        l.pushables = new Vector2[] { new Vector2(90.4f, 0f), new Vector2(100.2f, 0f), new Vector2(140.4f, 0f), new Vector2(146.2f, 0f) };
        l.skips = new Vector2[] { new Vector2(93.2f, 0f), new Vector2(143.4f, 0f) };
        l.signs = new Sign[]
        {
            new Sign(15.9f, 0f, "Uno studio del 2019 sui rifiuti raccolti sulle spiagge della Groenlandia occidentale ha scoperto che sono quasi tutti di origine locale: tra quasi mille pezzi di plastica di provenienza riconoscibile, appena 4 arrivavano da fuori.", "Università di Wageningen, 2019"),
            new Sign(30.9f, 0f, "Nuuk, agosto 2025: al deposito di carburanti vicino al porto sono fuoriusciti circa 7.000 litri di carburante per aerei. La vasca di contenimento li ha trattenuti e quasi tutto è stato ripompato.", "Sermitsiaq, 2025"),
            new Sign(91.3f, 0f, "A Ikateq, sulla costa est, la base aerea americana Bluie East Two fu abbandonata nel 1947 con migliaia di fusti di carburante (c'è chi ne stima 100.000). La gente del posto li chiama «fiori americani». La bonifica è cominciata nel 2019.", "National Geographic · ArcticToday"),
            new Sign(108.6f, 0f, "Nel 2021 la Groenlandia ha smesso di concedere nuove licenze per cercare petrolio e gas e, a novembre, il parlamento ha vietato l'estrazione di uranio, bloccando il grande progetto minerario di Kuannersuit (terre rare e uranio).", "Governo della Groenlandia · Reuters, 2021"),
            new Sign(151f, 0f, "A Maarmorilik la miniera di piombo e zinco «Angelo Nero» (1973-1990) scaricò i suoi scarti nel fiordo: piombo e zinco finirono nell'acqua, nei sedimenti, nelle alghe, nelle cozze e nei pesci. Il fiordo è tuttora sotto controllo.", "Università di Aarhus (DCE)"),
            new Sign(160.6f, 0f, "Kangaatsiaq, 2025: due sversamenti di idrocarburi hanno disperso in tutto circa 27.000 litri, secondo le stime.", "KNR, 2025"),
            new Sign(179.4f, 0f, "Camp Century, base americana scavata nel ghiaccio nel 1959, fu abbandonata con circa 200.000 litri di gasolio, PCB e rifiuti debolmente radioattivi. Uno studio del 2016 avverte: verso fine secolo il disgelo potrebbe riportarli alla luce.", "Geophysical Research Letters, 2016 · NASA"),
        };
        l.npcs = new Npc[]
        {
            new Npc("npc_worker", 27.4f, 0f, 25.9f, 31.4f, new string[]
            {
                "Benvenuto a Nuuk... o in quel che ne resta sotto i rifiuti.",
                "Ehi, il molo comincia a respirare. Continua così!",
                "Guarda che porto! Qujanaq, pescatore.",
            }),
            new Npc("npc_red", 49f, 0f, 46.9f, 51.6f, new string[]
            {
                "Con tutta questa sporcizia non esce più nessuno di casa.",
                "Si rivede persino il colore delle case!",
                "Oggi porto i bambini a vedere le barche.",
            }),
            new Npc("npc_red", 70.4f, 0f, 69.4f, 72.6f, new string[]
            {
                "Una volta qui si sentiva solo il profumo del mare.",
                "La strada torna a brillare, lo vedi anche tu?",
                "Che bella la nostra Nuuk! Grazie, davvero.",
            }),
            new Npc("npc_teal", 88f, 0f, 86.6f, 89.6f, new string[]
            {
                "Quei fusti arrugginiti sono lì da una vita. Il cassone è laggiù.",
                "Ti do una mano con gli occhi: lì ce n'è ancora!",
                "Stasera si vedrà l'aurora, me lo sento.",
            }),
            new Npc("npc_worker", 115f, 0f, 112.5f, 121.5f, new string[]
            {
                "I cassonetti ci sono, ma nessuno li usa.",
                "Bravo: ogni sacco in meno è un giorno migliore.",
                "Pulita così non la vedevo da anni.",
            }),
            new Npc("npc_teal", 142f, 0f, 140.8f, 142.2f, new string[]
            {
                "Le reti abbandonate soffocano la riva. Fa male guardarla.",
                "Le foche si sono riaffacciate stamattina!",
                "Il mare ringrazia. E anche noi.",
            }),
            new Npc("npc_red", 168f, 0f, 166.3f, 172f, new string[]
            {
                "Quell'olio viene dai vecchi bidoni. Nessuno li ha mai tolti.",
                "L'acqua è già più chiara, guarda gli iceberg!",
                "Sila è tornata serena: il tempo, il cielo, tutto.",
            }),
        };
        l.roofs = new Roof[]
        {
            new Roof(true, new Vector2[] { new Vector2(-97f, -0.86f), new Vector2(9f, -0.86f) }),
            new Roof(false, new Vector2[] { new Vector2(37.3687f, 0f), new Vector2(37.3687f, 1.875f), new Vector2(37.9f, 2.6562f), new Vector2(37.9312f, 2.875f), new Vector2(38.525f, 2.9062f), new Vector2(38.5562f, 3.125f), new Vector2(38.8062f, 3.125f), new Vector2(38.8375f, 2.9062f), new Vector2(40.8375f, 2.9062f), new Vector2(40.9f, 2.6562f), new Vector2(41.4312f, 1.875f), new Vector2(41.4312f, 0f) }),
            new Roof(false, new Vector2[] { new Vector2(50.85f, 0f), new Vector2(50.85f, 2f), new Vector2(52.5688f, 3.4688f), new Vector2(52.8188f, 3.25f), new Vector2(52.9125f, 3.25f), new Vector2(53.1313f, 3f), new Vector2(53.1938f, 3.25f), new Vector2(53.4438f, 3.25f), new Vector2(53.475f, 2.75f), new Vector2(54.35f, 2.0312f), new Vector2(54.35f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(18.0406f, 0f), new Vector2(18.0406f, 0.7188f), new Vector2(18.2281f, 0.9062f), new Vector2(18.6031f, 0.9062f), new Vector2(18.7594f, 0.8125f), new Vector2(18.7594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(37.0406f, 0f), new Vector2(37.0406f, 0.7188f), new Vector2(37.2281f, 0.9062f), new Vector2(37.6031f, 0.9062f), new Vector2(37.7594f, 0.8125f), new Vector2(37.7594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(53.2406f, 0f), new Vector2(53.2406f, 0.7188f), new Vector2(53.4281f, 0.9062f), new Vector2(53.8031f, 0.9062f), new Vector2(53.9594f, 0.8125f), new Vector2(53.9594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(29.1f, 0f), new Vector2(29.1f, 1.4688f), new Vector2(29.2563f, 1.6562f), new Vector2(29.9438f, 1.6562f), new Vector2(30.1f, 1.4375f), new Vector2(30.1f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(31.475f, 0f), new Vector2(31.475f, 0.9375f), new Vector2(31.6625f, 1.2812f), new Vector2(32.0375f, 1.4062f), new Vector2(32.8813f, 1.3438f), new Vector2(33.225f, 1.4062f), new Vector2(33.5375f, 1.2812f), new Vector2(33.725f, 0.9375f), new Vector2(33.725f, 0f) }),
            new Roof(false, new Vector2[] { new Vector2(64.45f, 0f), new Vector2(64.45f, 2f), new Vector2(66.1688f, 3.4688f), new Vector2(66.4188f, 3.25f), new Vector2(66.5125f, 3.25f), new Vector2(66.7313f, 3f), new Vector2(66.7938f, 3.25f), new Vector2(67.0438f, 3.25f), new Vector2(67.075f, 2.75f), new Vector2(67.95f, 2.0312f), new Vector2(67.95f, 0f) }),
            new Roof(false, new Vector2[] { new Vector2(74.5687f, 0f), new Vector2(74.5687f, 1.875f), new Vector2(75.1f, 2.6562f), new Vector2(75.1312f, 2.875f), new Vector2(75.725f, 2.9062f), new Vector2(75.7562f, 3.125f), new Vector2(76.0062f, 3.125f), new Vector2(76.0375f, 2.9062f), new Vector2(78.0375f, 2.9062f), new Vector2(78.1f, 2.6562f), new Vector2(78.6312f, 1.875f), new Vector2(78.6312f, 0f) }),
            new Roof(false, new Vector2[] { new Vector2(86.8375f, 0f), new Vector2(86.8375f, 2.1562f), new Vector2(88.275f, 3.4062f), new Vector2(88.3688f, 3.5625f), new Vector2(88.8063f, 3.125f), new Vector2(88.8688f, 3.125f), new Vector2(88.9f, 3.3438f), new Vector2(89.15f, 3.3438f), new Vector2(89.1813f, 2.8438f), new Vector2(89.9625f, 2.1562f), new Vector2(89.9625f, 0f) }),
            new Roof(false, new Vector2[] { new Vector2(98.6875f, 0f), new Vector2(98.6875f, 1.8125f), new Vector2(99.1562f, 2.5312f), new Vector2(99.1875f, 2.75f), new Vector2(99.7188f, 2.7812f), new Vector2(99.75f, 3f), new Vector2(100f, 3f), new Vector2(100.0312f, 2.7812f), new Vector2(101.7812f, 2.7812f), new Vector2(101.8438f, 2.5312f), new Vector2(102.3125f, 1.8125f), new Vector2(102.3125f, 0f) }),
            new Roof(false, new Vector2[] { new Vector2(109.375f, 0f), new Vector2(109.375f, 2f), new Vector2(110.9688f, 3.2812f), new Vector2(111.375f, 3.0312f), new Vector2(111.4375f, 2.9062f), new Vector2(111.5f, 2.9062f), new Vector2(111.5312f, 3.125f), new Vector2(111.7812f, 3.125f), new Vector2(111.8125f, 2.625f), new Vector2(112.625f, 2f), new Vector2(112.625f, 0f) }),
            new Roof(false, new Vector2[] { new Vector2(119.25f, 0f), new Vector2(119.25f, 2f), new Vector2(120.9688f, 3.4688f), new Vector2(121.2188f, 3.25f), new Vector2(121.3125f, 3.25f), new Vector2(121.5312f, 3f), new Vector2(121.5938f, 3.25f), new Vector2(121.8438f, 3.25f), new Vector2(121.875f, 2.75f), new Vector2(122.75f, 2.0312f), new Vector2(122.75f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(70.2406f, 0f), new Vector2(70.2406f, 0.7188f), new Vector2(70.4281f, 0.9062f), new Vector2(70.8031f, 0.9062f), new Vector2(70.9594f, 0.8125f), new Vector2(70.9594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(85.8406f, 0f), new Vector2(85.8406f, 0.7188f), new Vector2(86.0281f, 0.9062f), new Vector2(86.4031f, 0.9062f), new Vector2(86.5594f, 0.8125f), new Vector2(86.5594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(101.2406f, 0f), new Vector2(101.2406f, 0.7188f), new Vector2(101.4281f, 0.9062f), new Vector2(101.8031f, 0.9062f), new Vector2(101.9594f, 0.8125f), new Vector2(101.9594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(119.8406f, 0f), new Vector2(119.8406f, 0.7188f), new Vector2(120.0281f, 0.9062f), new Vector2(120.4031f, 0.9062f), new Vector2(120.5594f, 0.8125f), new Vector2(120.5594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(96.7f, 0f), new Vector2(96.7f, 1.4688f), new Vector2(96.8563f, 1.6562f), new Vector2(97.5438f, 1.6562f), new Vector2(97.7f, 1.4375f), new Vector2(97.7f, 0f) }),
            new Roof(false, new Vector2[] { new Vector2(136.775f, 0f), new Vector2(136.775f, 2f), new Vector2(138.3688f, 3.2812f), new Vector2(138.775f, 3.0312f), new Vector2(138.8375f, 2.9062f), new Vector2(138.9f, 2.9062f), new Vector2(138.9313f, 3.125f), new Vector2(139.1813f, 3.125f), new Vector2(139.2125f, 2.625f), new Vector2(140.025f, 2f), new Vector2(140.025f, 0f) }),
            new Roof(false, new Vector2[] { new Vector2(169.1875f, 0f), new Vector2(169.1875f, 1.8125f), new Vector2(169.6562f, 2.5312f), new Vector2(169.6875f, 2.75f), new Vector2(170.2188f, 2.7812f), new Vector2(170.25f, 3f), new Vector2(170.5f, 3f), new Vector2(170.5312f, 2.7812f), new Vector2(172.2812f, 2.7812f), new Vector2(172.3438f, 2.5312f), new Vector2(172.8125f, 1.8125f), new Vector2(172.8125f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(132.8406f, 0f), new Vector2(132.8406f, 0.7188f), new Vector2(133.0281f, 0.9062f), new Vector2(133.4031f, 0.9062f), new Vector2(133.5594f, 0.8125f), new Vector2(133.5594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(155.2406f, 0f), new Vector2(155.2406f, 0.7188f), new Vector2(155.4281f, 0.9062f), new Vector2(155.8031f, 0.9062f), new Vector2(155.9594f, 0.8125f), new Vector2(155.9594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(172.6406f, 0f), new Vector2(172.6406f, 0.7188f), new Vector2(172.8281f, 0.9062f), new Vector2(173.2031f, 0.9062f), new Vector2(173.3594f, 0.8125f), new Vector2(173.3594f, 0f) }),
            new Roof(true, new Vector2[] { new Vector2(167.9f, 0f), new Vector2(167.9f, 1.4688f), new Vector2(168.0563f, 1.6562f), new Vector2(168.7438f, 1.6562f), new Vector2(168.9f, 1.4375f), new Vector2(168.9f, 0f) }),
        };
        l.lights = new PointLight[]
        {
            new PointLight("WindowLights", 38.9781f, 1.2344f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 40.6344f, 1.2344f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 38.5094f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 38.1344f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 52.6156f, 2.5f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 52.6469f, 1.3906f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 52.0844f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 51.7094f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("LampLights", 16.5719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("LampLights", 35.5719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("LampLights", 46.7719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("LampLights", 57.1719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("WindowLights", 66.2156f, 2.5f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 66.2469f, 1.3906f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 65.6844f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 65.3094f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 76.1781f, 1.2344f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 77.8344f, 1.2344f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 75.7094f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 75.3344f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 88.4156f, 2.5938f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 89.1656f, 1.4844f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 88.0094f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 87.6344f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 99.5469f, 1.1719f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 101.7969f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 101.4219f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 111.0469f, 1.3281f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 111.7969f, 1.3281f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 110.5469f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 110.1719f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 121.0156f, 2.5f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 121.0469f, 1.3906f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 120.4844f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 120.1094f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("LampLights", 62.7719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("LampLights", 71.7719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("LampLights", 82.0719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("LampLights", 94.7719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("LampLights", 106.3719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("LampLights", 116.5719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("WindowLights", 138.4469f, 1.3281f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 139.1969f, 1.3281f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 137.9469f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 137.5719f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 170.0469f, 1.1719f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("WindowLights", 172.2969f, 1.0625f, 1f, 0.74f, 0.42f, 0.42f, 0.15f, 1.2f, 0.7f, 0.04f, 0.6f),
            new PointLight("WindowLights", 171.9219f, 0.9531f, 1f, 0.74f, 0.42f, 0.6f, 0.15f, 2f, 0.7f, 0.04f, 1f),
            new PointLight("LampLights", 134.3719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("LampLights", 175.5719f, 2.4375f, 1f, 0.78f, 0.46f, 1.35f, 0.4f, 5.2f, 0.55f, 0.06f, 1.6f),
            new PointLight("AuroraLights", 8f, 11f, 0.35f, 1f, 0.75f, 0.38f, 4f, 17f, 0.9f, 0.35f, 0f),
            new PointLight("AuroraLights", 30f, 11f, 0.35f, 1f, 0.75f, 0.38f, 4f, 17f, 0.9f, 0.35f, 0f),
            new PointLight("AuroraLights", 52f, 11f, 0.35f, 1f, 0.75f, 0.38f, 4f, 17f, 0.9f, 0.35f, 0f),
            new PointLight("AuroraLights", 74f, 11f, 0.35f, 1f, 0.75f, 0.38f, 4f, 17f, 0.9f, 0.35f, 0f),
            new PointLight("AuroraLights", 96f, 11f, 0.35f, 1f, 0.75f, 0.38f, 4f, 17f, 0.9f, 0.35f, 0f),
            new PointLight("AuroraLights", 118f, 11f, 0.35f, 1f, 0.75f, 0.38f, 4f, 17f, 0.9f, 0.35f, 0f),
            new PointLight("AuroraLights", 140f, 11f, 0.35f, 1f, 0.75f, 0.38f, 4f, 17f, 0.9f, 0.35f, 0f),
            new PointLight("AuroraLights", 162f, 11f, 0.35f, 1f, 0.75f, 0.38f, 4f, 17f, 0.9f, 0.35f, 0f),
        };
        return l;
    }
}
