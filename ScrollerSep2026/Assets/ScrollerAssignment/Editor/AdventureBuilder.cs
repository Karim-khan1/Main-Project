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
using X = ExplorationBuilder;

/// <summary>
/// The last three stages: Level5 (Shellby's shop), Level6 (the Frozen Caverns) and Level7 (the Castle).
/// Menu: Scroller/Adventure/... Each build is safe to run again.
/// </summary>
public static class AdventureBuilder
{
    const string Art = "Assets/ScrollerAssignment/Adventure/Art";
    const string L2 = "Assets/Scenes/Level2_Frostworks.unity", L4 = "Assets/Scenes/Level4.unity";
    const string L5 = "Assets/Scenes/Level5_Shop.unity", L6 = "Assets/Scenes/Level6_IceCavern.unity", L7 = "Assets/Scenes/Level7_Castle.unity";

    [MenuItem("Scroller/Adventure/Build all three (Shop, Ice Cavern, Castle)")] public static void MenuAll() => Debug.Log(BuildAll());
    [MenuItem("Scroller/Adventure/Build Level5 Shop")] public static void M5() => Debug.Log(BuildShop());
    [MenuItem("Scroller/Adventure/Build Level6 Ice Cavern")] public static void M6() => Debug.Log(BuildIce());
    [MenuItem("Scroller/Adventure/Build Level7 Castle")] public static void M7() => Debug.Log(BuildCastle());
    [MenuItem("Scroller/Adventure/Reset shop upgrades (defense, armour)")] public static void MReset() { PlayerStats.ResetAll(); Debug.Log("Defense and armour reset."); }

    public static string BuildAll()
    {
        string a = BuildShop(), b = BuildIce(), c = BuildCastle();
        Link(L4, "Level5_Shop", "Visit Shellby's shop");
        AddToBuild(new[] { L5, L6, L7 });
        return a + "\n" + b + "\n" + c + "\nLevel4's trophy now leads to the shop.";
    }

    // ================================================================== art + style
    static bool imported;
    static void ImportArt()
    {
        X.ImportArt();
        if (imported) return;
        foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            string f = System.IO.Path.GetFileNameWithoutExtension(path);
            var s = new TextureImporterSettings(); ti.ReadTextureSettings(s);
            s.textureType = TextureImporterType.Sprite; s.spriteMode = (int)SpriteImportMode.Single; s.spritePixelsPerUnit = 16;
            s.filterMode = FilterMode.Point; s.spriteMeshType = SpriteMeshType.FullRect; s.mipmapEnabled = false; s.alphaIsTransparency = true;
            bool repeat = f.StartsWith("ice_rock") || f.StartsWith("ice_snow_top") || f.StartsWith("ice_slick") || f.StartsWith("ice_ceiling") || f.StartsWith("ice_bg") || f == "ice_sky" || f == "ice_mountains" || f == "ice_spikes"
                || f.StartsWith("castle_brick") || f.StartsWith("castle_wall_bg") || f == "castle_floor_top" || f == "castle_battlement" || f == "castle_rafter" || f == "castle_sky" || f == "castle_far" || f == "castle_near" || f == "castle_fog"
                || f.StartsWith("shop_wall") || f.StartsWith("shop_floor") || f == "shop_rug" || f == "minecart_rail";
            s.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            bool bottom = f.StartsWith("knight_") || f.StartsWith("mummy_") || f.StartsWith("npc_tortoise_") && !f.EndsWith("portrait") || f.StartsWith("door_") || f.StartsWith("shop_counter") || f.StartsWith("shop_shelf")
                || f == "castle_bookshelf" || f == "castle_barrel" || f == "castle_crate" || f == "castle_candelabra" || f == "castle_throne" || f.StartsWith("trap_maiden") || f.StartsWith("fire_spike") || f.StartsWith("ice_crystal") || f == "shop_window" || f == "castle_window";
            bool top = f == "trap_blade" || f == "castle_chandelier" || f == "shop_lantern" || f == "castle_banner" || f == "shop_sign";
            s.spriteAlignment = (int)(bottom ? SpriteAlignment.BottomCenter : top ? SpriteAlignment.TopCenter : SpriteAlignment.Center);
            ti.SetTextureSettings(s); ti.textureCompression = TextureImporterCompression.Uncompressed; ti.SaveAndReimport();
        }
        imported = true;
    }
    static Sprite A(string n) { var sp = AssetDatabase.LoadAssetAtPath<Sprite>($"{Art}/{n}.png"); if (!sp) throw new InvalidOperationException("Missing sprite " + n); return sp; }
    static Sprite[] ASeq(string prefix, int n) => Enumerable.Range(0, n).Select(i => A(prefix + i)).ToArray();

    sealed class Style { public string fill, top, ceil; public Color tint = Color.white; public float topH = 1f; }
    static readonly Style Snow = new Style { fill = "ice_rock", top = "ice_snow_top", ceil = "ice_ceiling" };
    static readonly Style Ice = new Style { fill = "ice_rock", top = "ice_slick", ceil = "ice_ceiling" };
    static readonly Style Stone = new Style { fill = "castle_brick", top = "castle_floor_top", ceil = "castle_brick" };
    static readonly Style Wood = new Style { fill = "shop_floor_fill", top = "shop_floor_top", ceil = "shop_floor_fill" };

    static int G => LayerMask.NameToLayer("Ground");
    static Transform Grp(string n, Transform p) => X.Group(n, p);
    static SpriteRenderer Pic(string n, Sprite s, Vector2 pos, Transform p, string layer, int order, float scale = 1f, bool flip = false, Color? tint = null) => X.Pic(n, s, pos, p, layer, order, scale, flip, tint);
    static SpriteRenderer Tile(string n, Sprite s, Rect r, Transform p, string layer, int order, Color? tint = null) => X.Tiled(n, s, r, p, layer, order, tint);

    /// <summary>A solid block drawn with a style: fill, a top strip, and optionally the ceiling edge underneath.</summary>
    static BoxCollider2D Block(string n, Rect r, Transform p, Style st, bool top = true, bool ceilEdge = false, float traction = 1f, float speed = 1f)
    {
        var g = Grp(n, p);
        Tile("Fill", A(st.fill), r, g, "Ground", 4, st.tint);
        if (top) Tile("Top", A(st.top), new Rect(r.xMin, r.yMax - .75f, r.width, 1f), g, "Ground", 6, st.tint);
        if (ceilEdge) { var ce = Tile("Ceiling edge", A(st.ceil == "castle_brick" ? "castle_floor_top" : st.ceil), new Rect(r.xMin, r.yMin - .5f, r.width, 1f), g, "Ground", 6, st.tint); if (st.ceil == "castle_brick") ce.flipY = true; }
        var col = X.Solid("Collider", r, g);
        if (traction < .99f || Mathf.Abs(speed - 1f) > .01f) { var t = col.gameObject.AddComponent<SurfaceTraction2D>(); t.traction = traction; t.speedMultiplier = speed; }
        return col;
    }
    static void Light(Vector2 pos, Transform p, Color c, float radius, float intensity = 1f)
    {
        var go = new GameObject("Light"); go.transform.SetParent(p, false); go.transform.position = pos;
        var l = go.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.color = c; l.intensity = intensity; l.pointLightOuterRadius = radius; l.pointLightInnerRadius = radius * .1f;
    }
    static Area2D Area(string title, Rect bounds, bool outdoors, Transform p)
    {
        var go = new GameObject("Area | " + title); go.transform.SetParent(p, false);
        var a = go.AddComponent<Area2D>(); a.title = title; a.bounds = bounds; a.outdoors = outdoors; a.showWhenInside = new GameObject[0]; return a;
    }
    static AreaDoor2D Door(string n, Vector2 feet, Transform p, string label, bool locked = false, string keyId = null)
    {
        var d = X.Interact<AreaDoor2D>(n, feet, new Vector2(1.8f, 2.8f), p); d.label = label; d.keyId = keyId;
        d.closedSprite = A(locked ? "door_locked" : "door_closed"); d.openSprite = A("door_open");
        d.doorSprite = Pic("Door", d.closedSprite, feet, d.transform, "Background", 12);
        Light(feet + new Vector2(0, 3.6f), d.transform, new Color(1f, .7f, .4f), 3.5f, .6f);
        return d;
    }
    static void Pair(AreaDoor2D a, AreaDoor2D b) { a.target = b; b.target = a; }

    // ---------------- scene base (copied from Level4: player, camera, HUD, setup)
    static (Scene scene, AssignmentScene2D setup, ScenePortal2D portal, AssignmentCheckpoint2D cp, Transform world) Base(string path, string worldName)
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play mode first.");
        ImportArt();
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path)) AssetDatabase.DeleteAsset(path);
        if (!AssetDatabase.CopyAsset(L4, path)) throw new InvalidOperationException("Could not copy Level4 for " + path);
        var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        X.madeCoins.Clear();
        var setup = UnityEngine.Object.FindAnyObjectByType<AssignmentScene2D>(); var t = setup.transform;
        var portal = t.GetComponentInChildren<ScenePortal2D>(true); var cp = t.GetComponentInChildren<AssignmentCheckpoint2D>(true);
        foreach (Transform c in t.Cast<Transform>().ToArray()) if (c != portal.transform && c != cp.transform) UnityEngine.Object.DestroyImmediate(c.gameObject);
        foreach (Transform c in portal.transform.Cast<Transform>().ToArray()) if (c.GetComponent<SpriteRenderer>()) UnityEngine.Object.DestroyImmediate(c.gameObject);
        // old area banner from a previous build of another stage
        var canvas = UnityEngine.Object.FindAnyObjectByType<Canvas>();
        foreach (var tx in canvas.GetComponentsInChildren<TMP_Text>(true).Where(x => x.name == "Area banner").ToArray()) UnityEngine.Object.DestroyImmediate(tx.gameObject);
        setup.encounter = null; EditorUtility.SetDirty(setup);
        var world = Grp(worldName, t);
        return (scene, setup, portal, cp, world);
    }
    static void PlacePlayer(Vector2 at, Transform setupT)
    {
        var player = UnityEngine.Object.FindAnyObjectByType<Player>(); player.transform.position = at;
        var spawn = new GameObject("Stage start"); spawn.transform.SetParent(setupT, false); spawn.transform.position = at;
        var so = new SerializedObject(player.GetComponent<PlayerLife2D>()); var rp = so.FindProperty("respawnPoint"); if (rp != null) { rp.objectReferenceValue = spawn.transform; so.ApplyModifiedPropertiesWithoutUndo(); }
        var follow = Camera.main.GetComponent<FrostworksCamera>(); follow.target = player.transform;
        Camera.main.transform.position = new Vector3(at.x, at.y, -10f);
    }
    static void Checkpoint(AssignmentCheckpoint2D cp, Vector2 feet)
    {
        cp.name = "Checkpoint"; cp.transform.position = feet + new Vector2(0, .8f);
        foreach (Transform c in cp.transform.Cast<Transform>().ToArray()) if (c.GetComponent<SpriteRenderer>()) UnityEngine.Object.DestroyImmediate(c.gameObject);
        var sp = AssetDatabase.LoadAllAssetsAtPath("Assets/Imported Assets/Pixel Adventure/Items/Checkpoints/Checkpoint/Checkpoint (No Flag).png").OfType<Sprite>().FirstOrDefault();
        if (!sp) return;
        float sc = 1.4f / sp.bounds.size.y; var m = Pic("Checkpoint marker", sp, Vector2.zero, cp.transform, "Items", 6, sc); m.transform.position = new Vector3(feet.x, feet.y - sp.bounds.min.y * sc, 0);
        var so = new SerializedObject(cp); so.FindProperty("marker").objectReferenceValue = m; so.ApplyModifiedPropertiesWithoutUndo();
    }
    static AssignmentCheckpoint2D ExtraCheckpoint(AssignmentCheckpoint2D template, Vector2 feet, Transform p)
    {
        var c = UnityEngine.Object.Instantiate(template, p); c.name = "Checkpoint"; Checkpoint(c, feet);
        var spawn = new GameObject("Spawn"); spawn.transform.SetParent(c.transform, false); spawn.transform.position = feet + new Vector2(0, 1f); c.spawn = spawn.transform; return c;
    }
    static void Exit(ScenePortal2D portal, Vector2 feet, string dest, string label, Sprite sprite, float scale = 1f)
    {
        portal.name = "Exit | " + label; portal.transform.position = feet + new Vector2(0, 1.2f);
        var box = portal.GetComponent<BoxCollider2D>(); box.size = new Vector2(2f, 2.6f); box.offset = Vector2.zero;
        var m = Pic("Exit sprite", sprite, Vector2.zero, portal.transform, "Items", 8, scale); m.transform.position = new Vector3(feet.x, feet.y - sprite.bounds.min.y * scale, 0);
        portal.destinationScene = dest; portal.destinationLabel = label; portal.encounter = null; portal.marker = m;
        if (portal.prompt) portal.prompt.transform.position = new Vector3(feet.x, feet.y + 3.4f, 0);
        EditorUtility.SetDirty(portal);
    }
    static void Director(Transform setupT, GameObject sky)
    {
        var go = new GameObject("Area director"); go.transform.SetParent(setupT, false);
        var d = go.AddComponent<AreaDirector>(); d.skyRoot = sky; d.banner = X.CanvasText("Area banner", new Vector2(.5f, 1f), new Vector2(0, -170), 44);
    }
    static GameObject Sky(Transform world, (string sprite, float parallax, float yOff, float follow, float scale, int order, Color tint)[] layers)
    {
        var root = Grp("Sky (shown outdoors)", world);
        foreach (var l in layers)
        {
            var sp = A(l.sprite); float tw = sp.bounds.size.x * l.scale;
            var r = Tile(l.sprite, sp, new Rect(0, 0, tw * 4f, sp.bounds.size.y * l.scale), root, "Background", l.order, l.tint);
            r.transform.localScale = Vector3.one; r.size = new Vector2(tw * 4f / l.scale, sp.bounds.size.y); r.transform.localScale = Vector3.one * l.scale;
            var sl = r.gameObject.AddComponent<SkyLayer2D>(); sl.parallax = l.parallax; sl.tileWidth = tw; sl.yOffset = l.yOff; sl.followY = l.follow;
        }
        return root.gameObject;
    }
    static void Global(Color c, float intensity)
    {
        foreach (var l in UnityEngine.Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include)) if (l.lightType == Light2D.LightType.Global) { l.color = c; l.intensity = intensity; }
    }
    static void Save(Scene s) { EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s); }
    static void AddToBuild(string[] paths)
    {
        var list = EditorBuildSettings.scenes.ToList();
        foreach (var p in paths) if (!list.Any(s => s.path == p)) list.Add(new EditorBuildSettingsScene(p, true));
        EditorBuildSettings.scenes = list.ToArray();
    }
    static void Link(string scenePath, string dest, string label)
    {
        var s = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
        var portal = UnityEngine.Object.FindAnyObjectByType<ScenePortal2D>(FindObjectsInactive.Include);
        portal.destinationScene = dest; portal.destinationLabel = label; EditorUtility.SetDirty(portal); Save(s);
    }

    // ================================================================== traps, enemies
    static Snowball2D snowTemplate;
    static void Snowballs(Vector2 at, float dir, float interval, float first, Transform p, float scale = 1.2f)
    {
        if (!snowTemplate)
        {
            var go = new GameObject("Snowball (template)"); go.transform.SetParent(p, false); go.transform.position = new Vector3(0, -500, 0);
            var rb = go.AddComponent<Rigidbody2D>(); rb.mass = 25f; rb.gravityScale = 3f; rb.freezeRotation = true; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            var cc = go.AddComponent<CircleCollider2D>(); cc.radius = .9f;
            var mat = new PhysicsMaterial2D("Snowball") { friction = 0f, bounciness = 0f }; cc.sharedMaterial = mat;
            var sb = go.AddComponent<Snowball2D>(); sb.visual = Pic("Ball", A("ice_snowball"), go.transform.position, go.transform, "Traps", 6); sb.damage = 1; sb.knock = 11f; sb.speed = 6.5f;
            go.SetActive(false); snowTemplate = sb;
        }
        var sp = new GameObject("Snowball spawner"); sp.transform.SetParent(p, false); sp.transform.position = at;
        var s = sp.AddComponent<SnowballSpawner2D>(); s.prefab = snowTemplate; s.direction = dir; s.interval = interval; s.firstDelay = first; s.scale = scale;
    }
    static void TrapDoor(float x, float y, Transform p, Style st)
    {
        var go = new GameObject("Trap door (looks like floor)"); go.transform.SetParent(p, false); go.transform.position = new Vector2(x, y); go.layer = G;
        var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(2f, .5f); box.offset = new Vector2(0, -.25f);
        var td = go.AddComponent<TrapDoor2D>();
        var leaf = st == Stone ? A("castle_rafter") : A("ice_trapleaf");
        Transform Hinge(string n, float hx, float child)
        {
            var h = new GameObject(n); h.transform.SetParent(go.transform, false); h.transform.localPosition = new Vector3(hx, -.2f, 0);
            var s = Pic("Leaf", leaf, Vector2.zero, h.transform, "Ground", 7); s.transform.localPosition = new Vector3(child, 0, 0);
            if (st == Stone) s.transform.localScale = new Vector3(.5f, 1f, 1f);
            var top = Pic("Top", A(st.top), Vector2.zero, h.transform, "Ground", 8); top.drawMode = SpriteDrawMode.Tiled; top.size = new Vector2(1f, .5f); top.transform.localPosition = new Vector3(child, .1f, 0); top.color = st.tint;
            return h.transform;
        }
        td.leftLeaf = Hinge("Left leaf", -1f, .5f); td.rightLeaf = Hinge("Right leaf", 1f, -.5f);
    }
    static void FireTrap(Vector2 plateAt, float[] spikeXs, float floorY, Transform p, bool hiddenPlate = true, float auto = 0f)
    {
        var spikes = new List<FireSpikes2D>();
        foreach (var x in spikeXs)
        {
            var go = new GameObject("Fire spikes"); go.transform.SetParent(p, false); go.transform.position = new Vector2(x, floorY);
            var box = go.AddComponent<BoxCollider2D>(); box.size = new Vector2(1f, 1.6f); box.offset = new Vector2(0, .8f);
            var f = go.AddComponent<FireSpikes2D>(); f.frames = ASeq("fire_spike_", 4); f.damage = 2; f.autoInterval = auto;
            f.visual = Pic("Flames", f.frames[0], new Vector2(x, floorY - .2f), go.transform, "Ground", 2); f.visual.enabled = false;
            var lg = new GameObject("Glow"); lg.transform.SetParent(go.transform, false); lg.transform.position = new Vector2(x, floorY + 1f);
            var l = lg.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.color = new Color(1f, .5f, .2f); l.intensity = 0f; l.pointLightOuterRadius = 3.5f; f.glow = l;
            spikes.Add(f);
        }
        if (!hiddenPlate) return;
        var pg = new GameObject("Hidden pressure plate"); pg.transform.SetParent(p, false); pg.transform.position = plateAt;
        var pb = pg.AddComponent<BoxCollider2D>(); pb.size = new Vector2(1f, .5f); pb.offset = new Vector2(0, .2f);
        var hp = pg.AddComponent<HiddenPressurePlate2D>(); hp.spikes = spikes.ToArray(); hp.plate = Pic("Plate", A("pressure_plate"), plateAt + new Vector2(0, .1f), pg.transform, "Ground", 9);
    }
    static void SpikeFloor(Rect r, Transform p, Sprite sprite)
    {
        var go = new GameObject("Spike floor"); go.transform.SetParent(p, false); go.transform.position = r.center;
        var b = go.AddComponent<BoxCollider2D>(); b.isTrigger = true; b.size = r.size;
        var s = go.AddComponent<SpikeHazard2D>(); s.damage = 1; s.returnToSafeGround = true;
        var v = Tile("Spikes", sprite, r, go.transform, "Traps", 3);
    }
    static void Kill(Rect r, Transform p) { var go = new GameObject("Abyss (instant death)"); go.transform.SetParent(p, false); go.transform.position = r.center; var b = go.AddComponent<BoxCollider2D>(); b.size = r.size; go.AddComponent<KillZone2D>(); }

    static StompEnemy2D Enemy(string n, Sprite[] walk, Sprite[] hit, float left, float right, float top, Transform p, float speed, Color tint, Vector2 box, float scale = 1f)
    {
        var go = new GameObject(n); go.transform.SetParent(p, false); go.transform.position = new Vector3((left + right) * .5f, top, 0);
        var e = go.AddComponent<StompEnemy2D>();
        var b = go.GetComponent<BoxCollider2D>(); b.size = box; b.offset = new Vector2(0, box.y * .5f);
        var sr = Pic("Sprite", walk[0], new Vector2((left + right) * .5f, top), go.transform, "Enemy", 2, scale);
        e.Configure(sr, walk, hit, left + .6f, right - .6f, speed, tint); e.terrainMask = 1 << G; e.framesPerSecond = 9f; e.startMovingRight = (Mathf.RoundToInt(left) & 1) == 0;
        return e;
    }
    static StompEnemy2D Knight(string n, float left, float right, float top, Transform p)
    {
        var e = Enemy(n, ASeq("knight_walk_", 6), ASeq("knight_hit_", 2), left, right, top, p, 1.05f, Color.white, new Vector2(1.1f, 2.3f));
        e.hitsNeeded = 3; e.contactDamage = 2;
        var k = e.gameObject.AddComponent<SkeletonKnight2D>(); k.attackFrames = ASeq("knight_attack_", 6); k.activeFrom = 3; k.activeTo = 4; k.attackFramesPerSecond = 11f;
        k.damage = 3; k.triggerRange = 2.1f; k.hitCenter = new Vector2(1.3f, 1.2f); k.hitSize = new Vector2(1.8f, 2f); k.cooldown = 1.2f;
        return e;
    }
    static StompEnemy2D Mummy(string n, float left, float right, float top, Transform p)
    {
        var e = Enemy(n, ASeq("mummy_walk_", 6), ASeq("mummy_hit_", 2), left, right, top, p, .65f, Color.white, new Vector2(1f, 2.2f));
        e.hitsNeeded = 2; e.contactDamage = 2; e.framesPerSecond = 6f;
        var k = e.gameObject.AddComponent<SkeletonKnight2D>(); k.attackFrames = ASeq("mummy_attack_", 5); k.activeFrom = 3; k.activeTo = 4; k.attackFramesPerSecond = 9f;
        k.damage = 2; k.triggerRange = 1.8f; k.hitCenter = new Vector2(1.1f, 1.4f); k.hitSize = new Vector2(1.4f, 1f); k.cooldown = 1.5f;
        return e;
    }
    static (Sprite[] walk, Sprite[] hit, Vector3 scale, Vector3 offset, Vector2 box, Vector2 boxOff, Sprite icicle, Vector2 icicleBox, Vector3 icicleScale) golem;
    static void GrabGolem()
    {
        var s = EditorSceneManager.OpenScene(L2, OpenSceneMode.Single);
        var e = UnityEngine.Object.FindObjectsByType<StompEnemy2D>(FindObjectsInactive.Include).First(x => x.name.Contains("golem"));
        var b = e.GetComponent<BoxCollider2D>();
        var ic = UnityEngine.Object.FindAnyObjectByType<FallingIcicle2D>(FindObjectsInactive.Include);
        golem = (e.moveFrames, e.hitFrames, e.visual.transform.localScale, e.visual.transform.localPosition, b.size, b.offset,
            ic ? ic.visual.sprite : null, ic ? ic.GetComponent<BoxCollider2D>().size : Vector2.one, ic ? ic.visual.transform.localScale : Vector3.one);
    }
    static StompEnemy2D Golem(string n, float left, float right, float top, Transform p)
    {
        var go = new GameObject(n); go.transform.SetParent(p, false); go.transform.position = new Vector3((left + right) * .5f, top, 0);
        var e = go.AddComponent<StompEnemy2D>(); var b = go.GetComponent<BoxCollider2D>(); b.size = golem.box; b.offset = golem.boxOff;
        var sr = Pic("Sprite", golem.walk[0], Vector2.zero, go.transform, "Enemy", 2); sr.transform.localPosition = golem.offset; sr.transform.localScale = golem.scale;
        e.Configure(sr, golem.walk, golem.hit, left + .6f, right - .6f, 1f, new Color(.85f, .95f, 1f)); e.terrainMask = 1 << G;
        return e;
    }
    static void Icicle(Vector2 ceilingAt, Transform p, float first)
    {
        if (!golem.icicle) return;
        var go = new GameObject("Falling icicle"); go.transform.SetParent(p, false); go.transform.position = ceilingAt;
        var b = go.AddComponent<BoxCollider2D>(); b.size = golem.icicleBox; b.isTrigger = true; go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var f = go.AddComponent<FallingIcicle2D>(); f.visual = Pic("Icicle", golem.icicle, ceilingAt, go.transform, "Traps", 4); f.visual.transform.localScale = golem.icicleScale; f.firstDelay = first;
    }

    // ================================================================== LEVEL 5: SHOP
    public static string BuildShop()
    {
        var (scene, setup, portal, cp, world) = Base(L5, "Shellby's Shop");
        UnityEngine.Object.DestroyImmediate(cp.gameObject);
        var warm = new Color(1f, .78f, .5f);
        Tile("Back wall", A("shop_wall"), Rect.MinMaxRect(-15f, -4f, 15f, 8f), world, "Background", -20, new Color(.9f, .82f, .75f));
        Block("Floor", Rect.MinMaxRect(-16f, -8f, 16f, -4f), world, Wood);
        Block("Ceiling beam", Rect.MinMaxRect(-16f, 7.4f, 16f, 9f), world, Wood, false);
        Block("West wall", Rect.MinMaxRect(-17f, -8f, -15f, 9f), world, Wood, false); Block("East wall", Rect.MinMaxRect(15f, -8f, 17f, 9f), world, Wood, false);
        foreach (var x in new[] { -9.5f, 9.5f }) Pic("Window", A("shop_window"), new Vector2(x, -.8f), world, "Background", -10, 1.2f);
        Pic("Shelf", A("shop_shelf"), new Vector2(-3.4f, -4f), world, "Background", -8, 1.1f); Pic("Shelf", A("shop_shelf"), new Vector2(3.4f, -4f), world, "Background", -8, 1.1f);
        Pic("Sign", A("shop_sign"), new Vector2(0f, 6.6f), world, "Background", -6, 1.4f);
        Tile("Rug", A("shop_rug"), new Rect(-6f, -4.3f, 12f, .4f), world, "Ground", 8);
        foreach (var (x, s) in new[] { (-13.4f, "castle_barrel"), (-12.2f, "castle_crate"), (12.6f, "castle_barrel"), (13.6f, "castle_barrel") }) Pic("Prop", A(s), new Vector2(x, -4f), world, "Background", 5);
        foreach (var x in new[] { -7f, 0f, 7f }) { Pic("Lantern", A("shop_lantern"), new Vector2(x, 7.4f), world, "Background", 6); Light(new Vector2(x, 6.2f), world, warm, 7f, 1.1f); }
        // Shellby behind the counter
        var npc = X.Interact<ShopKeeper2D>("Shellby the tortoise (shopkeeper)", new Vector2(0f, -4f), new Vector2(5f, 3f), world);
        npc.body = Pic("Shellby", A("npc_tortoise_0"), new Vector2(0f, -2.3f), npc.transform, "Enemy", 0, 1.35f);
        npc.idleFrames = ASeq("npc_tortoise_", 4); npc.portrait = A("npc_tortoise_portrait");
        Pic("Counter", A("shop_counter"), new Vector2(0f, -4f), world, "Enemy", 3, 1.3f);
        npc.greeting = new[] {
            "Well, croak my shell! A traveller! Come in, come in, out of that cave chill.",
            "Name's Shellby. I've kept this little shop since before those skeletons got uppity.",
            "I watched you hop out of the Spider Cavern. Not many frogs make it that far - you've got real pluck, friend!",
            "North of here lie the Frozen Caverns, and past them the old Castle. They say the way home is through its throne room.",
            "The knights up there hit hard. A bit of defense, or a few armour plates, would do you a world of good.",
            "Spend your coins wisely. Slow and steady wins the race... but a good frog jump never hurts!" };
        npc.returning = new[] { "Back again, little hero? Let's get you kitted out.", "Mind the ice up north - it'll slide you right into trouble if you're not careful." };
        // the door you came in by, and the way on
        Pic("Entrance door", A("door_closed"), new Vector2(-12.8f, -4f), world, "Background", 4);
        Exit(portal, new Vector2(12.6f, -4f), "Level6_IceCavern", "Head out to the Frozen Caverns", A("door_open"));
        Light(new Vector2(12.6f, -1f), world, new Color(.6f, .8f, 1f), 3f, .7f);
        PlacePlayer(new Vector2(-11f, -3f), setup.transform);
        var follow = Camera.main.GetComponent<FrostworksCamera>(); follow.worldBounds = Rect.MinMaxRect(-15f, -6f, 15f, 8.5f);
        Camera.main.backgroundColor = new Color(.12f, .08f, .06f);
        Global(new Color(1f, .9f, .8f), .75f);
        setup.fallLimit = -30f; Save(scene);
        return "Level5 Shop: Shellby the tortoise (dialogue + shop: defense, armour, level up, stew, polish), exit door to the Ice Cavern.";
    }

    // ================================================================== LEVEL 6: ICE CAVERN
    public static string BuildIce()
    {
        GrabGolem();
        var (scene, setup, portal, cp, world) = Base(L6, "Frozen Caverns");
        snowTemplate = null;
        var t = setup.transform; var areas = Grp("Areas", world); var ex = Grp("Exploration", world); var en = Grp("Enemies", world); var traps = Grp("Traps", world);
        var made = new List<StompEnemy2D>();
        var blueSlime = new Color(.6f, .85f, 1f);
        var sky = Sky(world, new[] { ("ice_sky", .02f, 2f, 1f, 2f, -60, Color.white), ("ice_mountains", .15f, -1.5f, .9f, 1.5f, -55, Color.white) });

        // ---- A: Frozen Gate (outdoors) x -32..30
        Area("The Frozen Gate", Rect.MinMaxRect(-32f, -10f, 30f, 14f), true, areas);
        Block("Snow ridge", Rect.MinMaxRect(-34f, -14f, -10f, -4f), world, Snow, traction: .55f, speed: .9f);
        Block("Snowball alley", Rect.MinMaxRect(-10f, -14f, 12f, -6f), world, Snow, traction: .55f, speed: .9f);
        Block("Ledge", Rect.MinMaxRect(-4f, -2.6f, 0f, -1.8f), world, Snow);
        Block("Cave mouth step", Rect.MinMaxRect(12f, -14f, 30f, -2f), world, Snow);
        Block("West cliff", Rect.MinMaxRect(-35f, -14f, -32f, 16f), world, Snow, false);
        Block("Cave mouth roof", Rect.MinMaxRect(24f, 6f, 30f, 16f), world, Snow, false, true);
        Snowballs(new Vector2(11f, -4.5f), -1f, 4f, 1.5f, traps);
        made.Add(X.Slime("Ice slime 1", -24f, -13f, -4f, en, true)); made.Add(X.Slime("Ice slime 2", 14f, 23f, -2f, en, false));
        foreach (var e in made) { e.tint = blueSlime; e.visual.color = blueSlime; }
        X.Arc(new Vector2(-8f, -4.2f), new Vector2(-5f, -4.2f), 1.6f, 4, ex); X.Line(new Vector2(-3.5f, -1f), new Vector2(-.5f, -1f), 3, ex); X.Arc(new Vector2(4f, -4.4f), new Vector2(8f, -4.4f), 1.8f, 4, ex);
        foreach (var (x, y, s) in new[] { (-28f, -4f, "ice_crystal"), (-16f, -4f, "ice_crystal_big"), (18f, -2f, "ice_crystal"), (26f, -2f, "ice_crystal_big") }) { Pic("Crystal", A(s), new Vector2(x, y), world, "Background", 9); Light(new Vector2(x, y + 1.5f), world, new Color(.5f, .85f, 1f), 4f, .7f); }
        Pic("Warning sign", X.S("prop_sign_skull"), new Vector2(-11.5f, -4f), world, "Background", 10);

        // ---- B: Glacier Hall (cave) x 30..112: slick ice into spikes, icicles, the trap-door bridge
        Area("Glacier Hall", Rect.MinMaxRect(30f, -14f, 112f, 10f), false, areas);
        Tile("Cave wall", A("ice_bg_cave"), Rect.MinMaxRect(30f, -16f, 112f, 12f), world, "Background", -30);
        Block("Hall ceiling", Rect.MinMaxRect(28f, 8f, 114f, 14f), world, Snow, false, true);
        Block("Slick ice run", Rect.MinMaxRect(30f, -14f, 50f, -2f), world, Ice, traction: .06f, speed: 1.05f);
        Block("Spike pit floor", Rect.MinMaxRect(50f, -14f, 55f, -6f), world, Snow, false); SpikeFloor(Rect.MinMaxRect(50f, -6f, 55f, -5.4f), traps, A("ice_spikes"));
        Block("Icicle gallery", Rect.MinMaxRect(55f, -14f, 70f, -2f), world, Snow, traction: .55f);
        foreach (var (x, f) in new[] { (58f, .5f), (61.5f, 2f), (65f, 1f), (68f, 3f) }) Icicle(new Vector2(x, 7.6f), traps, f);
        made.Add(Golem("Ice golem 1 | Icicle gallery", 56f, 69f, -2f, en));
        // trap-door bridge over the abyss (the doors look like the floor)
        foreach (var (l, r) in new[] { (70f, 73f), (75f, 79f), (81f, 85f), (87f, 98f) }) Block("Bridge pillar", Rect.MinMaxRect(l, -16f, r, -2f), world, Snow, traction: .55f);
        foreach (var x in new[] { 74f, 80f, 86f }) TrapDoor(x, -2f, traps, Snow);
        Kill(Rect.MinMaxRect(70f, -16f, 98f, -13f), traps);
        Tile("Abyss dark", A("ice_bg_cave"), Rect.MinMaxRect(70f, -16f, 98f, -4f), world, "Background", -29, new Color(.3f, .3f, .4f));
        Block("Hall end", Rect.MinMaxRect(98f, -14f, 112f, -2f), world, Snow);
        Block("Hall east wall", Rect.MinMaxRect(112f, -14f, 114f, 14f), world, Snow, false);
        X.Line(new Vector2(32f, -1f), new Vector2(46f, -1f), 6, ex); X.Arc(new Vector2(49f, -1f), new Vector2(56f, -1f), 2.4f, 5, ex); X.Line(new Vector2(75.5f, -1f), new Vector2(78.5f, -1f), 3, ex);
        var dB = Door("Door | down to the Crystal Depths", new Vector2(108f, -2f), ex, "Climb down to the Crystal Depths");
        var cp2 = ExtraCheckpoint(cp, new Vector2(100f, -2f), t);
        X.Potion(new Vector2(103.5f, -2f), ex);
        foreach (var x in new[] { 40f, 62f, 90f, 104f }) { Pic("Crystal", A("ice_crystal"), new Vector2(x, -2f), world, "Background", 9); Light(new Vector2(x, -.5f), world, new Color(.5f, .85f, 1f), 4f, .7f); }

        // ---- C: Crystal Depths (deep cave, through the door) x 200..292, y -44..-20
        Area("Crystal Depths", Rect.MinMaxRect(200f, -46f, 292f, -22f), false, areas);
        Tile("Depths wall", A("ice_bg_cave"), Rect.MinMaxRect(200f, -48f, 292f, -20f), world, "Background", -30, new Color(.75f, .8f, 1f));
        Block("Depths floor", Rect.MinMaxRect(198f, -50f, 294f, -38f), world, Snow, traction: .55f);
        Block("Depths roof", Rect.MinMaxRect(198f, -24f, 294f, -18f), world, Snow, false, true);
        Block("Depths west", Rect.MinMaxRect(196f, -50f, 200f, -18f), world, Snow, false); Block("Depths east", Rect.MinMaxRect(292f, -50f, 296f, -18f), world, Snow, false);
        var dC1 = Door("Door | back up to Glacier Hall", new Vector2(203f, -38f), ex, "Climb back up to Glacier Hall");
        Pair(dB, dC1);
        FireTrap(new Vector2(215f, -38f), new[] { 216f, 217f, 218f }, -38f, traps);
        FireTrap(new Vector2(240f, -38f), new[] { 237f, 238f, 241f, 242f }, -38f, traps);
        FireTrap(new Vector2(263f, -38f), new[] { 264f, 265f, 266f, 267f }, -38f, traps);
        FireTrap(Vector2.zero, new[] { 228f, 252f }, -38f, traps, false, 3.2f);
        made.Add(Golem("Ice golem 2 | Crystal Depths", 221f, 234f, -38f, en)); made.Add(Golem("Ice golem 3 | Crystal Depths", 244f, 258f, -38f, en));
        var sp = X.Spider("Frost spider | Crystal Depths", 270f, 280f, -38f, en, 6f); sp.tint = new Color(.7f, .85f, 1f); made.Add(sp);
        // ledges up to the bonus door
        Block("Crystal ledge 1", Rect.MinMaxRect(206f, -35.2f, 209f, -34.4f), world, Ice, traction: .1f); Block("Crystal ledge 2", Rect.MinMaxRect(210f, -32.2f, 214f, -31.4f), world, Ice, traction: .1f);
        var room = X.BonusRoom("L6_frost_vault", "Frost Vault bonus", new Vector2(400f, -60f), 0, ex, new Color(.75f, .85f, 1f), 21f);
        X.BonusEntrance(new Vector2(212.5f, -31.4f), room, ex);
        foreach (var x in new[] { 222f, 233f, 248f, 258f, 276f, 286f }) { Pic("Crystal", A(x % 2 == 0 ? "ice_crystal_big" : "ice_crystal"), new Vector2(x, -38f), world, "Background", 9); Light(new Vector2(x, -36f), world, new Color(.45f, .8f, 1f), 5f, .9f); }
        X.Line(new Vector2(222f, -36.8f), new Vector2(232f, -36.8f), 6, ex); X.Line(new Vector2(246f, -36.8f), new Vector2(256f, -36.8f), 6, ex);
        X.Potion(new Vector2(283f, -38f), ex);
        var dC2 = Door("Door | up to the Frozen Falls", new Vector2(289f, -38f), ex, "Climb up to the Frozen Falls");

        // ---- D: Frozen Falls (outdoors again) x 120..196
        Area("The Frozen Falls", Rect.MinMaxRect(120f, -12f, 200f, 14f), true, areas);
        Block("Falls start", Rect.MinMaxRect(118f, -16f, 136f, -4f), world, Snow, traction: .55f, speed: .9f);
        var dD = Door("Door | down to the Crystal Depths", new Vector2(122f, -4f), ex, "Back down to the Crystal Depths"); Pair(dC2, dD);
        Block("Falls west wall", Rect.MinMaxRect(116f, -16f, 120f, 16f), world, Snow, false);
        Block("Frozen pond", Rect.MinMaxRect(136f, -16f, 158f, -6f), world, Ice, traction: .05f, speed: 1.1f);
        Snowballs(new Vector2(156.5f, -4.4f), -1f, 5f, 2f, traps, 1.5f);
        Block("Pond ledge", Rect.MinMaxRect(142f, -2.8f, 146f, -2f), world, Snow); Block("Pond ledge", Rect.MinMaxRect(149f, -1f, 153f, -.2f), world, Snow);
        X.Arc(new Vector2(143f, -1.4f), new Vector2(152f, .4f), 2f, 6, ex);
        foreach (var (l, r) in new[] { (158f, 165f), (167f, 171f), (173f, 200f) }) Block("Falls ridge", Rect.MinMaxRect(l, -16f, r, -2f), world, Snow, traction: .55f);
        foreach (var x in new[] { 166f, 172f }) TrapDoor(x, -2f, traps, Snow);
        Kill(Rect.MinMaxRect(158f, -16f, 175f, -13f), traps);
        FireTrap(new Vector2(178f, -2f), new[] { 180f, 181f, 182f }, -2f, traps);
        SpikeFloor(Rect.MinMaxRect(185f, -2f, 187f, -1.4f), traps, A("ice_spikes"));
        made.Add(Golem("Ice golem 4 | Frozen Falls", 174f, 184f, -2f, en));
        var sl = X.Slime("Ice slime 3 | Frozen Falls", 188f, 195f, -2f, en, false); sl.tint = blueSlime; sl.visual.color = blueSlime; made.Add(sl);
        Block("Falls east wall", Rect.MinMaxRect(200f, -16f, 202f, 16f), world, Snow, false);
        var cp3 = ExtraCheckpoint(cp, new Vector2(128f, -4f), t);
        foreach (var (x, y) in new[] { (130f, -4f), (161f, -2f), (192f, -2f) }) { Pic("Crystal", A("ice_crystal_big"), new Vector2(x, y), world, "Background", 9); Light(new Vector2(x, y + 2f), world, new Color(.5f, .85f, 1f), 5f, .8f); }
        // the castle gate in the distance; the way on
        Exit(portal, new Vector2(196f, -2f), "Level7_Castle", "Enter the Castle", A("door_open"), 1.2f);

        Checkpoint(cp, new Vector2(33f, -2f)); cp.spawn = null;
        var enc = new GameObject("Cavern enemies"); enc.transform.SetParent(t, false); enc.AddComponent<EnemyEncounter2D>().Configure(made.ToArray());
        setup.encounter = null; setup.fallLimit = -60f;
        PlacePlayer(new Vector2(-29f, -3f), t);
        Director(t, sky);
        // falling snow that follows the camera
        Snowfall(Camera.main.transform);
        Camera.main.backgroundColor = new Color(.03f, .05f, .12f);
        Global(new Color(.75f, .85f, 1f), .7f);
        Save(scene);
        return $"Level6 Ice Cavern: 4 sections (Frozen Gate, Glacier Hall, Crystal Depths, Frozen Falls) joined by walking and doors, {made.Count} enemies, slick ice, snowballs, trap doors over the abyss, hidden plates with fire spikes, icicles, spikes, {X.madeCoins.Count} coins, bonus room 'Frost Vault'.";
    }
    static void Snowfall(Transform cam)
    {
        var old = cam.Find("Snowfall"); if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var go = new GameObject("Snowfall"); go.transform.SetParent(cam, false); go.transform.localPosition = new Vector3(0, 8f, 10f);
        var ps = go.AddComponent<ParticleSystem>(); var main = ps.main; main.loop = true; main.startLifetime = 7f; main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.2f);
        main.startSize = new ParticleSystem.MinMaxCurve(.1f, .22f); main.maxParticles = 400; main.simulationSpace = ParticleSystemSimulationSpace.World; main.prewarm = true;
        var em = ps.emission; em.rateOverTime = 45f;
        var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = new Vector3(30f, 1f, 1f); sh.rotation = new Vector3(90f, 0, 0);
        var vel = ps.velocityOverLifetime; vel.enabled = true; vel.x = new ParticleSystem.MinMaxCurve(-.6f, .3f); vel.y = new ParticleSystem.MinMaxCurve(-1.5f, -1f); vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);
        var tsa = ps.textureSheetAnimation; tsa.enabled = true; tsa.mode = ParticleSystemAnimationMode.Sprites; tsa.AddSprite(A("fx_snowflake"));
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = X.SpriteMat; r.sortingLayerName = "Player"; r.sortingOrder = 30;
    }

    // ================================================================== LEVEL 7: CASTLE
    static void Hall(Rect r, Transform world, Color? tint = null) => Tile("Hall wall", A("castle_wall_bg"), new Rect(r.xMin - 2f, r.yMin - 2f, r.width + 4f, r.height + 4f), world, "Background", -30, tint);
    static void Torch(Vector2 at, Transform p) { var s = Pic("Torch", A("castle_torch_0"), at, p, "Background", 8); var a = s.gameObject.AddComponent<Flipbook2D>(); a.frames = ASeq("castle_torch_", 4); Light(at + Vector2.up * .6f, p, new Color(1f, .65f, .35f), 6f, 1f); }
    static void Banner(Vector2 top, Transform p) => Pic("Banner", A("castle_banner"), top, p, "Background", 7, 1.3f);
    static void Chandelier(Vector2 anchor, Transform p, float drop)
    {
        var go = new GameObject("Falling chandelier"); go.transform.SetParent(p, false); go.transform.position = anchor;
        var b = go.AddComponent<BoxCollider2D>(); b.size = new Vector2(2.6f, .8f);
        var f = go.AddComponent<FallingChandelier2D>(); f.dropDistance = drop; f.damage = 2;
        var body = new GameObject("Chandelier"); body.transform.SetParent(go.transform, false); body.transform.localPosition = new Vector3(0, -.2f, 0);
        Pic("Sprite", A("castle_chandelier"), anchor + new Vector2(0, -.2f), body.transform, "Traps", 3, 1.2f);
        var lg = new GameObject("Light"); lg.transform.SetParent(body.transform, false); lg.transform.localPosition = new Vector3(0, -1f, 0);
        var l = lg.AddComponent<Light2D>(); l.lightType = Light2D.LightType.Point; l.color = new Color(1f, .8f, .5f); l.intensity = 1f; l.pointLightOuterRadius = 7f;
        f.body = body.transform;
    }
    static void Maiden(Vector2 feet, Transform p, bool flip = false)
    {
        var go = new GameObject("Iron maiden"); go.transform.SetParent(p, false); go.transform.position = feet;
        var b = go.AddComponent<BoxCollider2D>(); b.size = new Vector2(1.4f, 2.4f); b.offset = new Vector2(0, 1.2f);
        var m = go.AddComponent<IronMaiden2D>(); m.closedSprite = A("trap_maiden_closed"); m.openSprite = A("trap_maiden_open"); m.snapSprite = A("trap_maiden_snap");
        m.visual = Pic("Sprite", m.closedSprite, feet, go.transform, "Traps", 2, 1.1f, flip);
    }
    static void Blade(Vector2 pivot, Transform p, float phase, float length = 4f)
    {
        var go = new GameObject("Swinging blade"); go.transform.SetParent(p, false); go.transform.position = pivot;
        var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic;
        var b = go.AddComponent<BoxCollider2D>(); b.isTrigger = true; b.size = new Vector2(1.4f, .7f); b.offset = new Vector2(0, -length + .4f);
        var s = go.AddComponent<SwingingBlade2D>(); s.phase = phase; s.arc = 55f; s.period = 2.6f;
        var v = Pic("Blade", A("trap_blade"), pivot, go.transform, "Traps", 4); v.transform.localScale = new Vector3(1f, length / 4f, 1f);
    }
    static void Arrows(Vector2 at, float dir, Transform p, float first)
    {
        var s = Pic("Arrow slot", A("trap_arrow_slot"), at, p, "Ground", 9);
        var a = s.gameObject.AddComponent<ArrowTrap2D>(); a.arrowSprite = A("trap_arrow"); a.direction = dir; a.firstDelay = first; a.interval = 2.4f; a.range = 22f;
    }
    static void Crusher(Vector2 top, Transform p, float phase, float drop)
    {
        var go = new GameObject("Crusher"); go.transform.SetParent(p, false); go.transform.position = top; go.layer = G;
        var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.useFullKinematicContacts = true;
        var b = go.AddComponent<BoxCollider2D>(); b.size = new Vector2(1.8f, 2.4f); b.offset = new Vector2(0, -1.2f);
        var c = go.AddComponent<Crusher2D>(); c.phase = phase; c.drop = drop;
        var v = Pic("Sprite", A("trap_crusher"), top + new Vector2(0, -1.25f), go.transform, "Traps", 3);
        Tile("Chain", A("castle_rafter"), new Rect(top.x - .1f, top.y, .2f, 6f), go.transform, "Traps", 2, new Color(.4f, .4f, .45f));
    }
    static Minecart2D Cart(Vector2[] rail, Transform p)
    {
        var mc = X.Interact<Minecart2D>("Minecart", rail[0], new Vector2(2.4f, 2.2f), p);
        mc.rail = rail; mc.speed = 9f;
        var cart = new GameObject("Cart"); cart.transform.SetParent(mc.transform.parent, false); cart.transform.position = rail[0];
        Pic("Body", A("minecart"), rail[0] + new Vector2(0, .75f), cart.transform, "Items", 9, 1.1f);
        var w1 = Pic("Wheel", A("minecart_wheel"), rail[0] + new Vector2(-.6f, .3f), cart.transform, "Items", 10);
        var w2 = Pic("Wheel", A("minecart_wheel"), rail[0] + new Vector2(.6f, .3f), cart.transform, "Items", 10);
        mc.cart = cart.transform; mc.wheels = new[] { w1, w2 };
        for (int i = 1; i < rail.Length; i++)
        {
            Vector2 a = rail[i - 1], b = rail[i]; var dir = b - a;
            var r = Tile("Rail", A("minecart_rail"), new Rect(0, 0, dir.magnitude, .375f), p, "Ground", 9);
            r.transform.position = (a + b) * .5f + Vector2.down * .1f; r.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        }
        return mc;
    }

    public static string BuildCastle()
    {
        var (scene, setup, portal, cp, world) = Base(L7, "The Castle");
        var t = setup.transform; var areas = Grp("Areas", world); var ex = Grp("Exploration", world); var en = Grp("Enemies", world); var traps = Grp("Traps", world); var deco = Grp("Decor", world);
        var made = new List<StompEnemy2D>();
        var sky = Sky(world, new[] { ("castle_sky", .02f, 3f, 1f, 1.6f, -60, Color.white), ("castle_far", .1f, -3f, .85f, 1.4f, -56, Color.white), ("castle_near", .22f, -4.5f, .8f, 1.6f, -54, Color.white), ("castle_fog", .3f, -6.5f, .8f, 2f, -52, new Color(1, 1, 1, .8f)) });
        var key = "throne_room_key";

        // ---- 1 Courtyard (outdoors) x -40..40
        Area("Castle Courtyard", Rect.MinMaxRect(-40f, -10f, 40f, 16f), true, areas);
        Block("Courtyard flagstones", Rect.MinMaxRect(-42f, -14f, 42f, -4f), world, Stone);
        Tile("Keep wall", A("castle_brick"), Rect.MinMaxRect(-6f, -4f, 40f, 5.5f), world, "Background", -20, new Color(.7f, .72f, .85f));
        Tile("Keep battlements", A("castle_battlement"), Rect.MinMaxRect(-6f, 5.5f, 40f, 6.5f), world, "Background", -20, new Color(.7f, .72f, .85f));
        foreach (var x in new[] { 2f, 12f, 22f }) Pic("Window", A("castle_window"), new Vector2(x, 0f), deco, "Background", -15);
        Block("West rampart", Rect.MinMaxRect(-44f, -14f, -40f, 18f), world, Stone, false); Block("East rampart", Rect.MinMaxRect(40f, -14f, 44f, 18f), world, Stone, false);
        Block("Courtyard step", Rect.MinMaxRect(-20f, -4f, -14f, -2.6f), world, Stone); Block("Well platform", Rect.MinMaxRect(-10f, -1f, -6f, -.2f), world, Stone);
        foreach (var x in new[] { -4f, 28f }) Torch(new Vector2(x, 1f), deco);
        foreach (var x in new[] { 7f, 17f }) Banner(new Vector2(x, 5.2f), deco);
        made.Add(Knight("Knight 1 | Courtyard", -13f, -1f, -4f, en)); made.Add(Knight("Knight 2 | Courtyard", 14f, 26f, -4f, en));
        Arrows(new Vector2(39.4f, -3f), -1f, traps, 1f);
        X.Arc(new Vector2(-19f, -1.6f), new Vector2(-15f, -1.6f), 1.5f, 4, ex); X.Line(new Vector2(-9.5f, .4f), new Vector2(-6.5f, .4f), 3, ex);
        var dCourtHall = Door("Door | Great Hall", new Vector2(34f, -4f), ex, "Enter the Great Hall");
        var dCourtCrypt = Door("Door | Old Crypt", new Vector2(-35f, -4f), ex, "Go down to the Old Crypt");
        Checkpoint(cp, new Vector2(-30f, -4f));

        // ---- 2 Great Hall x 100..190 (+ balcony door to the rafters)
        Area("The Great Hall", Rect.MinMaxRect(100f, -10f, 190f, 14f), false, areas);
        Hall(Rect.MinMaxRect(100f, -10f, 190f, 14f), world);
        Block("Hall floor", Rect.MinMaxRect(98f, -14f, 192f, -4f), world, Stone);
        Block("Hall ceiling", Rect.MinMaxRect(98f, 12f, 192f, 16f), world, Stone, false, true);
        Block("Hall west", Rect.MinMaxRect(96f, -14f, 100f, 16f), world, Stone, false); Block("Hall east", Rect.MinMaxRect(190f, -14f, 194f, 16f), world, Stone, false);
        Tile("Red carpet", X.S("tile_cave_top"), new Rect(108f, -4.25f, 76f, .3f), deco, "Ground", 8, new Color(.9f, .2f, .25f));
        var dHallCourt = Door("Door | Courtyard", new Vector2(103f, -4f), ex, "Back out to the Courtyard"); Pair(dCourtHall, dHallCourt);
        foreach (var x in new[] { 110f, 125f, 140f, 155f, 170f, 185f }) { Torch(new Vector2(x, 2f), deco); Banner(new Vector2(x + 7f, 10.5f), deco); }
        foreach (var x in new[] { 118f, 148f, 176f }) Chandelier(new Vector2(x, 11.5f), traps, 13.5f);
        Maiden(new Vector2(132f, -4f), traps); Maiden(new Vector2(162f, -4f), traps, true);
        made.Add(Knight("Knight 3 | Great Hall", 112f, 128f, -4f, en)); made.Add(Knight("Knight 4 | Great Hall", 164f, 182f, -4f, en));
        // balcony to the rafters and the library
        Block("Balcony step", Rect.MinMaxRect(136f, -1.2f, 140f, -.4f), world, Stone); Block("Balcony", Rect.MinMaxRect(142f, 2f, 154f, 2.8f), world, Stone);
        var dHallRafters = Door("Door | up to the Rafters", new Vector2(152f, 2.8f), ex, "Climb up to the Rafters");
        var dHallLibrary = Door("Door | Library", new Vector2(144.5f, 2.8f), ex, "Enter the Library");
        var dHallArmory = Door("Door | Armory", new Vector2(187f, -4f), ex, "Enter the Armory");
        X.Line(new Vector2(143f, 3.6f), new Vector2(150f, 3.6f), 5, ex); X.Potion(new Vector2(120.5f, -4f), ex);
        ExtraCheckpoint(cp, new Vector2(107f, -4f), t);

        // ---- 3 The Rafters (open roof, sky) x 100..190, y 20..40: beams over a spike floor, blades, the KEY
        Area("The Rafters", Rect.MinMaxRect(100f, 20f, 190f, 40f), true, areas);
        Block("Attic floor", Rect.MinMaxRect(98f, 14f, 192f, 22f), world, Stone);
        SpikeFloor(Rect.MinMaxRect(110f, 22f, 186f, 22.6f), traps, A("ice_spikes"));
        Block("Rafters west", Rect.MinMaxRect(96f, 14f, 100f, 42f), world, Stone, false); Block("Rafters east", Rect.MinMaxRect(190f, 14f, 194f, 42f), world, Stone, false);
        var dRaftHall = Door("Door | down to the Great Hall", new Vector2(104f, 22f), ex, "Climb down to the Great Hall"); Pair(dHallRafters, dRaftHall);
        float[] beams = { 111f, 117f, 124f, 131f, 138f, 146f, 154f, 162f, 170f, 178f };
        for (int i = 0; i < beams.Length; i++)
        {
            float y = 25f + (i % 3) * 1.6f;
            var col = X.Solid("Beam", new Rect(beams[i] - 1.8f, y - .5f, 3.6f, .5f), world); Tile("Beam", A("castle_rafter"), new Rect(beams[i] - 1.8f, y - .5f, 3.6f, .5f), world, "Ground", 6);
            X.Line(new Vector2(beams[i] - 1f, y + .7f), new Vector2(beams[i] + 1f, y + .7f), 2, ex);
        }
        foreach (var (x, ph) in new[] { (127.5f, 0f), (142f, .9f), (158f, 1.7f), (174f, .4f) }) Blade(new Vector2(x, 38f), traps, ph, 10f);
        Block("Key ledge", Rect.MinMaxRect(182f, 22f, 190f, 27f), world, Stone);
        var keyGo = new GameObject("Throne room key"); keyGo.transform.SetParent(ex, false); keyGo.transform.position = new Vector2(187f, 28.2f);
        keyGo.AddComponent<CircleCollider2D>().radius = .6f; var kp = keyGo.AddComponent<KeyPickup2D>(); kp.keyId = key; kp.toast = X.Toast;
        Pic("Key", A("castle_key"), keyGo.transform.position, keyGo.transform, "Items", 9, 1.6f); Light(keyGo.transform.position, keyGo.transform, new Color(1f, .85f, .4f), 3f, 1f);
        made.Add(X.Skeleton("Skeleton Knight | Rafters", false, 182.5f, 189.5f, 27f, en, false));

        // ---- 4 Library x 300..370 (with a hidden nook behind the shelves)
        Area("The Library", Rect.MinMaxRect(300f, -10f, 370f, 12f), false, areas);
        Hall(Rect.MinMaxRect(300f, -10f, 370f, 12f), world, new Color(.85f, .8f, .75f));
        Block("Library floor", Rect.MinMaxRect(298f, -14f, 372f, -4f), world, Stone); Block("Library ceiling", Rect.MinMaxRect(298f, 10f, 372f, 14f), world, Stone, false, true);
        Block("Library west", Rect.MinMaxRect(292f, -14f, 300f, 14f), world, Stone, false); Block("Library east", Rect.MinMaxRect(370f, -14f, 374f, 14f), world, Stone, false);
        var dLibHall = Door("Door | Great Hall", new Vector2(303f, -4f), ex, "Back to the Great Hall"); Pair(dHallLibrary, dLibHall);
        for (float x = 308f; x < 366f; x += 4.5f) if (Mathf.Abs(x - 344.5f) > 3f) Pic("Bookshelf", A("castle_bookshelf"), new Vector2(x, -4f), deco, "Background", -10, 1.2f);
        foreach (var x in new[] { 318f, 340f, 360f }) { Pic("Candelabra", A("castle_candelabra"), new Vector2(x, -4f), deco, "Background", -5); Light(new Vector2(x, -1.5f), deco, new Color(1f, .8f, .5f), 5f, .9f); }
        Block("Reading gallery", Rect.MinMaxRect(322f, 1f, 336f, 1.8f), world, Stone); Block("Gallery step", Rect.MinMaxRect(316f, -1.6f, 320f, -.8f), world, Stone);
        Arrows(new Vector2(369.4f, -3f), -1f, traps, .5f); Arrows(new Vector2(300.6f, 3f), 1f, traps, 1.6f);
        made.Add(Mummy("Mummy 1 | Library", 340f, 356f, -4f, en)); made.Add(Knight("Knight 5 | Library gallery", 323f, 335f, 1.8f, en));
        // hidden nook behind a bookshelf in the west wall
        var cov = Tile("Shelf wall (fades)", A("castle_wall_bg"), Rect.MinMaxRect(294f, -4f, 300f, -1f), ex, "Player", 20);
        var sec = X.Secret("Secret | Behind the bookshelf", Rect.MinMaxRect(294.2f, -4f, 300f, -1f), new[] { cov }, ex);
        var libWest = UnityEngine.Object.FindObjectsByType<BoxCollider2D>(FindObjectsInactive.Include).First(b => b.transform.parent && b.transform.parent.name == "Library west" && b.name == "Collider");
        libWest.offset = new Rect(292f, -1f, 8f, 15f).center; libWest.size = new Vector2(8f, 15f);
        X.Solid("Nook back", Rect.MinMaxRect(292f, -14f, 294.2f, -1f), world);
        X.Coin(new Vector2(296f, -2.8f), sec.transform, 5); X.Line(new Vector2(297.2f, -3.2f), new Vector2(299.2f, -3.2f), 3, sec.transform); X.Potion(new Vector2(295.2f, -4f), sec.transform);
        var dLibBattle = Door("Door | Battlements", new Vector2(366.5f, -4f), ex, "Out onto the Battlements");
        var dLibStore = Door("Door | Storeroom", new Vector2(329f, 1.8f), ex, "Peek into the Storeroom");

        // ---- 5 Storeroom (dead end: coins and an ambush) x 400..424
        Area("The Storeroom", Rect.MinMaxRect(400f, -10f, 424f, 6f), false, areas);
        Hall(Rect.MinMaxRect(400f, -10f, 424f, 6f), world);
        Block("Store floor", Rect.MinMaxRect(398f, -14f, 426f, -4f), world, Stone); Block("Store roof", Rect.MinMaxRect(398f, 4f, 426f, 8f), world, Stone, false, true);
        Block("Store west", Rect.MinMaxRect(396f, -14f, 400f, 8f), world, Stone, false); Block("Store east", Rect.MinMaxRect(424f, -14f, 428f, 8f), world, Stone, false);
        var dStore = Door("Door | Library", new Vector2(403f, -4f), ex, "Back to the Library"); Pair(dLibStore, dStore);
        foreach (var (x, s) in new[] { (408f, "castle_barrel"), (409.4f, "castle_crate"), (419f, "castle_crate"), (420.4f, "castle_barrel") }) Pic("Prop", A(s), new Vector2(x, -4f), deco, "Background", 5);
        X.Line(new Vector2(411f, -3f), new Vector2(417f, -3f), 7, ex); X.Coin(new Vector2(414f, -1.5f), ex, 5);
        Maiden(new Vector2(422f, -4f), traps, true); FireTrap(new Vector2(414f, -4f), new[] { 412f, 416f }, -4f, traps);

        // ---- 6 Battlements (outdoors) x 500..600, y -6..20: wall walk with gaps over the moat
        Area("The Battlements", Rect.MinMaxRect(500f, -8f, 600f, 20f), true, areas);
        foreach (var (l, r) in new[] { (498f, 515f), (518f, 530f), (533f, 548f), (552f, 566f), (569f, 602f) })
        { Block("Wall walk", Rect.MinMaxRect(l, -12f, r, 0f), world, Stone); Tile("Crenels", A("castle_battlement"), Rect.MinMaxRect(l, 0f, r, 1f), deco, "Background", -2); }
        Kill(Rect.MinMaxRect(500f, -12f, 600f, -9f), traps);
        var dBattleLib = Door("Door | Library", new Vector2(503f, 0f), ex, "Back into the Library"); Pair(dLibBattle, dBattleLib);
        made.Add(Knight("Knight 6 | Battlements", 534f, 547f, 0f, en)); made.Add(Knight("Knight 7 | Battlements", 570f, 586f, 0f, en));
        Arrows(new Vector2(599.4f, 1.2f), -1f, traps, 0f); Crusher(new Vector2(558f, 12f), traps, .5f, 8.5f);
        X.Arc(new Vector2(514f, 1.4f), new Vector2(519f, 1.4f), 2.2f, 4, ex); X.Arc(new Vector2(529f, 1.4f), new Vector2(534f, 1.4f), 2.2f, 4, ex); X.Arc(new Vector2(565f, 1.4f), new Vector2(570f, 1.4f), 2.2f, 4, ex);
        var dBattleTower = Door("Door | Watchtower", new Vector2(596f, 0f), ex, "Climb the Watchtower");
        ExtraCheckpoint(cp, new Vector2(508f, 0f), t);

        // ---- 7 Watchtower (bonus room door + potion, dead end) x 640..664
        Area("The Watchtower", Rect.MinMaxRect(640f, -10f, 664f, 8f), false, areas);
        Hall(Rect.MinMaxRect(640f, -10f, 664f, 8f), world);
        Block("Tower floor", Rect.MinMaxRect(638f, -14f, 666f, -4f), world, Stone); Block("Tower roof", Rect.MinMaxRect(638f, 6f, 666f, 10f), world, Stone, false, true);
        Block("Tower west", Rect.MinMaxRect(636f, -14f, 640f, 10f), world, Stone, false); Block("Tower east", Rect.MinMaxRect(664f, -14f, 668f, 10f), world, Stone, false);
        var dTower = Door("Door | Battlements", new Vector2(643f, -4f), ex, "Back out to the Battlements"); Pair(dBattleTower, dTower);
        var room = X.BonusRoom("L7_tower_vault", "Tower Vault bonus", new Vector2(1300f, 0f), 1, ex, new Color(.8f, .8f, .9f), 22f);
        X.BonusEntrance(new Vector2(658f, -4f), room, ex); X.Potion(new Vector2(651f, -4f), ex); Pic("Window", A("castle_window"), new Vector2(651f, 0f), deco, "Background", -15);

        // ---- 8 Armory x 700..780: crushers, maidens, knights
        Area("The Armory", Rect.MinMaxRect(700f, -10f, 780f, 10f), false, areas);
        Hall(Rect.MinMaxRect(700f, -10f, 780f, 10f), world);
        Block("Armory floor", Rect.MinMaxRect(698f, -14f, 782f, -4f), world, Stone); Block("Armory roof", Rect.MinMaxRect(698f, 8f, 782f, 12f), world, Stone, false, true);
        Block("Armory west", Rect.MinMaxRect(696f, -14f, 700f, 12f), world, Stone, false); Block("Armory east", Rect.MinMaxRect(780f, -14f, 784f, 12f), world, Stone, false);
        var dArmHall = Door("Door | Great Hall", new Vector2(703f, -4f), ex, "Back to the Great Hall"); Pair(dHallArmory, dArmHall);
        foreach (var (x, ph) in new[] { (722f, 0f), (726f, .8f), (730f, 1.6f) }) Crusher(new Vector2(x, 8f), traps, ph, 9.5f);
        Maiden(new Vector2(740f, -4f), traps); Maiden(new Vector2(748f, -4f), traps, true);
        foreach (var x in new[] { 712f, 736f, 760f }) Torch(new Vector2(x, 1f), deco);
        foreach (var (x, s) in new[] { (708f, "castle_crate"), (709.4f, "castle_barrel"), (772f, "castle_barrel"), (773.4f, "castle_crate") }) Pic("Prop", A(s), new Vector2(x, -4f), deco, "Background", 5);
        made.Add(Knight("Knight 8 | Armory", 750f, 766f, -4f, en)); made.Add(X.Skeleton("Skeleton Spearman | Armory", true, 712f, 719f, -4f, en, false));
        X.Line(new Vector2(721f, -3f), new Vector2(731f, -3f), 6, ex);
        var dArmMine = Door("Door | Mine Tunnels", new Vector2(776f, -4f), ex, "Down into the Mine Tunnels");

        // ---- 9 Old Crypt x 800..880, y -44..-24: mummies, maidens, fire
        Area("The Old Crypt", Rect.MinMaxRect(800f, -46f, 880f, -24f), false, areas);
        Hall(Rect.MinMaxRect(800f, -46f, 880f, -24f), world, new Color(.6f, .7f, .6f));
        Block("Crypt floor", Rect.MinMaxRect(798f, -50f, 882f, -40f), world, Stone); Block("Crypt roof", Rect.MinMaxRect(798f, -26f, 882f, -22f), world, Stone, false, true);
        Block("Crypt west", Rect.MinMaxRect(796f, -50f, 800f, -22f), world, Stone, false); Block("Crypt east", Rect.MinMaxRect(880f, -50f, 884f, -22f), world, Stone, false);
        var dCryptCourt = Door("Door | Courtyard", new Vector2(803f, -40f), ex, "Up to the Courtyard"); Pair(dCourtCrypt, dCryptCourt);
        made.Add(Mummy("Mummy 2 | Crypt", 810f, 826f, -40f, en)); made.Add(Mummy("Mummy 3 | Crypt", 838f, 852f, -40f, en)); made.Add(Mummy("Mummy 4 | Crypt", 860f, 874f, -40f, en));
        var cs = X.Spider("Crypt spider", 828f, 836f, -40f, en, 7f); made.Add(cs);
        Maiden(new Vector2(832f, -40f), traps); Maiden(new Vector2(856f, -40f), traps, true);
        FireTrap(new Vector2(844f, -40f), new[] { 845f, 846f, 847f }, -40f, traps); FireTrap(Vector2.zero, new[] { 818f, 868f }, -40f, traps, false, 2.8f);
        foreach (var x in new[] { 815f, 842f, 870f }) Torch(new Vector2(x, -35f), deco);
        X.Potion(new Vector2(849f, -40f), ex);
        var dCryptMine = Door("Door | Mine Tunnels", new Vector2(877f, -40f), ex, "Into the Mine Tunnels");

        // ---- 10 Mine Tunnels x 900..1010, y -44..-20: two minecart rides; doors to the crypt, the armory and the throne room
        Area("The Mine Tunnels", Rect.MinMaxRect(900f, -46f, 1010f, -20f), false, areas);
        Tile("Tunnel wall", X.S("bg_cave_far"), Rect.MinMaxRect(898f, -48f, 1012f, -18f), world, "Background", -30);
        Block("Mine roof", Rect.MinMaxRect(898f, -22f, 1012f, -18f), world, Stone, false, true);
        Block("Mine west", Rect.MinMaxRect(896f, -50f, 900f, -18f), world, Stone, false); Block("Mine east", Rect.MinMaxRect(1010f, -50f, 1014f, -18f), world, Stone, false);
        Block("West landing", Rect.MinMaxRect(898f, -50f, 918f, -40f), world, Stone);
        Block("Middle island", Rect.MinMaxRect(950f, -50f, 962f, -36f), world, Stone);
        Block("East landing", Rect.MinMaxRect(990f, -50f, 1012f, -40f), world, Stone);
        Kill(Rect.MinMaxRect(918f, -50f, 990f, -47f), traps);
        Tile("Chasm dark", X.S("bg_cave_far"), Rect.MinMaxRect(918f, -50f, 990f, -40f), world, "Background", -29, new Color(.35f, .3f, .4f));
        var dMineCrypt = Door("Door | Old Crypt", new Vector2(903f, -40f), ex, "Back to the Old Crypt"); Pair(dCryptMine, dMineCrypt);
        var dMineArm = Door("Door | Armory", new Vector2(908f, -40f), ex, "Up to the Armory"); Pair(dArmMine, dMineArm);
        Cart(new[] { new Vector2(913f, -40f), new Vector2(925f, -40f), new Vector2(935f, -34f), new Vector2(945f, -34f), new Vector2(951f, -36f) }, traps);
        Cart(new[] { new Vector2(960f, -36f), new Vector2(968f, -36f), new Vector2(978f, -42f), new Vector2(986f, -40f), new Vector2(994f, -40f) }, traps);
        X.Line(new Vector2(926f, -38f), new Vector2(944f, -32f), 8, ex); X.Line(new Vector2(969f, -34f), new Vector2(985f, -38f), 7, ex);
        made.Add(Knight("Knight 9 | Mine Tunnels", 996f, 1005f, -40f, en));
        var dMineThrone = Door("Locked door | Throne Room", new Vector2(1006f, -40f), ex, "Enter the Throne Room", true, key);
        ExtraCheckpoint(cp, new Vector2(912f, -40f), t);
        foreach (var x in new[] { 905f, 956f, 1000f }) Light(new Vector2(x, -36f), deco, new Color(1f, .7f, .4f), 7f, .9f);

        // ---- 11 Throne Room x 1100..1160: the end
        Area("The Throne Room", Rect.MinMaxRect(1100f, -10f, 1164f, 12f), false, areas);
        Hall(Rect.MinMaxRect(1100f, -10f, 1164f, 12f), world, new Color(.9f, .8f, .8f));
        Block("Throne floor", Rect.MinMaxRect(1098f, -14f, 1166f, -4f), world, Stone); Block("Throne roof", Rect.MinMaxRect(1098f, 10f, 1166f, 14f), world, Stone, false, true);
        Block("Throne west", Rect.MinMaxRect(1096f, -14f, 1100f, 14f), world, Stone, false); Block("Throne east", Rect.MinMaxRect(1164f, -14f, 1168f, 14f), world, Stone, false);
        Tile("Royal carpet", X.S("tile_cave_top"), new Rect(1106f, -4.25f, 54f, .3f), deco, "Ground", 8, new Color(.9f, .2f, .25f));
        var dThrone = Door("Door | Mine Tunnels", new Vector2(1103f, -4f), ex, "Back to the Mine Tunnels"); Pair(dMineThrone, dThrone);
        dThrone.keyId = null;
        foreach (var x in new[] { 1110f, 1122f, 1134f, 1146f }) { Banner(new Vector2(x, 8.5f), deco); Torch(new Vector2(x + 6f, 1f), deco); }
        Pic("Throne", A("castle_throne"), new Vector2(1157f, -4f), deco, "Background", -4, 1.4f);
        made.Add(Knight("Royal guard 1 | Throne Room", 1116f, 1132f, -4f, en)); made.Add(Knight("Royal guard 2 | Throne Room", 1134f, 1150f, -4f, en));
        Exit(portal, new Vector2(1153f, -4f), "MainMenu", "Claim the crown  -  THE END", AssetDatabase.LoadAllAssetsAtPath("Assets/Imported Assets/Pixel Adventure/Items/Checkpoints/End/End (Idle).png").OfType<Sprite>().First(), 2.6f);

        var enc = new GameObject("Castle enemies"); enc.transform.SetParent(t, false); enc.AddComponent<EnemyEncounter2D>().Configure(made.ToArray());
        setup.encounter = null; setup.fallLimit = -80f;
        PlacePlayer(new Vector2(-37f, -3f), t);
        Director(t, sky);
        var snow = Camera.main.transform.Find("Snowfall"); if (snow) UnityEngine.Object.DestroyImmediate(snow.gameObject);
        Camera.main.backgroundColor = new Color(.04f, .05f, .1f);
        Global(new Color(.7f, .75f, .95f), .65f);
        Save(scene);
        return $"Level7 Castle: 11 sections (Courtyard, Great Hall, Rafters, Library, Storeroom, Battlements, Watchtower, Armory, Old Crypt, Mine Tunnels, Throne Room) joined by {UnityEngine.Object.FindObjectsByType<AreaDoor2D>(FindObjectsInactive.Include).Length} doors, {made.Count} enemies (knights, mummies, skeletons, spider), 2 minecart rides, iron maidens, blades, arrows, crushers, chandeliers, fire traps, a locked throne room (key in the Rafters), {X.madeCoins.Count} coins, bonus room 'Tower Vault'.";
    }
}
#endif
