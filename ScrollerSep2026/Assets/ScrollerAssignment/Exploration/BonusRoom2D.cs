using TMPro;
using UnityEngine;

namespace ScrollerAssignment
{
    /// <summary>
    /// A hidden bonus room built away from the main level. Entering starts a timed challenge: grab every coin
    /// before the timer runs out and the room's prize gem appears (worth a pile of coins and a full heal, the
    /// first time only). The exit door takes the player back to where they came in.
    /// </summary>
    public sealed class BonusRoom2D : MonoBehaviour
    {
        public string bonusId = "bonus";
        public string title = "Bonus room";
        public Rect cameraBounds;
        public Transform arrivalPoint;
        [Min(3f)] public float timeLimit = 20f;
        public Coin2D[] challengeCoins;
        public Coin2D prize;
        [Min(1)] public int prizeValue = 25;
        public TMP_Text hud;

        public bool IsInside { get; private set; }
        Vector3 returnPoint;
        Rect returnBounds;
        FrostworksCamera follow;
        PlayerLife2D player;
        float endsAt, messageUntil;
        enum State { Idle, Running, Won, Lost }
        State state;
        int got;

        void Awake()
        {
            foreach (var c in challengeCoins) if (c) c.Collected += OnCoin;
            if (prize) { prize.Collected += OnPrize; prize.gameObject.SetActive(false); }
        }

        public void Enter(PlayerLife2D who, Vector3 comeBackTo)
        {
            player = who; returnPoint = comeBackTo;
            follow = Camera.main ? Camera.main.GetComponent<FrostworksCamera>() : null;
            if (follow) { returnBounds = follow.worldBounds; follow.worldBounds = cameraBounds; }
            Teleport(arrivalPoint.position, true);
            IsInside = true;
            player.Respawned += OnRespawned;
            foreach (var c in challengeCoins) if (c) c.ResetCoin();
            if (prize) prize.gameObject.SetActive(false);
            got = 0; state = State.Running; endsAt = Time.time + timeLimit;
            Show(title + "  -  grab every coin!", 2.2f);
        }

        public void Leave()
        {
            if (!IsInside) return;
            if (player) player.Respawned -= OnRespawned;
            if (follow) follow.worldBounds = returnBounds;
            Teleport(returnPoint, true);
            IsInside = false; state = State.Idle;
            if (hud) hud.gameObject.SetActive(false);
        }

        void OnRespawned()
        {
            // died in the bonus room: the level's own respawn already moved the player, so only restore the camera
            if (player) player.Respawned -= OnRespawned;
            if (follow) follow.worldBounds = returnBounds;
            IsInside = false; state = State.Idle;
            if (hud) hud.gameObject.SetActive(false);
        }

        void Teleport(Vector3 p, bool snapCamera)
        {
            var rb = player.GetComponent<Rigidbody2D>();
            if (rb) { rb.position = p; rb.linearVelocity = Vector2.zero; }
            player.transform.position = p;
            if (snapCamera && follow)
            {
                var cam = follow.GetComponent<Camera>(); float hh = cam.orthographicSize, hw = hh * cam.aspect; var b = follow.worldBounds;
                float x = b.width < 2 * hw ? b.center.x : Mathf.Clamp(p.x, b.xMin + hw, b.xMax - hw);
                float y = b.height < 2 * hh ? b.center.y : Mathf.Clamp(p.y + 1f, b.yMin + hh, b.yMax - hh);
                follow.transform.position = new Vector3(x, y, -10f);
            }
        }

        void OnCoin(Coin2D c)
        {
            if (state != State.Running) return;
            got++;
            if (got >= challengeCoins.Length)
            {
                state = State.Won;
                bool first = !CoinBank.IsBonusClaimed(bonusId);
                PlayerProgress.Gain(first ? 60 : 15, PlayerProgress.XpKind.Bonus, first ? "Bonus room beaten!" : "Bonus room beaten again");
                if (prize)
                {
                    prize.value = first ? prizeValue : 3;
                    prize.heal = first ? 99 : 0;
                    prize.ResetCoin();
                }
                Show(first ? "BONUS!  Grab the gem!" : "BONUS!  (prize already claimed: small gem)", 3f);
            }
        }

        void OnPrize(Coin2D c)
        {
            if (!CoinBank.IsBonusClaimed(bonusId)) CoinBank.ClaimBonus(bonusId);
            Show("Prize collected!  Use the door to go back.", 3f);
        }

        void Show(string text, float seconds)
        {
            if (!hud) return;
            hud.gameObject.SetActive(true); hud.text = text; messageUntil = Time.time + seconds;
        }

        void Update()
        {
            if (!IsInside || !hud) return;
            if (state == State.Running)
            {
                float left = endsAt - Time.time;
                if (left <= 0f)
                {
                    state = State.Lost;
                    foreach (var c in challengeCoins) if (c && !c.IsCollected) c.gameObject.SetActive(false);
                    Show("Time up!  Use the door to go back and try again.", 3.5f);
                    return;
                }
                if (Time.time > messageUntil) hud.text = $"{title}   {got} / {challengeCoins.Length} coins   {Mathf.CeilToInt(left)} s";
            }
            else if (Time.time > messageUntil && state != State.Idle) hud.text = state == State.Lost ? "Time up - door to leave" : "Door to leave";
        }
    }
}
