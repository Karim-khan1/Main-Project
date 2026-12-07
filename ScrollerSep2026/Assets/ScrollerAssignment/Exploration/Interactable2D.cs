using TMPro;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Base for things the player uses with E (or F) while standing in their trigger area.</summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public abstract class Interactable2D : MonoBehaviour
    {
        public TMP_Text prompt;
        protected PlayerLife2D visitor;
        protected virtual void Awake() { GetComponent<BoxCollider2D>().isTrigger = true; if (prompt) prompt.gameObject.SetActive(false); }
        void OnTriggerEnter2D(Collider2D other) { var l = other.GetComponentInParent<PlayerLife2D>(); if (l && l.GetComponent<Player>()) visitor = l; }
        void OnTriggerExit2D(Collider2D other) { if (visitor && other.GetComponentInParent<PlayerLife2D>() == visitor) visitor = null; }
        protected virtual void Update()
        {
            bool near = visitor && !visitor.IsDead && CanUse;
            if (prompt) { prompt.gameObject.SetActive(near); if (near) prompt.text = PromptText; }
            if (!near || PauseMenuUI.IsAnyMenuOpen || Time.timeScale <= 0f || AssignmentTravel.IsLoading) return;
            if (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F)) Use(visitor);
        }
        protected virtual bool CanUse => true;
        protected abstract string PromptText { get; }
        public abstract void Use(PlayerLife2D player);
    }
}
