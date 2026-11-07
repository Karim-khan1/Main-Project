#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace ScrollerAssignment.Editor
{
    // Bounded local authoring commands for this assignment; no arbitrary code execution.
    [InitializeOnLoad]
    public static partial class ScrollerAssignmentTools
    {
        public const string Project = "C:/Users/MrDer/ScrollerSep2026";
        public const string Work = "C:/Users/MrDer/Documents/Codex/2026-09-06/computer-plugin-computer-use-openai-bundled-6/work/ScrollerAssignment20261106";
        [Serializable] public class Request { public string id, operation; }
        [Serializable] public class Result { public string id, operation, state, error, utc; public bool passed; }
        [Serializable] public class Item { public string name, path, id; public Vector3 position, scale; public string[] components; public bool active; public string sprite, spriteAsset; public Bounds bounds; public ColliderInfo[] colliders; }
        [Serializable] public class ColliderInfo { public bool enabled, trigger; public string type; public Bounds bounds; public Vector2 offset, size; public int layer; }
        [Serializable] public class Cell { public Vector3Int cell; public Vector3 world; public string tile; }
        [Serializable] public class Map { public string path; public Vector3 cellSize; public BoundsInt bounds; public Cell[] cells; public bool solid; }
        [Serializable] public class SceneData { public string path; public bool dirty; public Item[] items; public Map[] maps; }
        [Serializable] public class Inventory { public string version, activeScene; public bool playing, compiling; public SceneData[] scenes; }
        static double nextPoll;
        static ScrollerAssignmentTools() { if(Application.dataPath.Replace('\\','/')==Project+"/Assets"&&!File.Exists(Work+"/COMPLETE")){EditorApplication.update += Poll;EditorApplication.delayCall += InitialInventory;} EditorApplication.playModeStateChanged += TestPlayState; }
        static void TestPlayState(PlayModeStateChange state)
        {
            if(!SessionState.GetBool("ScrollerAssignment.TestPlay",false))return;
            if(state==PlayModeStateChange.EnteredPlayMode)Application.runInBackground=true;
            if(state==PlayModeStateChange.EnteredEditMode){Application.runInBackground=SessionState.GetBool("ScrollerAssignment.PreviousBackground",false);SessionState.SetBool("ScrollerAssignment.TestPlay",false);}
        }
        static void InitialInventory()
        {
            if (Application.dataPath.Replace('\\','/') != Project + "/Assets") return;
            Directory.CreateDirectory(Work + "/Reports");
            WriteInventory(Work + "/Reports/editor_initial.json", false);
        }
        static void Poll()
        {
            if(File.Exists(Work+"/COMPLETE")){EditorApplication.update-=Poll;return;}
            if (EditorApplication.timeSinceStartup < nextPoll || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            nextPoll = EditorApplication.timeSinceStartup + .5;
            if (Application.dataPath.Replace('\\','/') != Project + "/Assets") return;
            string path = Work + "/Requests/current.json";
            if (!File.Exists(path)) return;
            Request request;
            try { request = JsonUtility.FromJson<Request>(File.ReadAllText(path)); } catch { return; }
            if (request == null || string.IsNullOrEmpty(request.id) || !request.id.All(c => char.IsLetterOrDigit(c) || c == '_')) return;
            string report = Work + "/Reports/" + request.id + ".json";
            if (File.Exists(report)) return;
            var result = new Result { id = request.id, operation = request.operation, state = "running", utc = DateTime.UtcNow.ToString("o") };
            File.WriteAllText(report, JsonUtility.ToJson(result, true));
            try
            {
                switch (request.operation)
                {
                    case "Inventory": WriteInventory(Work + "/Reports/" + request.id + "_inventory.json", true); break;
                    case "SaveCurrent":
                        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Edit Mode required");
                        for (int i=0;i<SceneManager.sceneCount;i++) { var s=SceneManager.GetSceneAt(i); if(s.isDirty) { if(string.IsNullOrEmpty(s.path)) throw new InvalidOperationException("Untitled scene needs human selection"); if(!EditorSceneManager.SaveScene(s)) throw new IOException("Scene save failed"); } }
                        WriteInventory(Work + "/Reports/" + request.id + "_inventory.json", false); break;
                    case "PrepareUI": AssignmentUIBuilder.PrepareSharedCanvas(); break;
                    case "BuildIntro": AssignmentSceneBuilder.BuildIntro(); break;
                    case "BuildArena": AssignmentSceneBuilder.BuildArena(); break;
                    case "BuildFrostworks": AssignmentSceneBuilder.BuildFrost(); break;
                    case "RegisterScenes": AssignmentSceneBuilder.RegisterScenes(); break;
                    case "OpenIntro": AssignmentSceneBuilder.Open(AssignmentSceneBuilder.Intro); break;
                    case "OpenArena": AssignmentSceneBuilder.Open(AssignmentSceneBuilder.Arena); break;
                    case "OpenFrostworks": AssignmentSceneBuilder.Open(AssignmentSceneBuilder.Frost); break;
                    case "Play": if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Already playing"); SessionState.SetBool("ScrollerAssignment.PreviousBackground",Application.runInBackground);SessionState.SetBool("ScrollerAssignment.TestPlay",true);EditorApplication.EnterPlaymode(); break;
                    case "Stop": EditorApplication.ExitPlaymode(); break;
                    case "TestUI": File.WriteAllText(Work+"/Reports/"+request.id+"_checks.json",AssignmentUIBehaviourChecks.RunInPlayMode()); break;
                    case "TestCombat": ScrollerCombatChecks.Begin(Work+"/Reports/"+request.id+"_checks.json"); break;
                    case "TestCombatCourse": ScrollerCombatChecks.Begin(Work+"/Reports/"+request.id+"_checks.json",false); break;
                    case "TestFrostworks": FrostworksTraversalChecks.Begin(new string(request.id.Where(char.IsDigit).ToArray())); break;
                    case "CaptureGame": ScreenCapture.CaptureScreenshot(Work+"/Reports/"+request.id+".png"); break;
                    case "RuntimeStatus": AssignmentCourseChecks.Write(request.id); break;
                    case "UsePortal": AssignmentCourseChecks.UsePortal(request.id,true); break;
                    case "TestLockedGate": AssignmentCourseChecks.UsePortal(request.id,false); break;
                    case "DamageForTravel": AssignmentCourseChecks.DamageForTravel(); break;
                    case "HealForJumpCheck": AssignmentCourseChecks.HealForJumpCheck(); break;
                    case "FinalUIPolish": {var value=AssignmentFinalUIPolish.Apply();File.WriteAllText(Work+"/Reports/"+request.id+"_polish.json",value);if(!JsonUtility.FromJson<Result>(value).passed)throw new InvalidOperationException("UI polish validation failed; inspect receipt");break;}
                    case "FinalValidate": {var value=AssignmentFinalChecks.Run();File.WriteAllText(Work+"/Reports/"+request.id+"_validation.json",value);if(!JsonUtility.FromJson<Result>(value).passed)throw new InvalidOperationException("Saved scene validation failed; inspect receipt");break;}
                    case "ReusablePlayer": AssignmentFinalChecks.CreateReusablePlayer();break;
                    case "MoveToPortal": AssignmentFinalChecks.PlaceAtPortal();break;
                    case "StageFrostLighting": FrostworksLightingPolish.Stage();break;
                    case "CommitFrostLighting": FrostworksLightingPolish.Commit();break;
                    case "FixTorchFrames": AssignmentFinalChecks.FixTorchFrames();break;
                    case "PauseMenu": UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>().PauseGame();break;
                    case "OpenOptions": UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>().OpenSettings();break;
                    case "ResumeMenu": UnityEngine.Object.FindFirstObjectByType<PauseMenuUI>().ResumeGame();break;
                    case "TestUIInput": AssignmentUIInputChecks.Begin(Work+"/Reports/"+request.id+"_input_checks.json");break;
                    case "Finish": if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Stop Play before finishing");File.WriteAllText(Work+"/COMPLETE",DateTime.UtcNow.ToString("o"));EditorApplication.update-=Poll;break;
                    default: throw new InvalidOperationException("Unknown bounded assignment operation");
                }
                result.passed = true; result.state = "complete";
            }
            catch (Exception e) { result.error = e.ToString(); result.state = "failed"; Debug.LogError("Scroller assignment: " + e.Message); }
            result.utc = DateTime.UtcNow.ToString("o"); File.WriteAllText(report, JsonUtility.ToJson(result, true));
        }
        static string Hierarchy(Transform t) { string s=t.name; while(t.parent) {t=t.parent; s=t.name+"/"+s;} return s; }
        static SceneData Describe(Scene scene)
        {
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
            return new SceneData {
                path=scene.path, dirty=scene.isDirty,
                items=all.Select(t=> {var r=t.GetComponent<SpriteRenderer>();return new Item {name=t.name,path=Hierarchy(t),id=GlobalObjectId.GetGlobalObjectIdSlow(t.gameObject).ToString(),position=t.position,scale=t.lossyScale,components=t.GetComponents<Component>().Select(c=>c ? c.GetType().Name : "MISSING").ToArray(),active=t.gameObject.activeInHierarchy,sprite=r&&r.sprite?r.sprite.name:null,spriteAsset=r&&r.sprite?AssetDatabase.GetAssetPath(r.sprite):null,bounds=r?r.bounds:new Bounds(),colliders=t.GetComponents<Collider2D>().Select(c=>new ColliderInfo {enabled=c.enabled,trigger=c.isTrigger,type=c.GetType().Name,bounds=c.bounds,offset=c.offset,size=c is BoxCollider2D b?b.size:c is CapsuleCollider2D cap?cap.size:Vector2.zero,layer=c.gameObject.layer}).ToArray()};}).ToArray(),
                maps=all.Select(t=>t.GetComponent<Tilemap>()).Where(m=>m).Select(m=> {var cells=new List<Cell>();foreach(var p in m.cellBounds.allPositionsWithin)if(m.HasTile(p))cells.Add(new Cell {cell=p,world=m.GetCellCenterWorld(p),tile=m.GetTile(p).name});return new Map {path=Hierarchy(m.transform),cellSize=m.layoutGrid.cellSize,bounds=m.cellBounds,cells=cells.ToArray(),solid=m.GetComponent<Collider2D>()!=null};}).ToArray()
            };
        }
        static void WriteInventory(string output, bool includeSaved)
        {
            var scenes=new List<SceneData>();
            for(int i=0;i<SceneManager.sceneCount;i++)scenes.Add(Describe(SceneManager.GetSceneAt(i)));
            if(includeSaved && !EditorApplication.isPlayingOrWillChangePlaymode)
                foreach(var path in new[]{"Assets/Scenes/Intro_Truck.unity","Assets/Scenes/Level1.unity","Assets/Scenes/MainMenu.unity"})
                    if(!scenes.Any(s=>s.path==path)) {var preview=EditorSceneManager.OpenPreviewScene(path);try{scenes.Add(Describe(preview));}finally{EditorSceneManager.ClosePreviewScene(preview);}}
            var data=new Inventory {version=Application.unityVersion,activeScene=SceneManager.GetActiveScene().path,playing=EditorApplication.isPlaying,compiling=EditorApplication.isCompiling,scenes=scenes.ToArray()};
            File.WriteAllText(output,JsonUtility.ToJson(data,true));
        }
    }
}
#endif
