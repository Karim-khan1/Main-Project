using System.Collections.Generic;
using UnityEngine;

namespace ScrollerAssignment
{
    [RequireComponent(typeof(CircleCollider2D))]
    public sealed class KeyPickup2D : MonoBehaviour
    {
        public string keyId = "throne_room_key";
        public TMPro.TMP_Text toast;
        Vector3 home;
        void Awake() { GetComponent<CircleCollider2D>().isTrigger = true; home = transform.position; }
        void Update() => transform.position = home + Vector3.up * Mathf.Sin(Time.time * 2.5f) * .12f;
        void OnTriggerEnter2D(Collider2D other)
        {
            var life = other.GetComponentInParent<PlayerLife2D>(); if (!life || !life.GetComponent<Player>()) return;
            KeyRing.Add(keyId);
            PlayerProgress.Gain(30, PlayerProgress.XpKind.Treasure, "Found the " + KeyRing.Name(keyId));
            if (toast) { toast.text = "You found the " + KeyRing.Name(keyId) + "!"; toast.gameObject.SetActive(true); }
            gameObject.SetActive(false);
        }
    }
}
