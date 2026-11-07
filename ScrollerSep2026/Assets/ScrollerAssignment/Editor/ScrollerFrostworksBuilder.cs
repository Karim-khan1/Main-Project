#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>Builds only the new level geometry. The caller owns scene, player, HUD and portals.</summary>
public static class ScrollerFrostworksBuilder
{
    const string Art = "Assets/Imported Assets/Pixel Adventure/";
    const string Owned = "Assets/ScrollerAssignment/Level3";
    [Serializable] public sealed class Platform
    {
        public string name;
        public float x, top, width;
        public Platform(string n, float px, float py, float w) { name = n; x = px; top = py; width = w; }
        public float Left => x - width * .5f;
        public float Right => x + width * .5f;
    }
    [Serializable] public sealed class Layout
    {
        public string displayName = "Frostworks";
        public Vector3 spawn = new Vector3(-18.5f, -5.10f, 0);
        public Vector3 checkpoint = new Vector3(-1.4f, .26f, 0);
        public Vector3 exit = new Vector3(17f, 5.9f, 0);
        public Rect cameraBounds = new Rect(-22, -7, 44, 17);
        public float cameraOrthographicSize = 6.5f;
        public float fallResetY = -9f;
        public Platform[] platforms;
        public float maximumRise, maximumGap, minimumHorizontalJumpMargin;
    }
    static Sprite stone, plain, edge, frost, grey;

    public static Layout BuildLevelGeometry(GameObject parent)
    {
        if (!parent || !parent.scene.IsValid()) throw new InvalidOperationException("A live scene parent is required.");
        if (parent.transform.position != Vector3.zero || parent.transform.rotation != Quaternion.identity || parent.transform.lossyScale != Vector3.one)
            throw new InvalidOperationException("Use an identity root for measured level coordinates.");
        if (parent.transform.Find("Frostworks Geometry")) throw new InvalidOperationException("Frostworks already exists under this parent.");
        int ground = LayerMask.NameToLayer("Ground");
        if (ground < 0) throw new InvalidOperationException("Existing Ground layer is required; no project settings will be changed.");
        var terrain = AssetDatabase.LoadAllAssetsAtPath(Art + "Terrain/Terrain (16x16).png").OfType<Sprite>().ToArray();
        Sprite At(float x, float y) => terrain.Single(s => Mathf.Abs(s.rect.x - x) < .01f && Mathf.Abs(s.rect.y - y) < .01f);
        stone = At(208, 80); plain = At(16, 144); edge = At(16, 160);
        grey = AssetDatabase.LoadAllAssetsAtPath(Art + "Background/Gray.png").OfType<Sprite>().First();
        frost = DerivedFrost();
        var layout = new Layout { platforms = new[] {
            new Platform("01 Frozen entry ledge", -15.4f, -4.65f, 3.6f),
            new Platform("02 West pump shelf", -10.9f, -3.30f, 3.4f),
            new Platform("03 Broken aqueduct", -6.3f, -1.95f, 3.8f),
            new Platform("04 Midway refuge", -1.4f, -.60f, 4.0f),
            new Platform("05 East relay", 3.5f, .75f, 3.4f),
            new Platform("06 Lantern shelf", 7.9f, 2.10f, 3.4f),
            new Platform("07 High gallery", 12.4f, 3.45f, 3.6f),
            new Platform("08 Beacon landing", 17f, 4.80f, 4.8f)
        }};
        ValidateJumps(layout);
        var root = Group("Frostworks Geometry", parent.transform);
        var background = Group("Distant masonry and windows", root);
        var architecture = Group("Ground and jump route", root);
        var details = Group("Frost and lantern details", root);
        BuildBackground(background);

        // Continuous lower gallery makes missed jumps forgiving. No new enemies or hidden lethal traps.
        Surface("Lower recovery gallery", 0, -6f, 44, 1.2f, architecture, ground, false);
        Solid("West boundary", new Vector2(-22.4f, 1.5f), new Vector2(.8f, 17), architecture, ground);
        Solid("East boundary", new Vector2(22.4f, 1.5f), new Vector2(.8f, 17), architecture, ground);
        Solid("Upper vault", new Vector2(0, 10.4f), new Vector2(44, .8f), architecture, ground);
        foreach (var p in layout.platforms) Surface(p.name, p.x, p.top, p.width, .72f, architecture, ground, true);

        // A refuge marker on the fourth platform gives the caller a concrete checkpoint position.
        var flag = AssetDatabase.LoadAllAssetsAtPath(Art + "Items/Checkpoints/Checkpoint/Checkpoint (No Flag).png").OfType<Sprite>().FirstOrDefault();
        if (flag) Picture("Midway checkpoint marker", flag, new Vector2(-2.35f, .15f), new Vector2(1.4f, 1.4f), Color.white, "Ground", 20, details);
        var finish = AssetDatabase.LoadAllAssetsAtPath(Art + "Items/Checkpoints/End/End (Idle).png").OfType<Sprite>().FirstOrDefault();
        if (finish) Picture("Beacon destination marker", finish, new Vector2(17, 5.65f), new Vector2(1.6f, 1.6f), Color.white, "Ground", 20, details);

        Torch(new Vector2(-18, -2.4f), details, 0);
        Torch(new Vector2(-9.2f, .9f), details, .23f);
        Torch(new Vector2(-1.4f, 3.5f), details, .61f);
        Torch(new Vector2(7.9f, 5.0f), details, .83f);
        Torch(new Vector2(18.9f, 7.3f), details, .37f);
        for (int i = 0; i < 10; i++)
        {
            float x = -20 + i * 4.35f;
            var crystal = Picture("Background ice shard " + (i + 1), frost, new Vector2(x, -5.55f), new Vector2(.22f, .9f + (i % 3) * .2f), new Color(.65f, .84f, 1f, .65f), "Background", 4, details);
            crystal.transform.localRotation = Quaternion.Euler(0, 0, i % 2 == 0 ? -18 : 18);
        }
        Undo.RegisterCreatedObjectUndo(root.gameObject, "Create original Frostworks level geometry");
        return layout;
    }
    static Transform Group(string name, Transform parent)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); return g.transform;
    }
    static Sprite DerivedFrost()
    {
        string path = Owned + "/FrostCap.asset";
        var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (existing) return existing;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Art + "Traps/Sand Mud Ice/Sand Mud Ice (16x6).png");
        if (!tex || tex.width < 176 || tex.height < 80) throw new InvalidOperationException("Expected existing ice sheet is missing.");
        EnsureFolder(Owned);
        // New sprite rectangle references existing pixels; the original PNG/import settings remain untouched.
        var sprite = Sprite.Create(tex, new Rect(128, 68, 48, 12), new Vector2(.5f, .5f), 16, 0, SpriteMeshType.FullRect);
        sprite.name = "Frostworks ice cap"; AssetDatabase.CreateAsset(sprite, path); return sprite;
    }
    static void EnsureFolder(string path)
    {
        string[] parts = path.Split('/'); string current = parts[0];
        for (int i = 1; i < parts.Length; i++) { string next = current + "/" + parts[i]; if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]); current = next; }
    }
    static SpriteRenderer Picture(string name, Sprite sprite, Vector2 center, Vector2 size, Color color, string layer, int order, Transform parent)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false);
        var r = go.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.color = color; r.sortingLayerName = layer; r.sortingOrder = order;
        Vector3 bounds = sprite.bounds.size;
        var scale = new Vector3(size.x / bounds.x, size.y / bounds.y, 1);
        go.transform.localScale = scale;
        go.transform.localPosition = new Vector3(center.x, center.y, 0) - Vector3.Scale(sprite.bounds.center, scale);
        return r;
    }
    static SpriteRenderer Tiled(string name, Sprite sprite, Vector2 center, Vector2 size, Color color, string layer, int order, Transform parent)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = center;
        var r = go.AddComponent<SpriteRenderer>(); r.sprite = sprite; r.drawMode = SpriteDrawMode.Tiled; r.size = size;
        r.color = color; r.sortingLayerName = layer; r.sortingOrder = order; return r;
    }
    static void Solid(string name, Vector2 center, Vector2 size, Transform parent, int ground)
    {
        var r = Tiled(name, stone, center, size, new Color(.40f, .53f, .64f), "Ground", 2, parent);
        r.gameObject.layer = ground; var c = r.gameObject.AddComponent<BoxCollider2D>(); c.size = size;
    }
    static void Surface(string name, float x, float top, float width, float depth, Transform parent, int ground, bool suspended)
    {
        var group = Group(name, parent);
        var body = Tiled("Stone support", stone, new Vector2(x, top - depth * .5f), new Vector2(width, depth), new Color(.57f, .69f, .80f), "Ground", 3, group);
        body.gameObject.layer = ground; var box = body.gameObject.AddComponent<BoxCollider2D>(); box.size = new Vector2(width, depth);
        Tiled("Readable frost edge", frost, new Vector2(x, top - .065f), new Vector2(width, .13f), new Color(.9f, .98f, 1), "Ground", 8, group);
        Tiled("Dark lower trim", edge, new Vector2(x, top - depth + .07f), new Vector2(width, .14f), new Color(.25f, .33f, .43f), "Ground", 7, group);
        if (suspended)
        {
            Picture("Left cantilever", edge, new Vector2(x - width * .34f, top - depth - .35f), new Vector2(.18f, .7f), new Color(.25f, .35f, .44f), "Background", 9, group);
            Picture("Right cantilever", edge, new Vector2(x + width * .34f, top - depth - .35f), new Vector2(.18f, .7f), new Color(.25f, .35f, .44f), "Background", 9, group);
        }
    }
    static void BuildBackground(Transform parent)
    {
        // Layered bands provide a subtle upward lift while keeping every landing readable.
        for (int row = 0; row < 17; row++)
        {
            float t = row / 16f; var tint = Color.Lerp(new Color(.18f, .24f, .31f), new Color(.29f, .38f, .47f), t);
            Tiled("Masonry course " + row, stone, new Vector2(0, -6.5f + row), new Vector2(44, 1), tint, "Background", -20, parent);
            Picture("Recessed mortar " + row, plain, new Vector2(0, -7 + row), new Vector2(44, .035f), new Color(.45f, .57f, .62f), "Background", -18, parent);
        }
        foreach (float x in new[] {-20f, -11f, -2f, 7f, 20f})
        {
            Tiled("Recessed stone pier", edge, new Vector2(x, 1.5f), new Vector2(.7f, 15), new Color(.24f, .31f, .40f), "Background", -12, parent);
            Picture("Pier highlight", grey, new Vector2(x + .37f, 1.5f), new Vector2(.045f, 15), new Color(.38f, .51f, .61f, .25f), "Background", -11, parent);
        }
        foreach (float x in new[] {-16f, -3.5f, 11.2f})
        {
            Picture("Vault window surround", edge, new Vector2(x, 6.3f), new Vector2(3.4f, 4.4f), new Color(.21f, .30f, .39f), "Background", -8, parent);
            Picture("Blue night window", grey, new Vector2(x, 6.3f), new Vector2(2.65f, 3.65f), new Color(.14f, .26f, .42f), "Background", -7, parent);
            Picture("Window stone mullion", edge, new Vector2(x, 6.3f), new Vector2(.11f, 3.65f), new Color(.34f, .44f, .54f), "Background", -5, parent);
        }
        // A stepped pixel silhouette gives the moon its own shape without a new bitmap or borrowed artwork.
        for (int i = -5; i <= 5; i++)
        {
            float y = i * .18f; float width = Mathf.Sqrt(1.05f * 1.05f - y * y) * 2;
            Picture("Icy moon band " + i, grey, new Vector2(-3.5f, 7.1f + y), new Vector2(width, .185f), new Color(.84f, .94f, 1), "Background", -6, parent);
        }
        Picture("Upper cornice", edge, new Vector2(0, 9.8f), new Vector2(44, .4f), new Color(.55f, .70f, .80f), "Background", 0, parent);
    }
    static void Torch(Vector2 position, Transform parent, float phase)
    {
        var frames = AssetDatabase.LoadAllAssetsAtPath(Art + "Traps/Fire/On (16x32).png").OfType<Sprite>().Where(s => s.rect.y >= 16 && s.rect.width <= 16).OrderBy(s => s.rect.x).ToArray();
        if (frames.Length == 0) throw new InvalidOperationException("Existing fire animation frames are missing.");
        Picture("Lantern wall mount", edge, position + Vector2.down * .43f, new Vector2(.32f, .50f), new Color(.52f, .37f, .20f), "Background", 10, parent);
        var flame = Picture("Warm lantern flame", frames[0], position, new Vector2(.48f, .64f), Color.white, "Background", 11, parent);
        var animation = flame.gameObject.AddComponent<FrostworksTorch>(); animation.frames = frames; animation.phase = phase;
        var light = Group("Lantern pool", parent).gameObject.AddComponent<Light2D>(); light.transform.localPosition = position;
        light.lightType = Light2D.LightType.Point; light.color = new Color(1f, .62f, .27f); light.intensity = .45f;
        light.pointLightInnerRadius = .1f; light.pointLightOuterRadius = 2.6f;
    }
    static void ValidateJumps(Layout layout)
    {
        float g = 9.81f * 4.5f, jump = 14f, speed = 8f;
        float minMargin = float.MaxValue;
        for (int i = 0; i < layout.platforms.Length; i++)
        {
            var p = layout.platforms[i]; float previousTop = i == 0 ? -6 : layout.platforms[i - 1].top;
            float gap = i == 0 ? 0 : Mathf.Max(0, p.Left - layout.platforms[i - 1].Right);
            float rise = p.top - previousTop;
            float discriminant = jump * jump - 2 * g * rise;
            if (discriminant <= 0) throw new InvalidOperationException("Unreachable platform rise: " + p.name);
            float range = speed * (jump + Mathf.Sqrt(discriminant)) / g;
            float required = gap + 1.6f; // 0.8m safe takeoff and landing allowance at each edge.
            if (required >= range) throw new InvalidOperationException("Insufficient single-jump margin: " + p.name);
            layout.maximumRise = Mathf.Max(layout.maximumRise, rise); layout.maximumGap = Mathf.Max(layout.maximumGap, gap);
            minMargin = Mathf.Min(minMargin, range - required);
        }
        layout.minimumHorizontalJumpMargin = minMargin;
    }
}
#endif

