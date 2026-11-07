#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScrollerAssignment.Editor
{
    public static class AssignmentCourseChecks
    {
        [Serializable] public class Status
        {
            public bool playing, loading, paused, playerAlive, gateUnlocked, destinationRegistered, attempted, accepted;
            public string scene, destination;
            public int health, maxHealth, activeHealthOwners, canvases, enemies, remaining;
            public Vector3 playerPosition, gatePosition;
        }
        public static Status Read()
        {
            var lives=UnityEngine.Object.FindObjectsByType<PlayerLife2D>(FindObjectsSortMode.None);
            var p=lives.SingleOrDefault(l=>l.GetComponent<Player>());
            var portal=UnityEngine.Object.FindFirstObjectByType<ScenePortal2D>();
            var encounter=UnityEngine.Object.FindFirstObjectByType<EnemyEncounter2D>();
            return new Status {playing=Application.isPlaying,scene=SceneManager.GetActiveScene().path,loading=AssignmentTravel.IsLoading,paused=PauseMenuUI.IsAnyMenuOpen,
                playerAlive=p&&!p.IsDead,health=p?p.CurrentHealth:0,maxHealth=p?p.MaxHealth:0,activeHealthOwners=lives.Length,
                canvases=UnityEngine.Object.FindObjectsByType<PlayerLifeUI>(FindObjectsSortMode.None).Length,enemies=encounter?encounter.TotalCount:0,remaining=encounter?encounter.RemainingCount:0,
                gateUnlocked=portal&&portal.IsUnlocked,destination=portal?portal.destinationScene:null,destinationRegistered=portal&&Application.CanStreamedLevelBeLoaded(portal.destinationScene),
                playerPosition=p?p.transform.position:Vector3.zero,gatePosition=portal?portal.transform.position:Vector3.zero};
        }
        public static void Write(string id) => File.WriteAllText(ScrollerAssignmentTools.Work+"/Reports/"+id+"_runtime.json",JsonUtility.ToJson(Read(),true));
        public static void UsePortal(string id,bool expected)
        {
            if(!Application.isPlaying)throw new InvalidOperationException("Play Mode required");
            var life=UnityEngine.Object.FindObjectsByType<PlayerLife2D>(FindObjectsSortMode.None).Single(l=>l.GetComponent<Player>());
            var portal=UnityEngine.Object.FindFirstObjectByType<ScenePortal2D>();if(!portal)throw new InvalidOperationException("No course portal");
            var controller=life.GetComponent<Player>();controller.SetTestInput(0,0,false);
            var rb=life.GetComponent<Rigidbody2D>();rb.position=portal.transform.position;life.transform.position=portal.transform.position;rb.linearVelocity=Vector2.zero;Physics2D.SyncTransforms();
            var result=Read();result.attempted=true;result.accepted=portal.TryUse(life);controller.ClearTestInput();
            File.WriteAllText(ScrollerAssignmentTools.Work+"/Reports/"+id+"_travel.json",JsonUtility.ToJson(result,true));
            if(result.accepted!=expected)throw new InvalidOperationException("Portal admission did not match expected gate state");
        }
        public static void DamageForTravel()
        {
            var life=UnityEngine.Object.FindFirstObjectByType<PlayerLife2D>();
            if(!Application.isPlaying||!life||!life.TryTakeDamage(2))throw new InvalidOperationException("Fresh travel damage check required");
        }
        public static void HealForJumpCheck()
        {
            var life=UnityEngine.Object.FindFirstObjectByType<PlayerLife2D>();if(!Application.isPlaying||!life||life.IsDead)throw new InvalidOperationException("Alive Play player required");
            life.Heal(life.MaxHealth);
        }
    }
}
#endif
