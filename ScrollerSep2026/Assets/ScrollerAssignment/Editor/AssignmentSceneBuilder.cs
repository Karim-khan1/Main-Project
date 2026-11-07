#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering.Universal;
using UnityEditor;
using UnityEditor.SceneManagement;
using TMPro;

namespace ScrollerAssignment.Editor
{
    public static class AssignmentSceneBuilder
    {
        public const string Intro="Assets/Scenes/Intro_Truck.unity", Arena="Assets/Scenes/Level1.unity", Frost="Assets/Scenes/Level2_Frostworks.unity";
        const string Art="Assets/Imported Assets/Pixel Adventure/";
        public static Scene Open(string path)
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Edit Mode required");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save existing edits first");
            return EditorSceneManager.OpenScene(path,OpenSceneMode.Single);
        }
        static GameObject Root(Scene scene)
        {
            if(scene.GetRootGameObjects().Any(g=>g.name=="Assignment Setup"))throw new InvalidOperationException("This scene is already integrated; inspect rather than duplicate");
            return new GameObject("Assignment Setup");
        }
        static PlayerLife2D Life(Scene scene)
        {
            var player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Player>(true)).Single(p=>p.gameObject.activeInHierarchy);
            var life=player.GetComponent<PlayerLife2D>();if(!life)life=player.gameObject.AddComponent<PlayerLife2D>();
            foreach(var other in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<PlayerLife2D>(true)).Where(p=>p!=life))
                if(other.name.StartsWith("PlayerPlaceHolder",StringComparison.Ordinal))other.gameObject.SetActive(false);
                else throw new InvalidOperationException("Unexpected second health owner: "+other.name);
            var lights=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Light2D>(true)).Where(l=>l.isActiveAndEnabled&&l.lightType==Light2D.LightType.Global).ToArray();
            foreach(var extra in lights.Skip(1))extra.enabled=false;
            return life;
        }
        static Sprite[] Frames(string relative)=>AssetDatabase.LoadAllAssetsAtPath(Art+relative).OfType<Sprite>().OrderBy(s=>s.rect.x).ToArray();
        static TMP_FontAsset Font()=>TMP_Settings.defaultFontAsset;
        static TextMeshPro Label(Transform parent,string name,Vector3 position,string text,float size)
        {
            var g=new GameObject(name,typeof(TextMeshPro));g.transform.SetParent(parent,false);g.transform.position=position;
            var label=g.GetComponent<TextMeshPro>();label.font=Font();label.text=text;label.fontSize=size;label.alignment=TextAlignmentOptions.Center;label.color=new Color(1,.94f,.70f);label.sortingOrder=100;
            label.GetComponent<MeshRenderer>().sortingLayerName="Items";label.rectTransform.sizeDelta=new Vector2(6f,1.2f);return label;
        }
        static ScenePortal2D Portal(Transform parent,Vector3 position,Vector2 size,string destination,string label,bool visibleMarker)
        {
            var go=new GameObject("Exit | "+label,typeof(BoxCollider2D),typeof(ScenePortal2D));go.transform.SetParent(parent,false);go.transform.position=position;
            var box=go.GetComponent<BoxCollider2D>();box.isTrigger=true;box.size=size;
            var portal=go.GetComponent<ScenePortal2D>();portal.destinationScene=destination;portal.destinationLabel=label;
            portal.prompt=Label(go.transform,"Interaction",position+Vector3.up*(size.y*.5f+.35f),"E  "+label,3.3f);portal.prompt.gameObject.SetActive(false);
            if(visibleMarker)
            {
                var art=new GameObject("Beacon",typeof(SpriteRenderer));art.transform.SetParent(go.transform,false);art.transform.localPosition=Vector3.down*.35f;
                var sr=art.GetComponent<SpriteRenderer>();sr.sprite=Frames("Items/Checkpoints/End/End (Idle).png").First();sr.sortingLayerName="Items";sr.sortingOrder=8;art.transform.localScale=Vector3.one*2.6f;portal.marker=sr;
            }
            return portal;
        }
        static AssignmentScene2D Setup(Scene scene,GameObject root,PlayerLife2D life,float fall)
        {
            var state=root.AddComponent<AssignmentScene2D>();state.player=life;state.fallLimit=fall;
            var canvas=AssignmentUIBuilder.EnsureCanvas(scene,life);
            return state;
        }
        static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);Undo.FlushUndoRecordObjects();
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Scene save failed");
        }
        public static void BuildIntro()
        {
            var scene=Open(Intro);var root=Root(scene);var life=Life(scene);Setup(scene,root,life,-29f);
            Portal(root.transform,new Vector3(7.1f,-21.4f,0),new Vector2(3.4f,3f),"Level1","Enter the cavern",false);
            Save(scene);
        }
        public static void BuildArena()
        {
            var scene=Open(Arena);var root=Root(scene);var life=Life(scene);var state=Setup(scene,root,life,-18);
            var group=new GameObject("Four cavern guardians");group.transform.SetParent(root.transform,false);
            var positions=new[]{new Vector2(-5.5f,-4),new Vector2(-10,1),new Vector2(10,1),new Vector2(2.5f,3)};
            var bounds=new[]{new Vector2(-7.5f,-3),new Vector2(-12.9f,-5.1f),new Vector2(8,12.9f),new Vector2(1.75f,3.25f)};
            var enemies=new StompEnemy2D[4];
            var moving=Frames("Enemies/Slime/Idle-Run (44x30).png");var hit=Frames("Enemies/Slime/Hit (44x30).png");
            if(moving.Length<2||hit.Length<1)throw new InvalidOperationException("Existing slime animation is missing");
            for(int i=0;i<4;i++)
            {
                var go=new GameObject("Slime "+(i+1),typeof(Rigidbody2D),typeof(BoxCollider2D),typeof(StompEnemy2D));go.transform.SetParent(group.transform,false);go.transform.position=positions[i];
                var rb=go.GetComponent<Rigidbody2D>();rb.bodyType=RigidbodyType2D.Kinematic;rb.gravityScale=0;rb.constraints=RigidbodyConstraints2D.FreezeRotation;
                var box=go.GetComponent<BoxCollider2D>();box.size=new Vector2(1.25f,.94f);box.offset=new Vector2(0,.47f);
                var art=new GameObject("Animated slime",typeof(SpriteRenderer));art.transform.SetParent(go.transform,false);art.transform.localPosition=new Vector3(0,.6f,0);art.transform.localScale=Vector3.one*4;
                var sr=art.GetComponent<SpriteRenderer>();sr.sortingLayerName="Enemy";sr.sortingOrder=2;
                var enemy=go.GetComponent<StompEnemy2D>();enemy.Configure(sr,moving,hit,bounds[i].x,bounds[i].y,i==3?.65f:1.05f,new Color(.64f,1f,.91f));enemies[i]=enemy;
            }
            state.encounter=group.AddComponent<EnemyEncounter2D>();state.encounter.Configure(enemies);
            var gate=Portal(root.transform,new Vector3(-7.1f,6.95f,0),new Vector2(1.6f,2.2f),"Level2_Frostworks","Enter Frostworks",true);gate.encounter=state.encounter;
            var canvas=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Canvas>(true)).Single(c=>c.GetComponent<PlayerLifeUI>());
            var counter=new GameObject("Enemy progress",typeof(RectTransform),typeof(TextMeshProUGUI));counter.transform.SetParent(canvas.transform,false);var text=counter.GetComponent<TextMeshProUGUI>();text.font=Font();text.fontSize=25;text.color=new Color(1,.9f,.6f);text.alignment=TextAlignmentOptions.Right;text.raycastTarget=false;text.text="Enemies  0 / 4";var rect=text.rectTransform;rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(1,1);rect.anchoredPosition=new Vector2(-36,-35);rect.sizeDelta=new Vector2(300,45);state.enemyCount=text;
            Save(scene);
        }
        public static void BuildFrost()
        {
            if(File.Exists(ProjectPath(Frost)))throw new InvalidOperationException("Third scene already exists; preserve it");
            for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save current scene first");
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);var root=new GameObject("Assignment Setup");var layout=ScrollerFrostworksBuilder.BuildLevelGeometry(root);
            var player=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Player.prefab"),scene);player.transform.position=layout.spawn;player.name="Player";
            var life=Life(scene);Setup(scene,root,life,layout.fallResetY);
            var camGO=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener),typeof(UniversalAdditionalCameraData),typeof(FrostworksCamera));camGO.tag="MainCamera";
            var cam=camGO.GetComponent<Camera>();cam.orthographic=true;cam.orthographicSize=layout.cameraOrthographicSize;cam.backgroundColor=new Color(.035f,.055f,.09f);cam.clearFlags=CameraClearFlags.SolidColor;camGO.transform.position=new Vector3(layout.spawn.x,0,-10);
            var follow=camGO.GetComponent<FrostworksCamera>();follow.target=player.transform;follow.worldBounds=layout.cameraBounds;
            var lightGO=new GameObject("Global Light 2D",typeof(Light2D));var light=lightGO.GetComponent<Light2D>();light.lightType=Light2D.LightType.Global;light.intensity=.85f;light.color=new Color(.7f,.83f,1f);
            Portal(root.transform,layout.exit,new Vector2(2f,2.2f),"MainMenu","Finish the course",false);
            var checkpoint=new GameObject("Midway checkpoint",typeof(BoxCollider2D),typeof(AssignmentCheckpoint2D));checkpoint.transform.SetParent(root.transform,false);checkpoint.transform.position=layout.checkpoint;checkpoint.GetComponent<BoxCollider2D>().size=new Vector2(2.4f,2);checkpoint.GetComponent<BoxCollider2D>().isTrigger=true;
            var cp=checkpoint.GetComponent<AssignmentCheckpoint2D>();cp.spawn=checkpoint.transform;
            EditorSceneManager.SaveScene(scene,Frost);File.WriteAllText(ScrollerAssignmentTools.Work+"/Reports/frostworks_layout.json",JsonUtility.ToJson(layout,true));
        }
        static string ProjectPath(string asset)=>ScrollerAssignmentTools.Project+"/"+asset;
        public static void RegisterScenes()
        {
            var scene=Open("Assets/Scenes/MainMenu.unity");var menu=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<UI_MainMenu>(true)).Single();menu.sceneName="Intro_Truck";Save(scene);
            EditorBuildSettings.scenes=new[]{"Assets/Scenes/MainMenu.unity",Intro,Arena,Frost}.Select(p=>new EditorBuildSettingsScene(p,true)).ToArray();
            AssetDatabase.SaveAssets();Open(Arena);
        }
    }
}
#endif

