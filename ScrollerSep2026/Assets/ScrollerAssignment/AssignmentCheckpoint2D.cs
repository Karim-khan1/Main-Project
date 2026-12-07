using UnityEngine;
namespace ScrollerAssignment
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class AssignmentCheckpoint2D : MonoBehaviour
    {
        public Transform spawn;
        public SpriteRenderer marker;
        bool activated;
        void Awake(){GetComponent<BoxCollider2D>().isTrigger=true;}
        void OnTriggerEnter2D(Collider2D other)
        {
            var p=other.GetComponentInParent<PlayerLife2D>();if(!p||!p.GetComponent<Player>()||activated)return;
            activated=true;p.SetRespawnPoint(spawn?spawn:transform);p.Heal(p.MaxHealth);PlayerStats.RefillArmor();
            if(marker)marker.color=new Color(.6f,1f,.7f);
        }
    }
}
