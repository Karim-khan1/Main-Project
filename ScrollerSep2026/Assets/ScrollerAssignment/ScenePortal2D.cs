using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace ScrollerAssignment
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class ScenePortal2D : MonoBehaviour
    {
        public string destinationScene;
        public string destinationLabel;
        public EnemyEncounter2D encounter;
        public TMP_Text prompt;
        public SpriteRenderer marker;
        public Color readyColor = new Color(.45f,.95f,1f);
        public Color lockedColor = new Color(.75f,.38f,.24f);
        BoxCollider2D area;
        PlayerLife2D visitor;
        public bool IsUnlocked => encounter == null || encounter.IsCleared;
        public bool IsInRange(PlayerLife2D player)
        {
            if (!player || !area) return false;
            var body = player.GetComponent<Collider2D>();
            return body && area.bounds.Intersects(body.bounds);
        }
        void Awake() { area=GetComponent<BoxCollider2D>(); area.isTrigger=true; Refresh(); }
        void OnTriggerEnter2D(Collider2D other) { var life=other.GetComponentInParent<PlayerLife2D>(); if(life && life.GetComponent<Player>()) visitor=life; }
        void OnTriggerExit2D(Collider2D other) { if(visitor && other.GetComponentInParent<PlayerLife2D>()==visitor) visitor=null; }
        void Update()
        {
            Refresh();
            if(visitor && (Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.F))) TryUse(visitor);
        }
        void Refresh()
        {
            if(marker) marker.color=IsUnlocked?readyColor:lockedColor;
            if(!prompt) return;
            bool near=visitor && !visitor.IsDead && IsInRange(visitor);
            prompt.gameObject.SetActive(near);
            if(near) prompt.text=IsUnlocked?"E  "+destinationLabel:encounter.RemainingCount+" enemies left";
        }
        public bool TryUse(PlayerLife2D player)
        {
            if(!player || player.IsDead || !IsInRange(player) || !IsUnlocked || PauseMenuUI.IsAnyMenuOpen || Time.timeScale<=0 || AssignmentTravel.IsLoading) return false;
            if(!Application.CanStreamedLevelBeLoaded(destinationScene)) {Debug.LogError("Portal destination is not registered: "+destinationScene);return false;}
            PlayerProgress.CompleteStage(gameObject.scene.name);
            AssignmentTravel.Load(destinationScene,player.CurrentHealth);
            return true;
        }
    }

    public static class AssignmentTravel
    {
        public static bool IsLoading {get;private set;}
        static int carriedHealth=-1;
        static string target;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            SceneManager.sceneLoaded-=OnLoaded;
            SceneManager.sceneLoaded+=OnLoaded;
            IsLoading=false;carriedHealth=-1;target=null;
        }
        public static void Load(string scene, int health=-1)
        {
            if(IsLoading)return;
            target=scene;carriedHealth=health;IsLoading=true;Time.timeScale=1;
            try { if(SceneManager.LoadSceneAsync(scene,LoadSceneMode.Single)==null)throw new InvalidOperationException("Scene load did not start: "+scene); }
            catch {IsLoading=false;target=null;carriedHealth=-1;throw;}
        }
        static void OnLoaded(Scene scene,LoadSceneMode mode)
        {
            if(!IsLoading || scene.name!=target)return;
            if(carriedHealth>0)
            {
                foreach(var root in scene.GetRootGameObjects())
                {
                    var p=root.GetComponentInChildren<PlayerLife2D>();
                    if(p && p.GetComponent<Player>()){p.RestoreFromSave(carriedHealth,p.transform.position);break;}
                }
            }
            IsLoading=false;carriedHealth=-1;target=null;
        }
    }
}
