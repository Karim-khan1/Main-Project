#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

/// <summary>Material-only preview for Frostworks masonry; the caller reviews before committing.</summary>
public static class FrostworksLightingPolish
{
    const string Project = "C:/Users/MrDer/ScrollerSep2026";
    const string Output = "C:/Users/MrDer/Documents/Codex/2026-09-06/computer-plugin-computer-use-openai-bundled-6/work/ScrollerAssignment20261106/Reports/FrostworksLightingPolish01";
    const string MaterialPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat";
    [Serializable] public sealed class Change
    {
        public string id, name, previousMaterial, previousShader, sortingLayer;
    }
    [Serializable] public sealed class Lamp
    {
        public string name, type;
        public float intensity, outerRadius, x, y;
        public Color color;
        public int[] sortingLayers;
    }
    [Serializable] public sealed class Receipt
    {
        public bool staged, saved, geometryAndCollidersPreserved, lightingUnchanged;
        public string scene, sceneBefore, sceneAfter, geometrySignature, lightingSignature, material, shader, utc;
        public Change[] changes;
        public Lamp[] lights;
        public string[] keptUnlit;
    }
    static void Need(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    static string HashBytes(byte[] bytes) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", "").ToLowerInvariant(); }
    static string FileHash(string path) { using (var h = SHA256.Create()) using (var f = File.OpenRead(path)) return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant(); }
    static string Id(UnityEngine.Object o) => o ? GlobalObjectId.GetGlobalObjectIdSlow(o).ToString() : "null";
    static bool Owned(Transform t) => (t.gameObject.hideFlags & HideFlags.DontSave) == 0;
    static Scene Current()
    {
        Need(Application.dataPath.Replace('\\', '/') == Project + "/Assets", "ScrollerSep2026 only.");
        Need(!Application.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode && !EditorApplication.isCompiling && !EditorApplication.isUpdating, "Idle Edit Mode required.");
        var scene = SceneManager.GetActiveScene(); Need(scene.name == "Level2_Frostworks" && scene.isLoaded && SceneManager.sceneCount == 1 && File.Exists(Project + "/" + scene.path), "Saved Frostworks scene alone required.");
        return scene;
    }
    static string Geometry(Scene scene)
    {
        var text = new StringBuilder();
        foreach (var t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Where(Owned).Where(t => t.GetComponentInParent<Canvas>(true) == null && t.GetComponentInParent<UnityEngine.EventSystems.EventSystem>(true) == null).OrderBy(Id))
        {
            text.Append(Id(t)).Append('|').Append(Id(t.parent)).Append('|').Append(t.name).Append('|').Append(t.localPosition.ToString("R")).Append('|').Append(t.localRotation.ToString("R")).Append('|').Append(t.localScale.ToString("R")).Append('|').Append(t.gameObject.activeSelf).Append('|').Append(t.gameObject.layer);
            var sr = t.GetComponent<SpriteRenderer>();
            if (sr) text.Append('|').Append(Id(sr.sprite)).Append('|').Append(sr.color.ToString()).Append('|').Append(sr.size.ToString("R")).Append('|').Append(sr.sortingLayerID).Append('|').Append(sr.sortingOrder).Append('|').Append(sr.enabled).Append('|').Append(sr.drawMode);
            foreach (var box in t.GetComponents<BoxCollider2D>()) text.Append('|').Append(Id(box)).Append('|').Append(box.size.ToString("R")).Append('|').Append(box.offset.ToString("R")).Append('|').Append(box.enabled).Append('|').Append(box.isTrigger);
            foreach (var capsule in t.GetComponents<CapsuleCollider2D>()) text.Append('|').Append(Id(capsule)).Append('|').Append(capsule.size.ToString("R")).Append('|').Append(capsule.offset.ToString("R")).Append('|').Append(capsule.enabled).Append('|').Append(capsule.isTrigger);
            foreach (var rb in t.GetComponents<Rigidbody2D>()) text.Append('|').Append(Id(rb)).Append('|').Append(rb.gravityScale.ToString("R")).Append('|').Append(rb.mass.ToString("R")).Append('|').Append(rb.constraints).Append('|').Append(rb.bodyType);
            text.AppendLine();
        }
        return HashBytes(Encoding.UTF8.GetBytes(text.ToString()));
    }
    static Lamp[] Lamps(Scene scene) => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light2D>(true)).OrderBy(Id).Select(l => new Lamp { name = l.name, type = l.lightType.ToString(), intensity = l.intensity, outerRadius = l.pointLightOuterRadius, x = l.transform.position.x, y = l.transform.position.y, color = l.color, sortingLayers = l.targetSortingLayers.ToArray() }).ToArray();
    static string LightSignature(Lamp[] lamps) => string.Join("\n", lamps.Select(JsonUtility.ToJson));
    static bool Stone(SpriteRenderer r)
    {
        string n = r.name;
        return n == "Stone support" || n == "West boundary" || n == "East boundary" || n == "Upper vault" || n == "Dark lower trim" || n == "Left cantilever" || n == "Right cantilever" || n.StartsWith("Masonry course ", StringComparison.Ordinal) || n.StartsWith("Recessed mortar ", StringComparison.Ordinal) || n == "Recessed stone pier" || n == "Vault window surround" || n == "Window stone mullion" || n == "Upper cornice" || n == "Lantern wall mount";
    }
    public static string Stage()
    {
        var scene = Current(); Need(!scene.isDirty, "Save current edits before the bounded material preview.");
        Need(!Directory.Exists(Output), "Preserve previous lighting review evidence; do not stage twice.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        Need(material && material.shader && material.shader.name == "Universal Render Pipeline/2D/Sprite-Lit-Default", "Verified installed URP 2D lit material required.");
        var root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true)).Single(t => t.name == "Frostworks Geometry");
        var all = root.GetComponentsInChildren<SpriteRenderer>(true); var targets = all.Where(Stone).ToArray();
        Need(targets.Length >= 70 && targets.Length <= 95, "Unexpected Frostworks masonry inventory.");
        var lamps = Lamps(scene); Need(lamps.Count(l => l.type == "Point") == 5 && lamps.Count(l => l.type == "Global") == 1, "Expected five torch lights and one global light.");
        int background = SortingLayer.NameToID("Background"), ground = SortingLayer.NameToID("Ground");
        Need(lamps.All(l => l.sortingLayers.Contains(background) && l.sortingLayers.Contains(ground)), "Lights must already include masonry sorting layers.");
        string geometry = Geometry(scene), lights = LightSignature(lamps);
        Directory.CreateDirectory(Output); File.Copy(Project + "/" + scene.path, Output + "/Before.unity"); File.Copy(Project + "/" + scene.path + ".meta", Output + "/Before.unity.meta");
        var receipt = new Receipt { scene = scene.path, sceneBefore = FileHash(Project + "/" + scene.path), geometrySignature = geometry, lightingSignature = lights, material = MaterialPath, shader = material.shader.name, lights = lamps, utc = DateTime.UtcNow.ToString("o"), changes = targets.Select(r => new Change { id = Id(r), name = r.name, previousMaterial = r.sharedMaterial ? r.sharedMaterial.name : null, previousShader = r.sharedMaterial && r.sharedMaterial.shader ? r.sharedMaterial.shader.name : null, sortingLayer = r.sortingLayerName }).ToArray(), keptUnlit = all.Except(targets).Select(r => r.name).ToArray() };
        Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Frostworks warm torch spill material preview");
        try
        {
            foreach (var r in targets) { Undo.RecordObject(r, "Let Frostworks masonry receive torch light"); r.sharedMaterial = material; EditorUtility.SetDirty(r); }
            Need(Geometry(scene) == geometry && LightSignature(Lamps(scene)) == lights, "Material-only stage changed geometry or light settings.");
            Undo.FlushUndoRecordObjects(); Undo.CollapseUndoOperations(undo); EditorSceneManager.MarkSceneDirty(scene);
            receipt.staged = true; receipt.geometryAndCollidersPreserved = true; receipt.lightingUnchanged = true;
            File.WriteAllText(Output + "/stage.json", JsonUtility.ToJson(receipt, true)); SceneView.RepaintAll(); return Output + "/stage.json";
        }
        catch { Undo.RevertAllDownToGroup(undo); throw; }
    }
    public static string Commit()
    {
        var scene = Current(); var receipt = JsonUtility.FromJson<Receipt>(File.ReadAllText(Output + "/stage.json"));
        Need(receipt.staged && scene.path == receipt.scene && FileHash(Project + "/" + scene.path) == receipt.sceneBefore, "Review must still refer to the exact original saved scene.");
        Need(Geometry(scene) == receipt.geometrySignature && LightSignature(Lamps(scene)) == receipt.lightingSignature, "Geometry/light settings changed during review; inspect before saving.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        foreach (var row in receipt.changes) { Need(GlobalObjectId.TryParse(row.id, out var id), "Invalid renderer identity."); var r = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(id) as SpriteRenderer; Need(r && r.sharedMaterial == material, "A staged material differs."); }
        Need(EditorSceneManager.SaveScene(scene), "Frostworks scene save failed."); receipt.saved = true; receipt.sceneAfter = FileHash(Project + "/" + scene.path); receipt.utc = DateTime.UtcNow.ToString("o");
        File.WriteAllText(Output + "/committed.json", JsonUtility.ToJson(receipt, true)); return Output + "/committed.json";
    }
}
#endif


