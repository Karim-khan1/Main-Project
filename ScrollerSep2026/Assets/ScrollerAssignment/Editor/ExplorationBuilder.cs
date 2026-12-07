#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using ScrollerAssignment;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>
/// Exploration content: hidden nooks, coin trails, potions and timed bonus rooms in Level2 and Level3, and
/// Level4 (Spider Cavern) with spiders, slimes and skeleton knights, a lever and a castle gate before the trophy.
/// Every menu is safe to run again (it removes what it added before).
/// Menu: Scroller/Exploration/...
/// </summary>
public static class ExplorationBuilder
{
    internal const string Art = "Assets/ScrollerAssignment/Level4Cave/Art";
    const string ForestArt = "Assets/ScrollerAssignment/Level3Forest/Art/Forest";
    const string SkeletonArt = "Assets/ScrollerAssignment/Level3Forest/Art/Skeleton";
    const string Pixel = "Assets/Imported Assets/Pixel Adventure/";
    const string L2 = "Assets/Scenes/Level2_Frostworks.unity", L3 = "Assets/Scenes/Level3.unity", L4 = "Assets/Scenes/Level4.unity";
    const string GroupName = "Exploration (secrets, coins, bonus room)";

    [MenuItem("Scroller/Exploration/Rebuild everything (Level2 + Level3 secrets, Level4)")]
    public static void MenuAll() => Debug.Log(BuildAll());
    [MenuItem("Scroller/Exploration/Add secrets to Level2")] public static void MenuL2() => Debug.Log(AddLevel2());
    [MenuItem("Scroller/Exploration/Add secrets to Level3")] public static void MenuL3() => Debug.Log(AddLevel3());
    [MenuItem("Scroller/Exploration/Build Level4 (Spider Cavern)")] public static void MenuL4() => Debug.Log(BuildLevel4());
    [MenuItem("Scroller/Exploration/Reset saved coins, XP and bonus prizes")]
    public static void MenuReset()
    {
        PlayerProgress.ResetAll();
        foreach (var id in new[] { "L2_ice_vault", "L3_treetop", "L4_spider_den" }) PlayerPrefs.DeleteKey("Scroller.Bonus." + id);
        foreach (var s in new[] { "Level1", "Level2_Frostworks", "Level3", "Level4" }) PlayerPrefs.DeleteKey("Scroller.Cleared." + s);
        PlayerPrefs.Save(); Debug.Log("Coins, XP, levels, cleared stages and bonus prizes reset.");
    }

    public static string BuildAll()
    {
        string a = AddLevel2(), b = AddLevel3(), c = BuildLevel4();
        return a + "\n" + b + "\n" + c;
    }

    // ================================================================== art
    internal static bool imported;
    internal static void ImportArt()
    {
        if (imported) return;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            string f = System.IO.Path.GetFileNameWithoutExtension(path);
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.textureType = TextureImporterType.Sprite; s.spriteMode = (int)SpriteImportMode.Single; s.spritePixelsPerUnit = 16;
            s.filterMode = FilterMode.Point; s.spriteMeshType = SpriteMeshType.FullRect; s.mipmapEnabled = false; s.alphaIsTransparency = true;
            bool repeat = f.StartsWith("tile_") || f.StartsWith("bg_");
            s.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            bool bottom = f.StartsWith("prop_") || f.StartsWith("spider") || f == "gate_frame" || f == "door_bonus" || f == "lever_base" || f == "potion";
            s.spriteAlignment = (int)(bottom ? SpriteAlignment.BottomCenter : SpriteAlignment.Center);
            if (f.StartsWith("lever_u") || f.StartsWith("lever_d")) { s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = new Vector2(.5f, 3f / 20f); }
            if (f == "gate_bars") { s.spriteAlignment = (int)SpriteAlignment.BottomCenter; }
            ti.SetTextureSettings(s); ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport();
        }
        // coin icon for the HUD (loaded at runtime from Resources)
        const string icon = "Assets/ScrollerAssignment/Resources/ScrollerCoinIcon.png";
        var ii = AssetImporter.GetAtPath(icon) as TextureImporter;
        if (ii && ii.textureType != TextureImporterType.Sprite) { ii.textureType = TextureImporterType.Sprite; ii.filterMode = FilterMode.Point; ii.spritePixelsPerUnit = 16; ii.SaveAndReimport(); }
        imported = true;
    }
    internal static Sprite S(string name) { var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{name}.png"); if (!sp) throw new InvalidOperationException("Missing sprite " + name); return sp; }
    internal static Sprite[] Seq(string prefix, int n) => Enumerable.Range(0, n).Select(i => S(prefix + i)).ToArray();
    internal static Sprite F(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{ForestArt}/{name}.png");

    // ================================================================== helpers
    internal static int GroundLayer => LayerMask.NameToLayer("Ground");
    internal static Transform Group(string name, Transform parent) { var g = new GameObject(name); g.transform.SetParent(parent, false); return g.transform; }
    internal static SpriteRenderer Pic(string name, Sprite sp, Vector2 pos, Transform parent, string layer, int order, float scale = 1f, bool flip = false, Color? tint = null)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos; go.transform.localScale = Vector3.one * scale;
        var r = go.AddComponent<SpriteRenderer>(); r.sprite = sp; r.sortingLayerName = layer; r.sortingOrder = order; r.flipX = flip; r.color = tint ?? Color.white; return r;
    }
    internal static SpriteRenderer Tiled(string name, Sprite sp, Rect area, Transform parent, string layer, int order, Color? tint = null)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = area.center;
        var r = go.AddComponent<SpriteRenderer>(); r.sprite = sp; r.drawMode = SpriteDrawMode.Tiled; r.tileMode = SpriteTileMode.Continuous; r.size = area.size;
        r.sortingLayerName = layer; r.sortingOrder = order; r.color = tint ?? Color.white; return r;
    }
    internal static BoxCollider2D Solid(string name, Rect area, Transform parent)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.layer = GroundLayer;
        var b = go.AddComponent<BoxCollider2D>(); b.offset = area.center; b.size = area.size; return b;
    }
    /// <summary>Rock block: mossy top strip, rock fill, and a solid collider.</summary>
    internal static void Block(string name, Rect area, Transform parent, Color? tint = null, bool mossTop = true, bool ceilingEdge = false, string layer = "Ground", int order = 4)
    {
        var g = Group(name, parent);
        Tiled("Rock", S("tile_cave_rock"), area, g, layer, order, tint);
        if (mossTop) Tiled("Moss top", S("tile_cave_top"), new Rect(area.xMin, area.yMax - .75f, area.width, 1f), g, layer, order + 2, tint);
        if (ceilingEdge) Tiled("Hanging edge", S("tile_cave_ceiling"), new Rect(area.xMin, area.yMin - .5f, area.width, 1f), g, layer, order + 2, tint);
        Solid("Collider", area, g);
    }
    internal static TextMeshPro WorldText(string name, Vector2 pos, Transform parent, float size = 4f)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
        var t = go.AddComponent<TextMeshPro>(); if (TMP_Settings.defaultFontAsset) t.font = TMP_Settings.defaultFontAsset;
        t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = new Color(1f, .97f, .85f); t.fontStyle = FontStyles.Bold;
        t.rectTransform.sizeDelta = new Vector2(12f, 2f); t.sortingLayerID = SortingLayer.NameToID("Player"); t.sortingOrder = 50; t.text = "";
        go.SetActive(false); return t;
    }
    internal static T Interact<T>(string name, Vector2 pos, Vector2 size, Transform parent, string promptText = "") where T : Interactable2D
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = pos;
        var box = go.AddComponent<BoxCollider2D>(); box.isTrigger = true; box.size = size; box.offset = new Vector2(0, size.y * .5f);
        var c = go.AddComponent<T>(); c.prompt = WorldText("Prompt", pos + new Vector2(0, size.y + .6f), go.transform, 3.4f); return c;
    }

    internal static readonly List<Coin2D> madeCoins = new List<Coin2D>();
    internal static Coin2D Coin(Vector2 pos, Transform parent, int value = 1)
    {
        bool gem = value >= 5;
        var go = new GameObject(gem ? "Gem" : "Coin"); go.transform.SetParent(parent, false); go.transform.position = pos;
        var cc = go.AddComponent<CircleCollider2D>(); cc.isTrigger = true; cc.radius = gem ? .55f : .4f;
        var sr = Pic("Sprite", gem ? S("gem_0") : S("coin_0"), pos, go.transform, "Items", 7, gem ? 1.2f : 1f);
        var c = go.AddComponent<Coin2D>(); c.value = value; c.frames = gem ? Seq("gem_", 4) : Seq("coin_", 6); c.framesPerSecond = gem ? 6f : 10f;
        madeCoins.Add(c); return c;
    }
    internal static List<Coin2D> Line(Vector2 a, Vector2 b, int n, Transform parent)
    {
        var l = new List<Coin2D>(); for (int i = 0; i < n; i++) l.Add(Coin(Vector2.Lerp(a, b, n == 1 ? .5f : i / (n - 1f)), parent)); return l;
    }
    internal static List<Coin2D> Arc(Vector2 from, Vector2 to, float height, int n, Transform parent)
    {
        var l = new List<Coin2D>();
        for (int i = 0; i < n; i++) { float t = n == 1 ? .5f : i / (n - 1f); l.Add(Coin(Vector2.Lerp(from, to, t) + Vector2.up * (4f * height * t * (1 - t)), parent)); }
        return l;
    }
    internal static HealthPotion2D Potion(Vector2 feet, Transform parent)
    {
        var p = Interact<HealthPotion2D>("Health potion", feet, new Vector2(1.4f, 1.6f), parent);
        p.bottle = Pic("Bottle", S("potion"), feet + new Vector2(0, .1f), p.transform, "Items", 8, 1.1f);
        var lg = new GameObject("Potion glow"); lg.transform.SetParent(p.transform, false); lg.transform.position = feet + new Vector2(0, .6f);
        var l = lg.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.color = new Color(1f, .35f, .4f); l.intensity = .7f; l.pointLightOuterRadius = 2f; l.pointLightInnerRadius = .2f;
        return p;
    }
    internal static CoinShrine2D Shrine(Vector2 feet, Transform parent)
    {
        var s = Interact<CoinShrine2D>("Coin shrine (spend coins for hearts)", feet, new Vector2(1.6f, 2f), parent);
        Pic("Shrine", S("prop_coin_shrine"), feet, s.transform, "Background", 12);
        return s;
    }

    internal static TMP_Text CanvasText(string name, Vector2 anchor, Vector2 pos, float size)
    {
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        var existing = canvas.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == name);
        if (existing) return existing;
        var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(1100f, 60f);
        var t = go.AddComponent<TextMeshProUGUI>(); if (TMP_Settings.defaultFontAsset) t.font = TMP_Settings.defaultFontAsset;
        t.fontSize = size; t.alignment = TextAlignmentOptions.Center; t.color = new Color(1f, .93f, .55f); t.outlineWidth = .22f; t.outlineColor = new Color32(20, 14, 20, 255);
        t.raycastTarget = false; go.SetActive(false); return t;
    }
    internal static TMP_Text Toast => CanvasText("Secret toast", new Vector2(.5f, 1f), new Vector2(0, -120), 34);
    internal static TMP_Text BonusHud => CanvasText("Bonus room timer", new Vector2(.5f, 1f), new Vector2(0, -70), 32);

    internal static SecretArea2D Secret(string name, Rect inside, SpriteRenderer[] covers, Transform parent)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = inside.center;
        var b = go.AddComponent<BoxCollider2D>(); b.isTrigger = true; b.size = inside.size;
        var s = go.AddComponent<SecretArea2D>(); s.covers = covers; s.toast = Toast; return s;
    }

    // ================================================================== bonus room
    internal static BonusRoom2D BonusRoom(string id, string title, Vector2 o, int variant, Transform parent, Color wallTint, float seconds)
    {
        var root = Group("Bonus room | " + title, parent); root.position = Vector3.zero;
        Tiled("Brick backdrop", S("bg_bonus_brick"), new Rect(o.x - 15f, o.y - 6.5f, 30f, 13f), root, "Background", -20, new Color(.75f, .7f, .7f));
        Block("Floor", new Rect(o.x - 15f, o.y - 7.5f, 30f, 2.5f), root, wallTint);
        Block("Ceiling", new Rect(o.x - 15f, o.y + 5.5f, 30f, 2f), root, wallTint, false, true);
        Block("West wall", new Rect(o.x - 16f, o.y - 7.5f, 1.5f, 15f), root, wallTint, false);
        Block("East wall", new Rect(o.x + 14.5f, o.y - 7.5f, 1.5f, 15f), root, wallTint, false);
        var coinsRoot = Group("Challenge coins", root);
        var coins = new List<Coin2D>();
        Vector2 P(float x, float y) => new Vector2(o.x + x, o.y + y);
        void Plat(float x, float y, float w) => Block("Platform", new Rect(o.x + x - w * .5f, o.y + y - .5f, w, 1f), root, wallTint);
        if (variant == 0)
        {   // three hops, coins arcing over each, and a row along the floor
            Plat(-7f, -2f, 3f); Plat(0f, .5f, 3f); Plat(7f, -2f, 3f);
            coins.AddRange(Arc(P(-8.5f, -.6f), P(-5.5f, -.6f), 1.6f, 4, coinsRoot)); coins.AddRange(Arc(P(-1.5f, 1.9f), P(1.5f, 1.9f), 1.6f, 4, coinsRoot));
            coins.AddRange(Arc(P(5.5f, -.6f), P(8.5f, -.6f), 1.6f, 4, coinsRoot)); coins.AddRange(Line(P(-4f, -4.4f), P(4f, -4.4f), 5, coinsRoot));
            coins.AddRange(Line(P(11.5f, -4.4f), P(11.5f, -1f), 3, coinsRoot));
        }
        else if (variant == 1)
        {   // a climbing stair of ledges, coins in diagonal lines
            Plat(-8f, -2.5f, 3f); Plat(-3f, -.5f, 3f); Plat(2f, 1.5f, 3f); Plat(8f, -1f, 4f);
            coins.AddRange(Line(P(-9f, -1.2f), P(-7f, -1.2f), 3, coinsRoot)); coins.AddRange(Line(P(-4f, .8f), P(-2f, .8f), 3, coinsRoot));
            coins.AddRange(Line(P(1f, 2.8f), P(3f, 2.8f), 3, coinsRoot)); coins.AddRange(Arc(P(3.5f, 2.6f), P(7f, .4f), 1.5f, 4, coinsRoot));
            coins.AddRange(Line(P(6.5f, .3f), P(9.5f, .3f), 4, coinsRoot)); coins.AddRange(Line(P(-12f, -4.4f), P(12f, -4.4f), 5, coinsRoot));
        }
        else
        {   // zig-zag across narrow ledges
            Plat(-9f, -2f, 2f); Plat(-4.5f, 0f, 2f); Plat(0f, -2f, 2f); Plat(4.5f, 0f, 2f); Plat(9f, -2f, 2f);
            foreach (var x in new[] { -9f, -4.5f, 0f, 4.5f, 9f }) { float y = Mathf.Approximately(Mathf.Abs(x) % 9f, 0f) ? -.7f : 1.3f; coins.AddRange(Line(P(x - .6f, y), P(x + .6f, y), 2, coinsRoot)); }
            coins.AddRange(Arc(P(-8f, -.5f), P(-5.5f, 1.5f), 1.2f, 3, coinsRoot)); coins.AddRange(Arc(P(5.5f, 1.5f), P(8f, -.5f), 1.2f, 3, coinsRoot));
            coins.AddRange(Line(P(-12f, -4.4f), P(12f, -4.4f), 7, coinsRoot));
        }
        var prize = Coin(P(0f, 3.6f), root, 25); prize.name = "Prize gem"; prize.transform.localScale = Vector3.one * 1.5f;
        // torches
        foreach (var x in new[] { -10f, 10f })
        {
            var lg = new GameObject("Torch light"); lg.transform.SetParent(root, false); lg.transform.position = P(x, 3f);
            var l = lg.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.color = new Color(1f, .7f, .4f); l.intensity = 1f; l.pointLightOuterRadius = 9f;
        }
        var arrive = new GameObject("Arrival"); arrive.transform.SetParent(root, false); arrive.transform.position = P(-12f, -4.2f);
        var room = root.gameObject.AddComponent<BonusRoom2D>();
        room.bonusId = id; room.title = title; room.cameraBounds = new Rect(o.x - 15f, o.y - 6.5f, 30f, 13f); room.arrivalPoint = arrive.transform;
        room.timeLimit = seconds; room.challengeCoins = coins.ToArray(); room.prize = prize; room.hud = BonusHud;
        // exit door
        var exit = Interact<BonusDoor2D>("Exit door", P(-13.2f, -5f), new Vector2(1.8f, 2.6f), root);
        exit.isExit = true; exit.room = room; Pic("Door", S("door_bonus"), P(-13.2f, -5f), exit.transform, "Background", 12, 1f, false, new Color(.85f, .85f, 1f));
        return room;
    }
    internal static BonusDoor2D BonusEntrance(Vector2 feet, BonusRoom2D room, Transform parent)
    {
        var d = Interact<BonusDoor2D>("Bonus room door", feet, new Vector2(1.8f, 2.6f), parent);
        d.room = room; d.marker = Pic("Door", S("door_bonus"), feet, d.transform, "Background", 12);
        var lg = new GameObject("Door glow"); lg.transform.SetParent(d.transform, false); lg.transform.position = feet + new Vector2(0, 1.4f);
        var l = lg.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.color = new Color(1f, .85f, .4f); l.intensity = .8f; l.pointLightOuterRadius = 3.5f;
        return d;
    }

    // ================================================================== scene helpers
    internal static (Scene scene, AssignmentScene2D setup, Transform group) OpenFor(string path)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        ImportArt();
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        var setup = UnityEngine.Object.FindAnyObjectByType<AssignmentScene2D>();
        var old = setup.transform.Find(GroupName); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        madeCoins.Clear();
        return (scene, setup, Group(GroupName, setup.transform));
    }
    internal static void Save(Scene scene) { EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); }
    internal static BoxCollider2D FindCollider(string parent, string child)
    {
        return UnityEngine.Object.FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Include)
            .FirstOrDefault(b => b.name == child && b.transform.parent && b.transform.parent.name == parent);
    }
    internal static void SetBox(BoxCollider2D b, Rect r)
    {
        // world rect -> local offset/size (boundaries sit at scale 1)
        b.offset = (Vector2)b.transform.InverseTransformPoint(r.center); b.size = r.size; EditorUtility.SetDirty(b);
    }

    // ================================================================== Level2: Frostworks
    public static string AddLevel2()
    {
        var (scene, setup, g) = OpenFor(L2);
        var ice = new Color(.72f, .84f, 1f);
        // open two hidden doorways in the arena's side walls: low on the west (from the recovery gallery) and high on
        // the east (from the beacon landing)
        var west = FindCollider("Ground and jump route", "West boundary"); var east = FindCollider("Ground and jump route", "East boundary");
        if (!west || !east) throw new InvalidOperationException("Level2 boundaries not found");
        SetBox(west, Rect.MinMaxRect(-22.8f, -3.6f, -22f, 10f));
        SetBox(east, Rect.MinMaxRect(22f, -7f, 22.8f, 5.4f));
        Solid("East boundary above nook", Rect.MinMaxRect(22f, 8.4f, 22.8f, 10.8f), g);

        // west nook (x -27.5..-22): floor at -6, roof at -3.6
        var wm = Group("West wall mass", g);
        Block("Nook floor", Rect.MinMaxRect(-28.5f, -8f, -22f, -6f), wm, ice);
        Block("Above nook", Rect.MinMaxRect(-28.5f, -3.6f, -22.8f, 11f), wm, ice, false, true);
        Block("Nook back wall", Rect.MinMaxRect(-29.5f, -8f, -27.5f, 11f), wm, ice, false);
        var wCover = Tiled("Nook cover (fades)", S("tile_cave_rock"), Rect.MinMaxRect(-27.5f, -6f, -22f, -3.6f), g, "Player", 20, ice);
        var wSecret = Secret("Secret | West ice nook", Rect.MinMaxRect(-27.5f, -6f, -22.2f, -3.6f), new[] { wCover }, g);
        var wc = Group("Nook coins", wSecret.transform);
        Line(new Vector2(-26.5f, -5.2f), new Vector2(-23.5f, -5.2f), 4, wc); Coin(new Vector2(-25f, -4.3f), wc, 5);
        Potion(new Vector2(-27f, -6f), wSecret.transform);

        // east nook (x 22..28): floor 5.4, roof 8.4, with the bonus room door at its back
        var em = Group("East wall mass", g);
        Block("Below nook", Rect.MinMaxRect(22.8f, -8f, 29f, 5.4f), em, ice);
        Block("Above nook", Rect.MinMaxRect(22.8f, 8.4f, 29f, 11f), em, ice, false, true);
        Block("Nook back wall", Rect.MinMaxRect(28f, 5.4f, 30f, 8.4f), em, ice, false);
        var eCover = Tiled("Nook cover (fades)", S("tile_cave_rock"), Rect.MinMaxRect(22f, 5.4f, 28f, 8.4f), g, "Player", 20, ice);
        var eSecret = Secret("Secret | East vault nook", Rect.MinMaxRect(22.2f, 5.4f, 28f, 8.4f), new[] { eCover }, g);
        var room = BonusRoom("L2_ice_vault", "Ice Vault bonus", new Vector2(300f, 0f), 0, g, ice, 20f);
        BonusEntrance(new Vector2(26.6f, 5.4f), room, eSecret.transform);
        Line(new Vector2(23f, 6.2f), new Vector2(25f, 6.2f), 3, eSecret.transform);

        // coin trails on the main climb and along the recovery gallery
        var trail = Group("Coin trails", g);
        Line(new Vector2(-18f, -6.6f + 1.2f), new Vector2(18f, -6.6f + 1.2f), 10, trail);
        Arc(new Vector2(-13.6f, -3.4f), new Vector2(-12.6f, -2.2f), 1.2f, 3, trail);
        Arc(new Vector2(-4.4f, -1.2f), new Vector2(-3.4f, .2f), 1.5f, 3, trail);
        Arc(new Vector2(9.6f, 2.6f), new Vector2(10.6f, 3.9f), 1.4f, 3, trail);
        Potion(new Vector2(-1.4f, -.6f), g);

        var cam = Camera.main.GetComponent<FrostworksCamera>(); cam.worldBounds = Rect.MinMaxRect(-28f, -7f, 28.5f, 10f); EditorUtility.SetDirty(cam);
        Save(scene);
        return $"Level2: two hidden nooks (west gallery, east vault with the bonus room door), {madeCoins.Count} coins/gems, 2 potions, bonus room 'Ice Vault'.";
    }

    // ================================================================== Level3: Autumn Forest
    public static string AddLevel3()
    {
        var (scene, setup, g) = OpenFor(L3);
        var forest = new Color(.95f, .85f, .75f);
        // hidden hollow beyond the west edge, at path height
        var west = FindCollider("Ground", "West edge");
        if (!west) throw new InvalidOperationException("Level3 west edge not found");
        SetBox(west, Rect.MinMaxRect(-32f, -1.4f, -31f, 15f));
        var wm = Group("West hollow walls", g);
        var cob = F("tile_cobble"); var fill = F("tile_ground_fill"); var top = F("tile_ground_top");
        Tiled("Floor soil", fill, Rect.MinMaxRect(-37.5f, -9.5f, -31f, -5f), wm, "Ground", 3); Tiled("Floor top", top, Rect.MinMaxRect(-37.5f, -5f, -31f, -4f), wm, "Ground", 6);
        Solid("Floor", Rect.MinMaxRect(-37.5f, -9.5f, -31f, -4f), wm);
        Tiled("Rock above", cob, Rect.MinMaxRect(-37.5f, -1.4f, -31f, 12f), wm, "Ground", 4, new Color(.8f, .75f, .7f)); Solid("Rock above", Rect.MinMaxRect(-37.5f, -1.4f, -32f, 12f), wm);
        Tiled("Back wall", cob, Rect.MinMaxRect(-39f, -9.5f, -37.5f, 12f), wm, "Ground", 4, new Color(.8f, .75f, .7f)); Solid("Back wall", Rect.MinMaxRect(-39f, -9.5f, -37.5f, 12f), wm);
        var cover = Tiled("Hollow cover (fades)", cob, Rect.MinMaxRect(-37.5f, -4f, -31f, -1.4f), g, "Player", 20, new Color(.8f, .75f, .7f));
        var sec = Secret("Secret | West hollow", Rect.MinMaxRect(-37.5f, -4f, -31.2f, -1.4f), new[] { cover }, g);
        Line(new Vector2(-36.5f, -3.3f), new Vector2(-33f, -3.3f), 4, sec.transform); Coin(new Vector2(-34.7f, -2.3f), sec.transform, 5);
        Shrine(new Vector2(-36.5f, -4f), sec.transform);

        // treetop route above the hollow clearing: three branch ledges from the high stone ledge, ending at the bonus door
        var tops = Group("Treetop ledges", g);
        void Ledge(float x, float y, float w)
        {
            var lg = Group("Branch ledge", tops);
            Tiled("Top", top, new Rect(x - w * .5f, y - 1f, w, 1f), lg, "Ground", 6); Tiled("Under", cob, new Rect(x - w * .5f, y - 1.6f, w, .6f), lg, "Ground", 5, new Color(.7f, .6f, .5f));
            Solid("Collider", new Rect(x - w * .5f, y - 1.6f, w, 1.6f), lg);
        }
        Ledge(14.5f, 2.2f, 3f); Ledge(19.5f, 4.2f, 3f); Ledge(25f, 5.6f, 4f);
        Arc(new Vector2(11f, .2f), new Vector2(13.5f, 2.8f), 1.2f, 4, tops); Line(new Vector2(18.6f, 4.9f), new Vector2(20.4f, 4.9f), 3, tops);
        var room = BonusRoom("L3_treetop", "Treetop Hideaway bonus", new Vector2(300f, 0f), 1, g, new Color(.9f, .8f, .65f), 22f);
        BonusEntrance(new Vector2(26.2f, 5.6f), room, tops);
        Potion(new Vector2(23.8f, 5.6f), tops);

        var trail = Group("Coin trails", g);
        Line(new Vector2(-26f, -3.2f), new Vector2(-19f, -3.2f), 6, trail);
        Arc(new Vector2(-6.8f, -3f), new Vector2(-5.2f, -1.7f), 1.4f, 3, trail);
        Line(new Vector2(31f, -1.7f), new Vector2(41f, -.2f), 7, trail);
        Potion(new Vector2(4.5f, -2.5f), g);

        var cam = Camera.main.GetComponent<FrostworksCamera>(); cam.worldBounds = Rect.MinMaxRect(-38.5f, -8f, 55f, 10f); EditorUtility.SetDirty(cam);
        Save(scene);
        return $"Level3: hidden west hollow (coins, gem, coin shrine), treetop ledges to the bonus door, {madeCoins.Count} coins/gems, 2 potions, bonus room 'Treetop Hideaway'.";
    }

    // ================================================================== Level4: Spider Cavern
    const float Bottom = -9.5f;
    public static string BuildLevel4()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        ImportArt();
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(L4)) AssetDatabase.DeleteAsset(L4);
        if (!AssetDatabase.CopyAsset(L3, L4)) throw new InvalidOperationException("Could not copy Level3 as the base for Level4.");
        var scene = EditorSceneManager.OpenScene(L4, OpenSceneMode.Single);
        madeCoins.Clear();
        var setup = UnityEngine.Object.FindAnyObjectByType<AssignmentScene2D>(); var setupT = setup.transform;
        var portal = setupT.GetComponentInChildren<ScenePortal2D>(true); var checkpoint = setupT.GetComponentInChildren<AssignmentCheckpoint2D>(true);
        foreach (Transform c in setupT.Cast<Transform>().ToArray()) if (c != portal.transform && c != checkpoint.transform) UnityEngine.Object.DestroyImmediate(c.gameObject);
        foreach (Transform c in portal.transform.Cast<Transform>().ToArray()) if (c.GetComponent<SpriteRenderer>()) UnityEngine.Object.DestroyImmediate(c.gameObject);
        foreach (Transform c in checkpoint.transform.Cast<Transform>().ToArray()) if (c.GetComponent<SpriteRenderer>()) UnityEngine.Object.DestroyImmediate(c.gameObject);

        var world = Group("Spider Cavern", setupT);
        var bg = Group("Background", world); var ground = Group("Ground", world); var props = Group("Props", world);
        var enemiesRoot = Group("Enemies", world); var ex = Group(GroupName, setupT);

        // ---------------- background: open sky at the cliff, then the dark cavern wall
        var sky = F("bg_sky_far");
        if (sky) { var r = Tiled("Sky", sky, new Rect(-50f, -4f, 70f, 18f), bg, "Background", -40); r.gameObject.AddComponent<ParallaxLayer2D>().followX = .85f; }
        var trees = F("bg_mid_trees");
        if (trees) { var r = Tiled("Far woods", trees, new Rect(-50f, -6f, 70f, 18f), bg, "Background", -36, new Color(.55f, .6f, .75f)); var p = r.gameObject.AddComponent<ParallaxLayer2D>(); p.followX = .6f; p.followY = .4f; }
        Tiled("Cavern wall", S("bg_cave_far"), Rect.MinMaxRect(-13f, -10f, 78f, 14f), bg, "Background", -30);
        var mid = Tiled("Cavern silhouettes", S("bg_cave_mid"), Rect.MinMaxRect(-13f, -9f, 78f, 3f), bg, "Background", -28, new Color(.7f, .7f, .8f));
        foreach (var (x, y) in new[] { (12f, 2.2f), (44f, 2.2f) }) Pic("Light shaft", S("fx_light_shaft"), new Vector2(x, y), bg, "Background", -10, 2.2f);

        // ---------------- ground (top heights) and ceiling
        var segs = new (string n, float l, float r, float t)[] {
            ("01 Cliff entrance", -30f, -14f, -2f), ("02 Cave mouth", -14f, 0f, -5f), ("03 Rock step", 0f, 6f, -3.5f),
            ("04 Spider gallery", 6f, 26f, -5f), ("05 Skull steps", 26f, 32f, -3.5f), ("06 Guard post", 32f, 38f, -2f),
            ("07 Slime hollow", 38f, 56f, -5f), ("08 Gate court", 56f, 74f, -2f) };
        foreach (var s in segs) Block(s.n, Rect.MinMaxRect(s.l, Bottom, s.r, s.t), ground);
        Block("Ceiling | cave", Rect.MinMaxRect(-12f, 5f, 56f, 14f), ground, null, false, true);
        Block("Ceiling | gate court", Rect.MinMaxRect(56f, 3f, 74f, 14f), ground, null, false, true);
        Block("Cave mouth lip", Rect.MinMaxRect(-13f, 1.2f, -11f, 5f), ground, null, false, true);
        Block("West cliff wall", Rect.MinMaxRect(-31f, Bottom, -30f, 16f), ground, null, false);
        Block("East wall", Rect.MinMaxRect(74f, Bottom, 76f, 16f), ground, null, false);
        // ledges over the spider gallery and the lever shelf
        Block("Gallery ledge west", Rect.MinMaxRect(10f, -2.2f, 13f, -1.2f), ground); Block("Gallery ledge east", Rect.MinMaxRect(17f, -2.2f, 20f, -1.2f), ground);
        Block("Shelf step", Rect.MinMaxRect(37.5f, -.3f, 39.5f, .5f), ground);
        Block("Lever shelf", Rect.MinMaxRect(40f, 1.7f, 46f, 2.5f), ground);
        Solid("Hidden shelf (continues behind the rock)", Rect.MinMaxRect(46f, 1.7f, 52.5f, 2.5f), ground);
        Block("Hidden shelf back wall", Rect.MinMaxRect(52.5f, 1.7f, 54f, 5f), ground, null, false);

        // ---------------- props
        Pic("Dead tree", S("prop_dead_tree"), new Vector2(-26f, -2f), props, "Background", 9, 1.6f);
        Pic("Dead tree", S("prop_dead_tree"), new Vector2(-18.5f, -2f), props, "Background", 9, 1.2f, true);
        Pic("Danger sign", S("prop_sign_skull"), new Vector2(-15f, -2f), props, "Background", 10);
        foreach (var (x, y, n, sc) in new[] { (-6f, -5f, "prop_mushroom_big", 1f), (-9f, -5f, "prop_mushroom_tall", 1f), (3f, -3.5f, "prop_mushroom_small", 1f),
            (15f, -5f, "prop_mushroom_tall", 1.2f), (23.5f, -5f, "prop_mushroom_big", 1.2f), (35f, -2f, "prop_mushroom_small", 1f), (50f, -5f, "prop_mushroom_big", 1f), (62f, -2f, "prop_mushroom_tall", 1f) })
        {
            Pic("Mushroom", S(n), new Vector2(x, y), props, "Background", 11, sc);
            var lg = new GameObject("Mushroom glow"); lg.transform.SetParent(props, false); lg.transform.position = new Vector2(x, y + 1.6f * sc);
            var l = lg.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.color = new Color(.5f, 1f, .45f); l.intensity = .75f; l.pointLightOuterRadius = 4.5f; l.pointLightInnerRadius = .3f;
        }
        Pic("Skull rock", S("prop_skull_rock"), new Vector2(28.5f, -3.5f), props, "Background", 10, 1.1f);
        Pic("Skull rock", S("prop_skull_rock"), new Vector2(54f, -5f), props, "Background", 10);
        foreach (var x in new[] { 26.5f, 37.4f, 57.2f, 72.5f }) Pic("Skull pillar", S("prop_skull_pillar"), new Vector2(x, x < 30 ? -3.5f : (x < 40 ? -2f : -2f)), props, "Background", 9);
        foreach (var x in new[] { -8f, -2f, 8f, 14f, 21f, 29f, 41f, 48f, 60f, 67f }) Pic("Hanging vine", S("prop_vine"), new Vector2(x, x > 56 ? 3f : 5f), props, "Background", 13, 1f + (Mathf.Abs(x) % 3) * .2f).transform.localPosition += Vector3.down * 2.5f;
        Fireflies(world);

        // ---------------- hidden shelf: rock cover hides its continuation, coins and the bonus room door
        var cover = Tiled("Shelf cover (fades)", S("tile_cave_rock"), Rect.MinMaxRect(46f, 1.7f, 52.5f, 5f), ex, "Player", 20);
        var sec = Secret("Secret | Behind the lever shelf", Rect.MinMaxRect(46.2f, 2.5f, 52.5f, 5f), new[] { cover }, ex);
        var room = BonusRoom("L4_spider_den", "Spider Den bonus", new Vector2(300f, 0f), 2, ex, new Color(.85f, .8f, .95f), 24f);
        BonusEntrance(new Vector2(51.3f, 2.5f), room, sec.transform);
        Line(new Vector2(47f, 3.2f), new Vector2(49.5f, 3.2f), 3, sec.transform);

        // ---------------- lever and castle gate
        var gateGo = new GameObject("Castle gate"); gateGo.transform.SetParent(world, false); gateGo.transform.position = new Vector2(59f, -2f); gateGo.layer = GroundLayer;
        var gBox = gateGo.AddComponent<BoxCollider2D>(); gBox.offset = new Vector2(0f, 2.5f); gBox.size = new Vector2(1.2f, 5f);
        Pic("Arch", S("gate_frame"), new Vector2(59f, -2f), gateGo.transform, "Background", 14);
        var bars = Pic("Portcullis", S("gate_bars"), new Vector2(59f, -2f), gateGo.transform, "Ground", 9);
        var gate = gateGo.AddComponent<CastleGate2D>(); gate.bars = bars.transform; gate.liftHeight = 3.4f;
        foreach (var x in new[] { 56.6f, 61.4f })
        {
            var lg = new GameObject("Gate torch"); lg.transform.SetParent(gateGo.transform, false); lg.transform.position = new Vector2(x, 1.5f);
            var l = lg.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.color = new Color(1f, .65f, .35f); l.intensity = 1f; l.pointLightOuterRadius = 5f;
        }
        var lever = Interact<Lever2D>("Gate lever", new Vector2(42.5f, 2.5f), new Vector2(1.8f, 2f), world);
        Pic("Base", S("lever_base"), new Vector2(42.5f, 2.5f), lever.transform, "Background", 12);
        lever.handle = Pic("Handle", S("lever_up"), new Vector2(42.5f, 2.95f), lever.transform, "Background", 13);
        lever.upSprite = S("lever_up"); lever.downSprite = S("lever_down"); lever.gate = gate;

        // ---------------- enemies: spiders, slimes, skeleton knights
        var made = new List<StompEnemy2D> {
            Slime("Slime 1 | Cave mouth", -12f, -2f, -5f, enemiesRoot, false),
            Spider("Cave spider 1 | Spider gallery", 7f, 15f, -5f, enemiesRoot, 5.5f),
            Spider("Cave spider 2 | Spider gallery", 16f, 25.5f, -5f, enemiesRoot, 5.5f),
            Skeleton("Skeleton Spearman 1 | Guard post", true, 32.5f, 37.5f, -2f, enemiesRoot, false),
            Slime("Slime 2 | Slime hollow", 39f, 46f, -5f, enemiesRoot, true),
            Slime("Slime 3 | Slime hollow", 47f, 55.5f, -5f, enemiesRoot, false),
            Spider("Cave spider 3 | Slime hollow", 47f, 55f, -5f, enemiesRoot, 3.6f),
            Skeleton("Skeleton Knight 2 | Gate court", false, 61.5f, 69.5f, -2f, enemiesRoot, false),
        };
        var encGo = new GameObject("Cavern enemies"); encGo.transform.SetParent(setupT, false);
        var encounter = encGo.AddComponent<EnemyEncounter2D>(); encounter.Configure(made.ToArray());

        // ---------------- coins, potions, shrine
        var trail = Group("Coin trails", ex);
        Line(new Vector2(-27f, -1.2f), new Vector2(-20f, -1.2f), 5, trail);
        Arc(new Vector2(-13.5f, -.5f), new Vector2(-10f, -4f), 1.5f, 4, trail);
        Line(new Vector2(10.5f, -.7f), new Vector2(12.5f, -.7f), 3, trail); Line(new Vector2(17.5f, -.7f), new Vector2(19.5f, -.7f), 3, trail);
        Arc(new Vector2(13.5f, -1f), new Vector2(16.5f, -1f), 1.4f, 3, trail);
        Line(new Vector2(40.5f, 3.2f), new Vector2(41.5f, 3.2f), 2, trail); Coin(new Vector2(-5f, -1.2f), trail, 5);
        Potion(new Vector2(4.5f, -3.5f), ex); Potion(new Vector2(44.8f, 2.5f), ex); Potion(new Vector2(64.5f, -2f), ex);
        Shrine(new Vector2(29.8f, -3.5f), ex);

        // ---------------- checkpoint, trophy exit, player start
        checkpoint.name = "Skull steps checkpoint"; checkpoint.transform.position = new Vector3(27.5f, -2.7f, 0);
        var cpSp = AssetDatabase.LoadAllAssetsAtPath(Pixel + "Items/Checkpoints/Checkpoint/Checkpoint (No Flag).png").OfType<Sprite>().FirstOrDefault();
        if (cpSp)
        {
            var m = Pic("Checkpoint marker", cpSp, Vector2.zero, checkpoint.transform, "Items", 6); float sc = 1.4f / cpSp.bounds.size.y; m.transform.localScale = Vector3.one * sc;
            m.transform.position = new Vector3(27.5f, -3.5f - cpSp.bounds.min.y * sc, 0);
            var cso = new SerializedObject(checkpoint); cso.FindProperty("marker").objectReferenceValue = m; cso.ApplyModifiedPropertiesWithoutUndo();
        }
        portal.name = "Exit | Trophy of the Spider Cavern"; portal.transform.position = new Vector3(70f, -.8f, 0);
        var area = portal.GetComponent<BoxCollider2D>(); area.size = new Vector2(2f, 2.4f); area.offset = Vector2.zero;
        var trophySp = AssetDatabase.LoadAllAssetsAtPath(Pixel + "Items/Checkpoints/End/End (Idle).png").OfType<Sprite>().First();
        var trophy = Pic("Trophy", trophySp, Vector2.zero, portal.transform, "Items", 8, 2.6f); trophy.transform.position = new Vector3(70f, -2f - trophySp.bounds.min.y * 2.6f, 0);
        portal.destinationScene = "MainMenu"; portal.destinationLabel = "Claim the trophy"; portal.encounter = encounter; portal.marker = trophy;
        if (portal.prompt) portal.prompt.transform.position = new Vector3(70f, 1.2f, 0);

        var player = UnityEngine.Object.FindAnyObjectByType<Player>(); player.transform.position = new Vector3(-27f, -1f, 0);
        var spawn = new GameObject("Cavern start"); spawn.transform.SetParent(setupT, false); spawn.transform.position = player.transform.position;
        var lso = new SerializedObject(player.GetComponent<PlayerLife2D>()); var rp = lso.FindProperty("respawnPoint"); if (rp != null) { rp.objectReferenceValue = spawn.transform; lso.ApplyModifiedPropertiesWithoutUndo(); }

        setup.encounter = encounter; setup.fallLimit = -12f; EditorUtility.SetDirty(setup);
        var cam = Camera.main; var follow = cam.GetComponent<FrostworksCamera>();
        follow.target = player.transform; follow.worldBounds = Rect.MinMaxRect(-30f, -9f, 74f, 12f); cam.orthographicSize = 6.5f;
        cam.backgroundColor = new Color(.08f, .06f, .1f); cam.transform.position = new Vector3(-20f, 0f, -10f);
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include))
            if (l.lightType == Light2D.LightType.Global) { l.color = new Color(.78f, .8f, .95f); l.intensity = .62f; }
        Save(scene);
        AddToBuild();
        string link = LinkLevel3();
        return $"Level4 built: {segs.Length} ground sections, {made.Count} enemies (3 spiders, 3 slimes, 2 skeletons), lever + castle gate, {madeCoins.Count} coins/gems, 3 potions, bonus room 'Spider Den'. {link}";
    }

    internal static void AddToBuild()
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (list.Any(s => s.path == L4)) return;
        int i = list.FindIndex(s => s.path == L3);
        list.Insert(i >= 0 ? i + 1 : list.Count, new EditorBuildSettingsScene(L4, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
    internal static string LinkLevel3()
    {
        var scene = EditorSceneManager.OpenScene(L3, OpenSceneMode.Single);
        var portal = UnityEngine.Object.FindAnyObjectByType<ScenePortal2D>(FindObjectsInactive.Include);
        portal.destinationScene = "Level4"; portal.destinationLabel = "Enter the Spider Cavern"; EditorUtility.SetDirty(portal);
        Save(scene);
        return "Level3's trophy now leads to Level4.";
    }

    // ---------------- enemy makers
    internal static Material spriteMat;
    internal static Material SpriteMat { get { if (!spriteMat) { var probe = new GameObject("probe").AddComponent<SpriteRenderer>(); spriteMat = probe.sharedMaterial; UnityEngine.Object.DestroyImmediate(probe.gameObject); } return spriteMat; } }

    internal static StompEnemy2D Slime(string name, float left, float right, float top, Transform parent, bool startRight)
    {
        var frames = AssetDatabase.LoadAllAssetsAtPath(Pixel + "Enemies/Slime/Idle-Run (44x30).png").OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = new Vector3((left + right) * .5f, top, 0);
        var enemy = go.AddComponent<StompEnemy2D>();
        var box = go.GetComponent<BoxCollider2D>(); box.size = new Vector2(1.15f, .8f); box.offset = new Vector2(0f, .4f);
        const float sc = 3.2f;
        var sr = Pic("Slime sprite", frames[0], Vector2.zero, go.transform, "Enemy", 2, sc);
        sr.transform.localPosition = new Vector3(0f, -frames[0].bounds.min.y * sc, 0f);
        enemy.Configure(sr, frames, frames, left + .6f, right - .6f, .8f, new Color(.75f, 1f, .7f));
        enemy.startMovingRight = startRight; enemy.terrainMask = 1 << GroundLayer; enemy.framesPerSecond = 12f;
        return enemy;
    }

    internal static StompEnemy2D Spider(string name, float left, float right, float top, Transform parent, float hang)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = new Vector3((left + right) * .5f, top, 0);
        var enemy = go.AddComponent<StompEnemy2D>();
        var box = go.GetComponent<BoxCollider2D>(); box.size = new Vector2(1.4f, .85f); box.offset = new Vector2(0f, .45f);
        var walk = Seq("spider_walk_", 4); var hit = Seq("spider_hit_", 2);
        var sr = Pic("Spider sprite", walk[0], new Vector2((left + right) * .5f, top), go.transform, "Enemy", 2);
        enemy.Configure(sr, walk, hit, left + .8f, right - .8f, 1.6f, Color.white);
        enemy.startMovingRight = true; enemy.terrainMask = 1 << GroundLayer; enemy.framesPerSecond = 12f;
        var sp = go.AddComponent<CaveSpider2D>(); sp.hangHeight = hang; sp.hangSprite = S("spider_hang"); sp.triggerRange = 3f;
        var tgo = new GameObject("Silk thread"); tgo.transform.SetParent(go.transform, false);
        var lr = tgo.AddComponent<LineRenderer>(); lr.positionCount = 2; lr.useWorldSpace = true; lr.widthMultiplier = .05f; lr.sharedMaterial = SpriteMat;
        lr.startColor = lr.endColor = new Color(.85f, .85f, .9f, .75f); lr.sortingLayerName = "Enemy"; lr.sortingOrder = 1;
        lr.SetPosition(0, go.transform.position + Vector3.up * (hang + 1.2f)); lr.SetPosition(1, go.transform.position + Vector3.up * hang);
        sp.thread = lr;
        return enemy;
    }

    internal static Sprite[] SkFrames(string kind, string anim)
    {
        var l = new List<Sprite>(); for (int i = 0; ; i++) { var s = AssetDatabase.LoadAssetAtPath<Sprite>($"{SkeletonArt}/{kind}_{anim}_{i}.png"); if (!s) break; l.Add(s); }
        return l.ToArray();
    }
    internal static StompEnemy2D Skeleton(string name, bool spear, float left, float right, float top, Transform parent, bool startRight)
    {
        string kind = spear ? "spear" : "knight";
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = new Vector3((left + right) * .5f, top, 0);
        var enemy = go.AddComponent<StompEnemy2D>();
        var box = go.GetComponent<BoxCollider2D>(); box.size = new Vector2(1.1f, 1.95f); box.offset = new Vector2(0f, .975f);
        var sr = Pic("Skeleton sprite", SkFrames(kind, "walk")[0], new Vector2((left + right) * .5f, top), go.transform, "Enemy", 2);
        enemy.Configure(sr, SkFrames(kind, "walk"), SkFrames(kind, "hit"), left + .6f, right - .6f, spear ? 1.15f : .95f, new Color(.92f, .9f, 1f));
        enemy.startMovingRight = startRight; enemy.terrainMask = 1 << GroundLayer; enemy.framesPerSecond = 9f;
        var k = go.AddComponent<SkeletonKnight2D>(); k.attackFrames = SkFrames(kind, "attack"); k.activeFrom = 3; k.activeTo = spear ? 5 : 4; k.attackFramesPerSecond = spear ? 11f : 12f;
        if (spear) { k.triggerRange = 2.3f; k.hitCenter = new Vector2(1.55f, 1.05f); k.hitSize = new Vector2(1.9f, .8f); }
        else { k.triggerRange = 1.9f; k.hitCenter = new Vector2(1.15f, 1.2f); k.hitSize = new Vector2(1.5f, 1.9f); }
        k.cooldown = spear ? 1.3f : 1.1f;
        return enemy;
    }

    internal static void Fireflies(Transform parent)
    {
        var go = new GameObject("Fireflies"); go.transform.SetParent(parent, false); go.transform.position = new Vector3(30f, -1f, 0);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f); main.startSpeed = 0f; main.startSize = new ParticleSystem.MinMaxCurve(.12f, .2f);
        main.maxParticles = 120; main.simulationSpace = ParticleSystemSimulationSpace.World; main.prewarm = true; main.gravityModifier = 0f;
        var em = ps.emission; em.rateOverTime = 14f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(84f, 8f, 1f);
        var noise = ps.noise; noise.enabled = true; noise.strength = .6f; noise.frequency = .3f;
        var col = ps.colorOverLifetime; col.enabled = true;
        var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(new Color(.8f, 1f, .5f), 0f), new GradientColorKey(new Color(.8f, 1f, .5f), 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .2f), new GradientAlphaKey(.3f, .5f), new GradientAlphaKey(1f, .8f), new GradientAlphaKey(0f, 1f) });
        col.color = grad;
        var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.mode = ParticleSystemAnimationMode.Sprites; tsa.AddSprite(S("fx_firefly"));
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = SpriteMat; r.sortingLayerName = "Background"; r.sortingOrder = 30;
    }
}
#endif
