#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScrollerAssignment.Editor
{
    public static class AssignmentFinalUIPolish
    {
        private const string Project = "C:/Users/MrDer/ScrollerSep2026";
        private const string Output = "C:/Users/MrDer/Documents/Codex/2026-09-06/computer-plugin-computer-use-openai-bundled-6/work/ScrollerAssignment20261106/UI/FinalPolish01";
        private static readonly string[] Scenes = { "Assets/Scenes/Intro_Truck.unity", "Assets/Scenes/Level1.unity", "Assets/Scenes/Level2_Frostworks.unity" };
        [Serializable] private sealed class SceneResult { public string scene, before, after; public bool actorsPreserved, healthTextInWell; }
        [Serializable] private sealed class Report { public bool passed; public string error; public List<SceneResult> scenes = new List<SceneResult>(); public bool originalEditorSetupRestored; }

        public static string Apply()
        {
            if (Application.dataPath.Replace('\\', '/') != Project + "/Assets" || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("Idle ScrollerSep2026 Edit Mode required.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save current scene edits before polishing the shared UI.");
            var setup = EditorSceneManager.GetSceneManagerSetup();
            Directory.CreateDirectory(Output);
            var report = new Report();
            try
            {
                // Keep the original evidence if this idempotent operation is run again.
                foreach (string path in Scenes.Concat(new[] { AssignmentUIBuilder.SharedCanvasPath }))
                {
                    string backup = Output + "/Before_" + Path.GetFileName(path);
                    if (!File.Exists(backup)) File.Copy(Project + "/" + path, backup);
                    if (!File.Exists(backup + ".meta")) File.Copy(Project + "/" + path + ".meta", backup + ".meta");
                }
                AssignmentUIBuilder.PrepareSharedCanvas();
                foreach (string path in Scenes)
                {
                    var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    var player = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<PlayerLife2D>(true))
                        .Single(p => p.gameObject.activeInHierarchy && p.GetComponent<Player>() != null);
                    var beforeActors = ActorFingerprint(scene);
                    string before = Hash(Project + "/" + path);
                    var canvas = AssignmentUIBuilder.EnsureCanvas(scene, player);
                    var value = canvas.transform.Find("HUDPanel/HealthText") as RectTransform;
                    bool position = value != null && (value.anchoredPosition - new Vector2(44, -63)).sqrMagnitude < .0001f;
                    bool actors = beforeActors == ActorFingerprint(scene);
                    if (!position || !actors) throw new InvalidOperationException("UI polish changed an actor or failed to place the health value.");
                    Undo.FlushUndoRecordObjects();
                    if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save UI polish: " + path);
                    report.scenes.Add(new SceneResult { scene = path, before = before, after = Hash(Project + "/" + path), actorsPreserved = actors, healthTextInWell = position });
                }
                report.passed = report.scenes.Count == Scenes.Length;
            }
            catch (Exception error) { report.error = error.ToString(); }
            finally
            {
                if (Enumerable.Range(0, SceneManager.sceneCount).All(i => !SceneManager.GetSceneAt(i).isDirty))
                {
                    EditorSceneManager.RestoreSceneManagerSetup(setup);
                    report.originalEditorSetupRestored = true;
                }
                // A failure intentionally leaves any unsaved scene available for inspection.
                report.passed &= report.originalEditorSetupRestored;
                File.WriteAllText(Output + "/result.json", JsonUtility.ToJson(report, true));
            }
            return JsonUtility.ToJson(report, true);
        }

        private static string ActorFingerprint(Scene scene)
        {
            var text = new StringBuilder();
            foreach (var t in scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>(true))
                         .Where(t => t.GetComponentInParent<Canvas>(true) == null && t.GetComponentInParent<UnityEngine.EventSystems.EventSystem>(true) == null)
                         .OrderBy(t => GlobalObjectId.GetGlobalObjectIdSlow(t).ToString()))
            {
                text.Append(GlobalObjectId.GetGlobalObjectIdSlow(t)).Append('|').Append(t.name).Append('|');
                text.Append(t.localPosition.ToString("R")).Append('|').Append(t.localRotation.ToString("R")).Append('|').Append(t.localScale.ToString("R"));
                text.Append('|').Append(t.gameObject.activeSelf).Append('|').Append(t.gameObject.layer).Append('|');
                foreach (var c in t.GetComponents<Component>()) text.Append(c == null ? "Missing" : c.GetType().FullName).Append(';');
                text.AppendLine();
            }
            return text.ToString();
        }
        private static string Hash(string path)
        {
            using (var input = File.OpenRead(path)) using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(input)).Replace("-", "").ToLowerInvariant();
        }
    }
}
#endif
