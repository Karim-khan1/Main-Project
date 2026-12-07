using System.Collections.Generic;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>Keeps the camera to the current section and shows its name when you enter it.</summary>
    public sealed class AreaDirector : MonoBehaviour
    {
        public GameObject skyRoot;
        public TMPro.TMP_Text banner;
        public Transform player;
        FrostworksCamera follow;
        Area2D current;
        float bannerUntil;

        void Start()
        {
            follow = Camera.main ? Camera.main.GetComponent<FrostworksCamera>() : null;
            if (!player) { var p = FindAnyObjectByType<Player>(); if (p) player = p.transform; }
            if (banner) banner.gameObject.SetActive(false);
            Refresh(true);
        }
        void LateUpdate() => Refresh(false);

        void Refresh(bool snap)
        {
            if (!player || !follow) return;
            var room = FindAnyObjectByType<BonusRoom2D>();
            if (room && room.IsInside) return;
            var a = Area2D.At(player.position);
            if (a && a != current)
            {
                bool jump = current == null || !current.bounds.Overlaps(a.bounds);
                if (current) foreach (var g in current.showWhenInside) if (g) g.SetActive(false);
                current = a;
                follow.worldBounds = a.bounds;
                foreach (var g in a.showWhenInside) if (g) g.SetActive(true);
                if (skyRoot) skyRoot.SetActive(a.outdoors);
                if (jump || snap) Snap();
                if (banner && !snap) { banner.text = a.title; banner.gameObject.SetActive(true); bannerUntil = Time.time + 2f; }
            }
            if (banner && banner.gameObject.activeSelf && Time.time > bannerUntil) banner.gameObject.SetActive(false);
        }

        void Snap()
        {
            var cam = follow.GetComponent<Camera>(); float hh = cam.orthographicSize, hw = hh * cam.aspect; var b = follow.worldBounds; Vector3 p = player.position;
            float x = b.width < 2 * hw ? b.center.x : Mathf.Clamp(p.x, b.xMin + hw, b.xMax - hw);
            float y = b.height < 2 * hh ? b.center.y : Mathf.Clamp(p.y + 1f, b.yMin + hh, b.yMax - hh);
            follow.transform.position = new Vector3(x, y, -10f);
        }
    }
}
