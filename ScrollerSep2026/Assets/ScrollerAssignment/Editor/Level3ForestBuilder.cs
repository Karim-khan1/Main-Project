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

/// <summary>
/// Builds Level3 (Autumn Forest): copies Level2's shared setup (player, HUD, menus, camera), replaces the level with an
/// autumn forest, five skeleton enemies and the trophy exit, and links Level2's exit to it. Safe to run again.
/// Menu: Scroller/Build Level3 (Autumn Forest)
/// </summary>
public static class Level3ForestBuilder
{
    const string Root = "Assets/ScrollerAssignment/Level3Forest";
    const string ArtSkeleton = Root + "/Art/Skeleton";
    const string ArtForest = Root + "/Art/Forest";
    const string ScenePath = "Assets/Scenes/Level3.unity";
    const string Level2Path = "Assets/Scenes/Level2_Frostworks.unity";
    const string Pixel = "Assets/Imported Assets/Pixel Adventure/";
    const float Bottom = -9.5f;

    [MenuItem("Scroller/Build Level3 (Autumn Forest)")]
    public static void Menu() => Debug.Log(Build());

    // ------------------------------------------------------------------ art import
    public static void ImportArt()
    {
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/Art" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            string file = System.IO.Path.GetFileNameWithoutExtension(path);
            bool skeleton = path.Contains("/Skeleton/");
            bool repeat = file.StartsWith("bg_") || file.StartsWith("tile_");
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.textureType = TextureImporterType.Sprite; s.spriteMode = (int)SpriteImportMode.Single; s.spritePixelsPerUnit = 16;
            s.filterMode = FilterMode.Point; s.spriteMeshType = SpriteMeshType.FullRect; s.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            s.mipmapEnabled = false; s.alphaIsTransparency = true;
            if (skeleton) { s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = new Vector2(34f / 64f, 1.5f / 48f); }
            else if (file.StartsWith("prop_")) { s.spriteAlignment = (int)SpriteAlignment.BottomCenter; }
            else s.spriteAlignment = (int)SpriteAlignment.Center;
            ti.SetTextureSettings(s);
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
        }
    }
    static Sprite Art(string folder, string name)
    {
        var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{folder}/{name}.png");
        if (!sp) throw new InvalidOperationException("Missing sprite " + folder + "/" + name);
        return sp;
    }
    static Sprite[] Frames(string kind, string anim)
    {
        var list = new List<Sprite>();
        for (int i = 0; ; i++) { var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{ArtSkeleton}/{kind}_{anim}_{i}.png"); if (!sp) break; list.Add(sp); }
        if (list.Count == 0) throw new InvalidOperationException("Missing frames " + kind + " " + anim);
        return list.ToArray();
    }

    // ------------------------------------------------------------------ helpers
    static Transform Group(string name, Transform parent) { var g = new GameObject(name); g.transform.SetParent(parent, false); return g.transform; }
    static SpriteRenderer Pic(string name, Sprite sprite, Vector2 pos, Transform parent, string layer, int order, float scale = 1f, bool flip = false)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos; go.transform.localScale = Vector3.one * scale;
        var r = go.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.sortingLayerName = layer; r.sortingOrder = order; r.flipX = flip; return r;
    }
    static SpriteRenderer Tiled(string name, Sprite sprite, Vector2 centre, Vector2 size, Transform parent, string layer, int order, Color? tint = null)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = centre;
        var r = go.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.drawMode = SpriteDrawMode.Tiled; r.tileMode = SpriteTileMode.Continuous; r.size = size;
        r.sortingLayerName = layer; r.sortingOrder = order; r.color = tint ?? Color.white; return r;
    }

    struct Seg { public string name; public float left, right, top; public bool cobble; public Seg(string n, float l, float r, float t, bool c) { name = n; left = l; right = r; top = t; cobble = c; } }

    // ------------------------------------------------------------------ build
    public static string Build()
    {
        ImportArt();
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath)) AssetDatabase.DeleteAsset(ScenePath);
        if (!AssetDatabase.CopyAsset(Level2Path, ScenePath)) throw new InvalidOperationException("Could not copy Level2 as the base for Level3.");
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        var setup = UnityEngine.Object.FindAnyObjectByType<AssignmentScene2D>();
        var setupT = setup.transform;
        var portal = setupT.GetComponentInChildren<ScenePortal2D>(true);
        var checkpoint = setupT.GetComponentInChildren<AssignmentCheckpoint2D>(true);
        foreach (Transform c in setupT.Cast<Transform>().ToArray()) if (c != portal.transform && c != checkpoint.transform) UnityEngine.Object.DestroyImmediate(c.gameObject);
        var hazards = GameObject.Find("Frostworks Hazards"); if (hazards) UnityEngine.Object.DestroyImmediate(hazards);
        int groundLayer = LayerMask.NameToLayer("Ground");

        // ---------------- world layout (units; 16 px = 1)
        var segs = new[] {
            new Seg("01 Lantern path", -31f, -6f, -4f, false),
            new Seg("02 Stone step", -6f, 6f, -2.5f, true),
            new Seg("03 High stone ledge", 6f, 12f, -1f, true),
            new Seg("04 Hollow clearing", 12f, 30f, -4f, false),
            new Seg("05 Mossy stair", 30f, 36f, -2.5f, true),
            new Seg("06 Upper stair", 36f, 42f, -1f, true),
            new Seg("07 Trophy grove", 42f, 55f, .5f, false),
        };
        var world = Group("Autumn Forest", setupT);
        var bg = Group("Background (parallax)", world);
        var ground = Group("Ground", world);
        var props = Group("Props and lanterns", world);
        var enemiesRoot = Group("Skeleton Knights", world);

        // ---------------- background layers (seamless, follow the camera at different rates)
        void Layer(string name, string sprite, float y, int order, float fx, float fy)
        {
            var r = Tiled(name, Art(ArtForest, sprite), new Vector2(12f, y), new Vector2(192f, 18f), bg, "Background", order);
            var p = r.gameObject.AddComponent<ParallaxLayer2D>(); p.followX = fx; p.followY = fy;
        }
        Layer("Sky and misty far trees", "bg_sky_far", .8f, -40, .85f, .7f);
        Layer("Purple forest", "bg_mid_trees", -.6f, -30, .6f, .45f);
        Layer("Great trunks and autumn canopy", "bg_near_canopy", -1.8f, -20, .3f, .2f);

        // ---------------- ground: leaf-litter top, cobbles for raised steps, dark soil below; one solid collider per column
        var top = Art(ArtForest, "tile_ground_top"); var fill = Art(ArtForest, "tile_ground_fill"); var cob = Art(ArtForest, "tile_cobble");
        foreach (var s in segs)
        {
            var g = Group(s.name, ground);
            float w = s.right - s.left, cx = (s.left + s.right) * .5f;
            Tiled("Leaf-litter top", top, new Vector2(cx, s.top - .5f), new Vector2(w, 1f), g, "Ground", 6);
            if (s.cobble)
            {
                float baseTop = -4f, h = s.top - 1f - baseTop;
                if (h > 0) Tiled("Stone blocks", cob, new Vector2(cx, baseTop + h * .5f), new Vector2(w, h), g, "Ground", 4);
                Tiled("Soil", fill, new Vector2(cx, (baseTop + Bottom) * .5f), new Vector2(w, baseTop - Bottom), g, "Ground", 3);
            }
            else Tiled("Soil", fill, new Vector2(cx, (s.top - 1f + Bottom) * .5f), new Vector2(w, s.top - 1f - Bottom), g, "Ground", 3);
            var col = new GameObject("Collider"); col.transform.SetParent(g, false); col.layer = groundLayer;
            var box = col.AddComponent<BoxCollider2D>(); box.offset = new Vector2(cx, (s.top + Bottom) * .5f); box.size = new Vector2(w, s.top - Bottom);
        }
        // invisible walls at both ends
        foreach (var x in new[] { -31.5f, 55.5f })
        {
            var wall = new GameObject(x < 0 ? "West edge" : "East edge"); wall.transform.SetParent(ground, false); wall.layer = groundLayer;
            var b = wall.AddComponent<BoxCollider2D>(); b.offset = new Vector2(x, 2f); b.size = new Vector2(1f, 26f);
        }

        // ---------------- props
        var lanternSp = Art(ArtForest, "prop_lantern_post"); var glowSp = Art(ArtForest, "fx_lantern_glow");
        int li = 0;
        void Lantern(float x, float y)
        {
            var post = Pic("Lantern post", lanternSp, new Vector2(x, y), props, "Background", 10);
            var lampPos = new Vector2(-.375f, 2.5f);
            var glow = Pic("Lantern glow", glowSp, lampPos, post.transform, "Background", 11, 2.2f);
            var lightGo = new GameObject("Lantern light"); lightGo.transform.SetParent(post.transform, false); lightGo.transform.localPosition = lampPos;
            var l = lightGo.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.color = new Color(1f, .7f, .35f);
            l.intensity = .9f; l.pointLightInnerRadius = .3f; l.pointLightOuterRadius = 4.2f; l.falloffIntensity = .6f;
            var f = post.gameObject.AddComponent<LanternFlicker2D>(); f.lamp = l; f.glow = glow; f.baseIntensity = .9f; f.phase = li++ * 1.7f;
        }
        void Prop(string sprite, float x, float y, int order = 9, bool flip = false) => Pic(sprite.Replace("prop_", "").Replace("_", " "), Art(ArtForest, sprite), new Vector2(x, y), props, "Background", order, 1f, flip);
        Lantern(-25f, -4f); Lantern(-12.5f, -4f); Lantern(-1f, -2.5f); Lantern(16f, -4f); Lantern(26.5f, -4f); Lantern(39f, -1f); Lantern(47f, .5f);
        Prop("prop_fence", -21f, -4f); Prop("prop_fence", -18f, -4f); Prop("prop_fence", 20f, -4f); Prop("prop_fence", 54f, .5f);
        Prop("prop_signpost", 3.5f, -2.5f); Prop("prop_signpost", 44f, .5f, 9, true);
        Prop("prop_rock_0", -29f, -4f); Prop("prop_rock_1", -8.2f, -4f); Prop("prop_rock_0", 10.5f, -1f); Prop("prop_rock_1", 28.5f, -4f); Prop("prop_rock_0", 49.3f, .5f);
        foreach (var (x, y) in new[] { (-27f, -4f), (-16f, -4f), (-3f, -2.5f), (8f, -1f), (14f, -4f), (23f, -4f), (33f, -2.5f), (45f, .5f), (52f, .5f) })
            Pic("Leaf pile", Art(ArtForest, (int)x % 2 == 0 ? "prop_leaves_0" : "prop_leaves_1"), new Vector2(x, y), props, "Ground", 8);
        FallingLeaves(world);

        // ---------------- skeletons
        var made = new List<StompEnemy2D>
        {
            Skeleton("Skeleton Knight 1 | Lantern path", false, -15f, -7.5f, -4f, enemiesRoot, false),
            Skeleton("Skeleton Spearman 2 | Stone step", true, -4.5f, 4.5f, -2.5f, enemiesRoot, true),
            Skeleton("Skeleton Knight 3 | Hollow clearing", false, 14.5f, 21.5f, -4f, enemiesRoot, false),
            Skeleton("Skeleton Spearman 4 | Hollow clearing", true, 23f, 29f, -4f, enemiesRoot, true),
            Skeleton("Skeleton Knight 5 | Trophy grove", false, 43.5f, 49f, .5f, enemiesRoot, false),
        };
        var encGo = new GameObject("Five skeleton knights"); encGo.transform.SetParent(setupT, false);
        var encounter = encGo.AddComponent<EnemyEncounter2D>(); encounter.Configure(made.ToArray());

        // ---------------- checkpoint, trophy exit, player start
        checkpoint.name = "Clearing checkpoint"; checkpoint.transform.position = new Vector3(13.5f, -3.2f, 0);
        var cpMarkerSp = AssetDatabase.LoadAllAssetsAtPath(Pixel + "Items/Checkpoints/Checkpoint/Checkpoint (No Flag).png").OfType<Sprite>().FirstOrDefault();
        if (cpMarkerSp)
        {
            var m = Pic("Checkpoint marker", cpMarkerSp, Vector2.zero, checkpoint.transform, "Items", 6);
            float sc = 1.4f / cpMarkerSp.bounds.size.y; m.transform.localScale = Vector3.one * sc;
            m.transform.position = new Vector3(13.5f, -4f - cpMarkerSp.bounds.min.y * sc, 0);
            var cso = new SerializedObject(checkpoint); cso.FindProperty("marker").objectReferenceValue = m; cso.ApplyModifiedPropertiesWithoutUndo();
        }
        portal.name = "Exit | Trophy of the Autumn Forest";
        portal.transform.position = new Vector3(51.5f, 1.7f, 0);
        var area = portal.GetComponent<BoxCollider2D>(); area.size = new Vector2(2f, 2.4f); area.offset = Vector2.zero;
        var trophySp = AssetDatabase.LoadAllAssetsAtPath(Pixel + "Items/Checkpoints/End/End (Idle).png").OfType<Sprite>().First();
        var trophy = Pic("Trophy", trophySp, Vector2.zero, portal.transform, "Items", 8, 2.6f);
        trophy.transform.position = new Vector3(51.5f, .5f - trophySp.bounds.min.y * 2.6f, 0);
        portal.destinationScene = "MainMenu"; portal.destinationLabel = "Claim the trophy"; portal.encounter = encounter; portal.marker = trophy;
        if (portal.prompt) portal.prompt.transform.position = new Vector3(51.5f, 3.4f, 0);

        var player = UnityEngine.Object.FindAnyObjectByType<Player>();
        player.transform.position = new Vector3(-28.5f, -3.0f, 0);
        var spawn = new GameObject("Forest start"); spawn.transform.SetParent(setupT, false); spawn.transform.position = player.transform.position;
        var life = player.GetComponent<PlayerLife2D>();
        var lso = new SerializedObject(life); var rp = lso.FindProperty("respawnPoint"); if (rp != null) { rp.objectReferenceValue = spawn.transform; lso.ApplyModifiedPropertiesWithoutUndo(); }

        // ---------------- HUD enemy counter, scene setup, camera and light
        var count = EnemyCounter(UnityEngine.Object.FindAnyObjectByType<Canvas>());
        setup.encounter = encounter; setup.enemyCount = count; setup.fallLimit = -12f; EditorUtility.SetDirty(setup);
        var cam = Camera.main; var follow = cam.GetComponent<FrostworksCamera>();
        follow.target = player.transform; follow.worldBounds = new Rect(-31f, -8f, 86f, 18f); cam.orthographicSize = 6.5f;
        cam.backgroundColor = new Color(.66f, .74f, .92f); cam.transform.position = new Vector3(-20f, -1f, -10f);
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include))
            if (l.lightType == Light2D.LightType.Global) { l.color = new Color(1f, .95f, .9f); l.intensity = .95f; }

        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        AddToBuild(ScenePath);
        string l2 = LinkLevel2();
        return $"Level3 built: {segs.Length} ground sections, {made.Count} skeletons, trophy exit at x 51.5. {l2}";
    }

    static StompEnemy2D Skeleton(string name, bool spear, float left, float right, float top, Transform parent, bool startRight)
    {
        string kind = spear ? "spear" : "knight";
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.position = new Vector3((left + right) * .5f, top, 0);
        var enemy = go.AddComponent<StompEnemy2D>();
        var box = go.GetComponent<BoxCollider2D>(); box.size = new Vector2(1.1f, 1.95f); box.offset = new Vector2(0f, .975f);
        var sr = Pic("Skeleton sprite", Frames(kind, "walk")[0], Vector2.zero, go.transform, "Enemy", 2);
        enemy.Configure(sr, Frames(kind, "walk"), Frames(kind, "hit"), left + .6f, right - .6f, spear ? 1.15f : .95f, Color.white);
        enemy.startMovingRight = startRight; enemy.terrainMask = 1 << LayerMask.NameToLayer("Ground"); enemy.framesPerSecond = 9f;
        var knight = go.AddComponent<SkeletonKnight2D>();
        knight.attackFrames = Frames(kind, "attack");
        knight.activeFrom = spear ? 3 : 3; knight.activeTo = spear ? 5 : 4;
        knight.attackFramesPerSecond = spear ? 11f : 12f;
        if (spear) { knight.triggerRange = 2.3f; knight.hitCenter = new Vector2(1.55f, 1.05f); knight.hitSize = new Vector2(1.9f, .8f); }
        else { knight.triggerRange = 1.9f; knight.hitCenter = new Vector2(1.15f, 1.2f); knight.hitSize = new Vector2(1.5f, 1.9f); }
        knight.cooldown = spear ? 1.3f : 1.1f;
        return enemy;
    }

    static void FallingLeaves(Transform parent)
    {
        var go = new GameObject("Falling leaves"); go.transform.SetParent(parent, false); go.transform.position = new Vector3(12f, 10.5f, 0);
        var ps = go.AddComponent<ParticleSystem>();
        var main = ps.main; main.loop = true; main.startLifetime = new ParticleSystem.MinMaxCurve(10f, 14f); main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(.28f, .42f); main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = .035f; main.maxParticles = 150; main.simulationSpace = ParticleSystemSimulationSpace.World; main.prewarm = true;
        var em = ps.emission; em.rateOverTime = 7f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(90f, 1f, 1f);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-.7f, .25f); vel.y = new ParticleSystem.MinMaxCurve(-.35f, -.15f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
        var noise = ps.noise; noise.enabled = true; noise.strength = .35f; noise.frequency = .25f;
        var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.mode = ParticleSystemAnimationMode.Sprites;
        tsa.AddSprite(Art(ArtForest, "fx_leaf_0")); tsa.AddSprite(Art(ArtForest, "fx_leaf_1"));
        tsa.frameOverTime = new ParticleSystem.MinMaxCurve(0f, 1f); tsa.startFrame = new ParticleSystem.MinMaxCurve(0f, 2f);
        var r = go.GetComponent<ParticleSystemRenderer>();
        var probe = new GameObject("probe").AddComponent<SpriteRenderer>(); r.sharedMaterial = probe.sharedMaterial; UnityEngine.Object.DestroyImmediate(probe.gameObject);
        r.sortingLayerName = "Background"; r.sortingOrder = 30;
    }

    static TMP_Text EnemyCounter(Canvas canvas)
    {
        var existing = canvas.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(t => t.name == "Enemy progress");
        if (existing) return existing;
        var go = new GameObject("Enemy progress", typeof(RectTransform)); go.transform.SetParent(canvas.transform, false);
        var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-36f, -35f); rt.sizeDelta = new Vector2(420f, 50f);
        var t = go.AddComponent<TextMeshProUGUI>(); t.fontSize = 25; t.alignment = TextAlignmentOptions.TopRight; t.color = Color.white;
        if (TMP_Settings.defaultFontAsset) t.font = TMP_Settings.defaultFontAsset;
        t.text = "Enemies  0 / 0"; t.outlineWidth = .2f; t.outlineColor = new Color32(20, 14, 20, 255);
        return t;
    }

    static void AddToBuild(string path)
    {
        var list = EditorBuildSettings.scenes.ToList();
        if (list.Any(s => s.path == path)) return;
        int i = list.FindIndex(s => s.path == Level2Path);
        list.Insert(i >= 0 ? i + 1 : list.Count, new EditorBuildSettingsScene(path, true));
        EditorBuildSettings.scenes = list.ToArray();
    }

    /// <summary>Level2's trophy now leads to Level3, and only after its ice golems are defeated.</summary>
    static string LinkLevel2()
    {
        var scene = EditorSceneManager.OpenScene(Level2Path, OpenSceneMode.Single);
        var setup = UnityEngine.Object.FindAnyObjectByType<AssignmentScene2D>();
        var portal = UnityEngine.Object.FindAnyObjectByType<ScenePortal2D>(FindObjectsInactive.Include);
        var golems = UnityEngine.Object.FindObjectsByType<StompEnemy2D>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID).OrderBy(e => e.name).ToArray();
        var encT = setup.transform.Find("Four ice golems");
        var encounter = encT ? encT.GetComponent<EnemyEncounter2D>() : null;
        if (!encounter) { var go = new GameObject("Four ice golems"); go.transform.SetParent(setup.transform, false); encounter = go.AddComponent<EnemyEncounter2D>(); }
        encounter.Configure(golems); EditorUtility.SetDirty(encounter);
        portal.destinationScene = "Level3"; portal.destinationLabel = "Enter the Autumn Forest"; portal.encounter = encounter;
        var beacon = UnityEngine.Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Beacon destination marker");
        if (beacon) portal.marker = beacon;
        EditorUtility.SetDirty(portal);
        setup.encounter = encounter; setup.enemyCount = EnemyCounter(UnityEngine.Object.FindAnyObjectByType<Canvas>()); EditorUtility.SetDirty(setup);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
        return $"Level2 exit now leads to Level3 after {golems.Length} ice golems are defeated.";
    }
}
#endif
