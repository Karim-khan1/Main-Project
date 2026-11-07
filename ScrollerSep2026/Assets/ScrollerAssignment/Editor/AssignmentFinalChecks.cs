#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;

namespace ScrollerAssignment.Editor
{
    public static class AssignmentFinalChecks
    {
        [Serializable] public class Row { public string scene;public bool passed;public int players,healthOwners,canvases,eventSystems,enemies,portals,missingScripts; }
        [Serializable] public class Report { public bool passed;public string error;public Row[] scenes;public string[] buildScenes;public string reusablePlayer; }
        static readonly string[] Paths={AssignmentSceneBuilder.Intro,AssignmentSceneBuilder.Arena,AssignmentSceneBuilder.Frost};
        public static string Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save current edits first");
            var setup=EditorSceneManager.GetSceneManagerSetup();var result=new Report();var rows=new List<Row>();
            try
            {
                foreach(var path in Paths)
                {
                    var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
                    var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToArray();
                    var actors=all.Where(t=>t.gameObject.activeInHierarchy).ToArray();
                    var p=actors.Select(t=>t.GetComponent<Player>()).Where(c=>c).ToArray();
                    var lives=actors.Select(t=>t.GetComponent<PlayerLife2D>()).Where(c=>c).ToArray();
                    var ui=actors.Select(t=>t.GetComponent<PlayerLifeUI>()).Where(c=>c).ToArray();
                    var bars=actors.Select(t=>t.GetComponent<HealthBar>()).Where(c=>c).ToArray();
                    var menus=actors.Select(t=>t.GetComponent<PauseMenuUI>()).Where(c=>c).ToArray();
                    var portals=actors.Select(t=>t.GetComponent<ScenePortal2D>()).Where(c=>c).ToArray();
                    var row=new Row {scene=path,players=p.Length,healthOwners=lives.Length,canvases=ui.Length,eventSystems=actors.Count(t=>t.GetComponent<EventSystem>()),enemies=actors.Count(t=>t.GetComponent<StompEnemy2D>()),portals=portals.Length,missingScripts=all.Sum(t=>t.GetComponents<Component>().Count(c=>c==null))};
                    int expectedEnemies=path==AssignmentSceneBuilder.Arena?4:0;
                    row.passed=row.players==1&&row.healthOwners==1&&row.canvases==1&&row.eventSystems==1&&row.portals==1&&row.enemies==expectedEnemies&&row.missingScripts==0&&bars.Length==1&&menus.Length==1&&bars[0].FillImage&&bars[0].Player==lives[0]&&p[0].GetComponent<PlayerLife2D>()==lives[0];
                    rows.Add(row);if(!row.passed)throw new InvalidOperationException("Saved scene validation failed: "+path);
                    string target=path==AssignmentSceneBuilder.Intro?"Level1":path==AssignmentSceneBuilder.Arena?"Level2_Frostworks":"MainMenu";
                    if(portals[0].destinationScene!=target)throw new InvalidOperationException("Wrong portal destination");
                    if(path==AssignmentSceneBuilder.Arena&&(!portals[0].encounter||portals[0].encounter.TotalCount!=4))throw new InvalidOperationException("Four-enemy gate missing");
                    if(path==AssignmentSceneBuilder.Frost)
                    {
                        var torches=actors.Select(t=>t.GetComponent<FrostworksTorch>()).Where(t=>t).ToArray();
                        if(torches.Length!=5||torches.Any(t=>t.frames.Length!=3||t.frames.Any(f=>!f||f.rect.y<16||f.rect.width>16)))throw new InvalidOperationException("Torch animation includes non-flame slices");
                    }
                    var canvas=ui[0].GetComponent<Canvas>();if(canvas.GetComponents<GameSaveUI>().Length!=1||canvas.GetComponents<GameSettingsUI>().Length!=1)throw new InvalidOperationException("Duplicate menu handlers remain");
                    if(scene.isDirty)throw new InvalidOperationException("Read-only audit changed scene");
                }
                result.buildScenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray();
                if(!result.buildScenes.SequenceEqual(new[]{"Assets/Scenes/MainMenu.unity",Paths[0],Paths[1],Paths[2]}))throw new InvalidOperationException("Unexpected course build order");
                result.passed=true;
            }
            catch(Exception e){result.error=e.ToString();}
            finally {result.scenes=rows.ToArray();EditorSceneManager.RestoreSceneManagerSetup(setup);}
            return JsonUtility.ToJson(result,true);
        }
        public static void CreateReusablePlayer()
        {
            const string target="Assets/ScrollerAssignment/Prefabs/FrogGameplay.prefab";
            if(AssetDatabase.LoadAssetAtPath<GameObject>(target))return;
            Directory.CreateDirectory(Application.dataPath+"/ScrollerAssignment/Prefabs");
            var contents=PrefabUtility.LoadPrefabContents("Assets/Prefabs/Player.prefab");
            try {contents.name="FrogGameplay";if(!contents.GetComponent<PlayerLife2D>())contents.AddComponent<PlayerLife2D>();PrefabUtility.SaveAsPrefabAsset(contents,target);}
            finally{PrefabUtility.UnloadPrefabContents(contents);}
        }
        public static void PlaceAtPortal()
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
            var p=UnityEngine.Object.FindFirstObjectByType<Player>();var gate=UnityEngine.Object.FindFirstObjectByType<ScenePortal2D>();
            if(!p||!gate)throw new InvalidOperationException("Player and portal required");
            var rb=p.GetComponent<Rigidbody2D>();rb.position=gate.transform.position;p.transform.position=gate.transform.position;rb.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
        }
        public static void FixTorchFrames()
        {
            var scene=AssignmentSceneBuilder.Open(AssignmentSceneBuilder.Frost);
            var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/Imported Assets/Pixel Adventure/Traps/Fire/On (16x32).png").OfType<Sprite>().Where(s=>s.rect.y>=16&&s.rect.width<=16).OrderBy(s=>s.rect.x).ToArray();
            if(frames.Length!=3)throw new InvalidOperationException("Expected three flame-only sprite slices");
            var torches=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<FrostworksTorch>(true)).ToArray();
            if(torches.Length!=5)throw new InvalidOperationException("Expected five Frostworks torches");
            string backup=ScrollerAssignmentTools.Work+"/Backups/BeforeTorchFrameFix.unity";if(!File.Exists(backup))File.Copy(ScrollerAssignmentTools.Project+"/"+scene.path,backup);
            foreach(var torch in torches)
            {
                torch.frames=frames;var visual=torch.GetComponent<SpriteRenderer>();visual.sprite=frames[0];
                torch.transform.localScale=new Vector3(.48f/frames[0].bounds.size.x,.64f/frames[0].bounds.size.y,1);
                EditorUtility.SetDirty(torch);EditorUtility.SetDirty(visual);
            }
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save torch frame correction");
        }
    }
}
#endif
