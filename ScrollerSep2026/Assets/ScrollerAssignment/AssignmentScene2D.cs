using UnityEngine;
using TMPro;

namespace ScrollerAssignment
{
    public sealed class AssignmentScene2D : MonoBehaviour
    {
        public PlayerLife2D player;
        public EnemyEncounter2D encounter;
        public TMP_Text enemyCount;
        public float fallLimit=-20;
        void OnEnable()
        {
            if(player)player.Respawned+=OnRespawn;
            if(encounter)encounter.CountChanged+=RefreshCount;
        }
        void Start() {if(encounter)RefreshCount(encounter.RemainingCount,encounter.TotalCount);else if(enemyCount)enemyCount.gameObject.SetActive(false);}
        void OnDisable() {if(player)player.Respawned-=OnRespawn;if(encounter)encounter.CountChanged-=RefreshCount;}
        void OnRespawn() {if(encounter)encounter.ResetEncounter();}
        void RefreshCount(int remaining,int total) {if(enemyCount)enemyCount.text=remaining==0?"Exit unlocked":"Enemies  "+(total-remaining)+" / "+total;}
        void Update() {if(player&&!player.IsDead&&player.transform.position.y<fallLimit)player.Kill();}
    }
}
