#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ScrollerAssignment
{

/// <summary>Adds the floor traps to Level 1 and the icicles, spike floor and ice golems to Level 2 (Frostworks).
/// Re-running replaces what an earlier run added; nothing else in the scenes is touched.</summary>
public static class ScrollerHazardsBuilder
{
    const string Art = "Assets/Imported Assets/Pixel Adventure/";
    const string Owned = "Assets/ScrollerAssignment/Hazards";
    const string Level1 = "Assets/Scenes/Level1.unity";
    const string Level2 = "Assets/Scenes/Level2_Frostworks.unity";

    [MenuItem("Tools/Scroller Assignment/Add Level 1 Floor Traps")]
    public static void MenuLevel1() => Debug.Log(BuildLevel1());

    [MenuItem("Tools/Scroller Assignment/Add Frostworks Hazards And Ice Golems")]
    public static void MenuLevel2() => Debug.Log(BuildLevel2());

    /// <summary>The spike row from the pack (bottom half of its 16x16 tile) as its own 1 x 0.5 unit sprite.</summary>
    static Sprite SpikeSprite()
    {
        string path = Owned + "/Spike Row.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing) return existing;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Traps/Spikes/Idle.png");
        if (!tex) throw new InvalidOperationException("Spike texture missing");
        var sprite = Sprite.Create(tex, new Rect(0, 0, 16, 8), new Vector2(.5f, 0f), 16, 0, SpriteMeshType.FullRect);
        sprite.name = "Spike Row";
        AssetDatabase.CreateAsset(sprite, path);
        return sprite;
    }

    /// <summary>One spike from the row (its left 8x8 half), used upside down as an icicle.</summary>
    static Sprite IcicleSprite()
    {
        string path = Owned + "/Icicle.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing) return existing;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Traps/Spikes/Idle.png");
        var sprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(7f / 16f, 0f), 16, 0, SpriteMeshType.FullRect);
        sprite.name = "Icicle";
        AssetDatabase.CreateAsset(sprite, path);
        return sprite;
    }

    static GameObject FreshGroup(string name)
    {
        var scene = EditorSceneManager.GetActiveScene();
        foreach (var old in scene.GetRootGameObjects().Where(g => g.name == name).ToArray()) UnityEngine.Object.DestroyImmediate(old);
        return new GameObject(name);
    }

    /// <summary>A run of spikes standing on a floor whose top is at floorY, from x0 to x1.</summary>
    static SpikeHazard2D SpikeRun(string name, Transform parent, float x0, float x1, float floorY, Color tint, bool returnToSafeGround)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.position = new Vector3((x0 + x1) * .5f, floorY, 0);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpikeSprite();
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.tileMode = SpriteTileMode.Continuous;
        sr.size = new Vector2(x1 - x0, .5f);
        sr.color = tint;
        sr.sortingLayerName = "Items";
        sr.sortingOrder = 5;
        var box = go.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(x1 - x0 - .12f, .36f);
        box.offset = new Vector2(0, .18f);
        var spike = go.AddComponent<SpikeHazard2D>();
        spike.returnToSafeGround = returnToSafeGround;
        return spike;
    }

    public static string BuildLevel1()
    {
        if (EditorApplication.isPlaying) return "Stop play mode first.";
        var scene = EditorSceneManager.OpenScene(Level1, OpenSceneMode.Single);
        var root = FreshGroup("Floor Traps");
        // the two circled stretches of floor: the lower-left corner and the notch to the right of the big platform
        SpikeRun("Spikes | lower-left floor", root.transform, -14f, -11f, -7f, Color.white, false);
        SpikeRun("Spikes | right floor notch", root.transform, 7f, 10f, -9f, Color.white, false);
        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        return "Level 1: 2 spike traps placed (saved " + saved + ")";
    }

    public static string BuildLevel2()
    {
        if (EditorApplication.isPlaying) return "Stop play mode first.";
        var scene = EditorSceneManager.OpenScene(Level2, OpenSceneMode.Single);
        var root = FreshGroup("Frostworks Hazards");
        var ice = new Color(.72f, .9f, 1f);

        // 1) spike floor along the lower gallery, east of the start area; landing on it sends you back to your last ledge
        SpikeRun("Spike floor | lower gallery", root.transform, -13.2f, 21.9f, -6f, ice, true);
        var player = UnityEngine.Object.FindAnyObjectByType<PlayerLife2D>();
        if (player != null && player.GetComponent<SafeGroundTracker2D>() == null) player.gameObject.AddComponent<SafeGroundTracker2D>();

        // 2) icicles under the upper vault that now and then shake loose and fall
        var icicles = new GameObject("Falling icicles"); icicles.transform.SetParent(root.transform, false);
        float[] xs = { -12f, -8.5f, -5f, -1.4f, 2f, 5.6f, 9.2f, 12.6f, 15.8f, 19.4f };
        var rng = new System.Random(7);
        for (int i = 0; i < xs.Length; i++)
        {
            var go = new GameObject("Icicle " + (i + 1));
            go.transform.SetParent(icicles.transform, false);
            go.transform.position = new Vector3(xs[i], 9.6f, 0);
            var art = new GameObject("Icicle art");
            art.transform.SetParent(go.transform, false);
            art.transform.localRotation = Quaternion.Euler(0, 0, 180);   // spike pointing down
            art.transform.localScale = new Vector3(1.4f, 2.4f, 1f);        // one long spike: 0.7 wide, 1.2 tall
            var sr = art.AddComponent<SpriteRenderer>();
            sr.sprite = IcicleSprite(); sr.color = ice; sr.sortingLayerName = "Items"; sr.sortingOrder = 6;
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true; box.size = new Vector2(.36f, 1f); box.offset = new Vector2(0, -.6f);
            var rb = go.AddComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0;
            var icicle = go.AddComponent<FallingIcicle2D>();
            icicle.visual = sr;
            icicle.firstDelay = 1.5f + (float)rng.NextDouble() * 6f;
        }

        // 3) four ice golems patrolling platforms: 1 damage on contact, two stomps to break
        var moving = Frames("Enemies/Rocks/Rock1_Run (38x34).png");
        var hit = Frames("Enemies/Rocks/Rock1_Hit.png");
        if (moving.Length < 2 || hit.Length < 1) throw new InvalidOperationException("Rock creature animation missing");
        var golems = new GameObject("Ice golems"); golems.transform.SetParent(root.transform, false);
        // platform centre x, top y, width (from the Frostworks layout)
        var spots = new[] {
            ("Broken aqueduct", -6.3f, -1.95f, 3.8f),
            ("East relay", 3.5f, .75f, 3.4f),
            ("Lantern shelf", 7.9f, 2.10f, 3.4f),
            ("High gallery", 12.4f, 3.45f, 3.6f) };
        for (int i = 0; i < spots.Length; i++)
        {
            var (label, x, top, width) = spots[i];
            var go = new GameObject("Ice golem " + (i + 1) + " | " + label, typeof(Rigidbody2D), typeof(BoxCollider2D), typeof(StompEnemy2D));
            go.transform.SetParent(golems.transform, false);
            go.transform.position = new Vector3(x + (i % 2 == 0 ? .4f : -.4f), top, 0);
            var rb = go.GetComponent<Rigidbody2D>(); rb.bodyType = RigidbodyType2D.Kinematic; rb.gravityScale = 0; rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            var box = go.GetComponent<BoxCollider2D>(); box.size = new Vector2(1.3f, 1.12f); box.offset = new Vector2(0, .56f);
            var art = new GameObject("Animated ice golem", typeof(SpriteRenderer));
            art.transform.SetParent(go.transform, false);
            art.transform.localPosition = new Vector3(0, .64f, 0);
            art.transform.localScale = Vector3.one * 4;
            var sr = art.GetComponent<SpriteRenderer>(); sr.sortingLayerName = "Enemy"; sr.sortingOrder = 2;
            var enemy = go.GetComponent<StompEnemy2D>();
            enemy.startMovingRight = i % 2 == 1;
            enemy.contactDamage = 1;
            enemy.Configure(sr, moving, hit, x - width * .5f + .75f, x + width * .5f - .75f, .8f, new Color(.72f, .88f, 1f));
        }

        EditorSceneManager.MarkSceneDirty(scene);
        bool saved = EditorSceneManager.SaveScene(scene);
        return "Frostworks: spike floor, " + xs.Length + " icicles, " + spots.Length + " ice golems (saved " + saved + ")";
    }

    static Sprite[] Frames(string relative) =>
        AssetDatabase.LoadAllAssetsAtPath(Art + relative).OfType<Sprite>().OrderBy(s => s.rect.x).ToArray();
}

}
#endif
