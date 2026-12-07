using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// A minecart on a rail. Press E to climb in; it rolls along its rail points (over gaps and down slopes) to the
    /// far end and drops you off. Ride it again to come back. Jump (Space) to bail out early.
    /// </summary>
    public sealed class Minecart2D : Interactable2D
    {
        public Vector2[] rail;
        public float speed = 9f;
        public Transform cart;
        public SpriteRenderer[] wheels;
        bool riding, forward = true; float dist, total; PlayerLife2D rider; Rigidbody2D riderBody; float riderGravity;
        protected override bool CanUse => !riding;
        protected override string PromptText => "E  Ride the minecart";
        protected override void Awake() { base.Awake(); total = 0; for (int i = 1; i < rail.Length; i++) total += Vector2.Distance(rail[i - 1], rail[i]); }

        Vector2 At(float d, out float angle)
        {
            angle = 0;
            for (int i = 1; i < rail.Length; i++)
            {
                float seg = Vector2.Distance(rail[i - 1], rail[i]);
                if (d <= seg || i == rail.Length - 1) { var dir = rail[i] - rail[i - 1]; angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg; return Vector2.Lerp(rail[i - 1], rail[i], seg > 0 ? Mathf.Clamp01(d / seg) : 1); }
                d -= seg;
            }
            return rail[rail.Length - 1];
        }

        public override void Use(PlayerLife2D player)
        {
            if (riding || rail == null || rail.Length < 2) return;
            rider = player; riderBody = player.GetComponent<Rigidbody2D>();
            riderGravity = riderBody.gravityScale; riderBody.gravityScale = 0; riderBody.linearVelocity = Vector2.zero; riderBody.bodyType = RigidbodyType2D.Kinematic;
            dist = forward ? 0 : total; riding = true;
        }

        void Finish(bool bail)
        {
            riding = false;
            if (riderBody) { riderBody.bodyType = RigidbodyType2D.Dynamic; riderBody.gravityScale = riderGravity; riderBody.linearVelocity = bail ? new Vector2(0, 12f) : Vector2.zero; }
            if (!bail) forward = !forward;
            // the trigger now sits where the cart stopped
            transform.position = cart.position;
            rider = null;
        }

        protected override void Update()
        {
            if (!riding) { base.Update(); return; }
            if (prompt) prompt.gameObject.SetActive(false);
            if (!rider || rider.IsDead) { Finish(false); return; }
            if (TrapUtil.Paused) return;
            dist += (forward ? 1 : -1) * speed * Time.deltaTime;
            var p = At(Mathf.Clamp(dist, 0, total), out float ang);
            cart.position = p; cart.rotation = Quaternion.Euler(0, 0, forward ? ang : ang);
            if (wheels != null) foreach (var w in wheels) if (w) w.transform.Rotate(0, 0, (forward ? -1 : 1) * speed * 120f * Time.deltaTime);
            Vector2 seat = p + (Vector2)(cart.rotation * Vector3.up) * .75f;
            riderBody.position = seat; rider.transform.position = seat;
            if (Input.GetKeyDown(KeyCode.Space)) { Finish(true); return; }
            if (dist <= 0 || dist >= total) Finish(false);
        }
    }
}
