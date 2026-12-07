using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ScrollerAssignment
{
    /// <summary>
    /// Runs in every stage that has a player: gives XP for each enemy defeated, and draws the XP bar, level,
    /// coin purse and the little "+XP" pop-ups. Nothing needs to be placed in a scene for this to work.
    /// </summary>
    public sealed class ProgressDirector : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded; SceneManager.sceneLoaded += OnSceneLoaded;
            OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }
        static void OnSceneLoaded(Scene s, LoadSceneMode m)
        {
            if (FindAnyObjectByType<ProgressDirector>()) return;
            var p = FindAnyObjectByType<Player>();
            if (!p) return;
            new GameObject("Progress (XP, level, coins)").AddComponent<ProgressDirector>();
        }

        static readonly Color CombatC = new Color(1f, .45f, .4f), ExplorerC = new Color(.5f, 1f, .55f), BonusC = new Color(1f, .85f, .3f),
            TreasureC = new Color(.55f, .85f, 1f), StageC = new Color(.85f, .6f, 1f);
        public static Color KindColor(PlayerProgress.XpKind k) => k switch
        {
            PlayerProgress.XpKind.Combat => CombatC, PlayerProgress.XpKind.Explorer => ExplorerC, PlayerProgress.XpKind.Bonus => BonusC,
            PlayerProgress.XpKind.Treasure => TreasureC, _ => StageC
        };
        static string KindName(PlayerProgress.XpKind k) => k switch
        {
            PlayerProgress.XpKind.Combat => "Combat XP", PlayerProgress.XpKind.Explorer => "Explorer XP", PlayerProgress.XpKind.Bonus => "Bonus XP",
            PlayerProgress.XpKind.Treasure => "Treasure XP", _ => "Stage XP"
        };

        Image fill; TMP_Text levelText, xpText, coinText, bigText, armorText; RectTransform popupRoot;
        readonly List<(TMP_Text t, float born)> popups = new List<(TMP_Text, float)>();
        float shownFill, bigUntil;
        readonly HashSet<StompEnemy2D> hooked = new HashSet<StompEnemy2D>();

        void Start()
        {
            BuildHud();
            foreach (var e in FindObjectsByType<StompEnemy2D>(FindObjectsInactive.Include)) Hook(e);
            PlayerProgress.XpGained += OnXp; PlayerProgress.LeveledUp += OnLevel; PlayerProgress.Changed += Refresh; CoinBank.Changed += OnCoins; PlayerStats.Changed += Refresh;
            shownFill = PlayerProgress.Xp / (float)PlayerProgress.XpToNext;
            Refresh(); OnCoins(CoinBank.Coins);
        }
        void OnDestroy()
        {
            PlayerProgress.XpGained -= OnXp; PlayerProgress.LeveledUp -= OnLevel; PlayerProgress.Changed -= Refresh; CoinBank.Changed -= OnCoins; PlayerStats.Changed -= Refresh;
            foreach (var e in hooked) if (e) e.Defeated -= OnDefeated;
        }
        void Hook(StompEnemy2D e) { if (e && hooked.Add(e)) e.Defeated += OnDefeated; }
        void OnDefeated(StompEnemy2D e) { var (xp, why) = PlayerProgress.EnemyReward(e.name); PlayerProgress.Gain(xp, PlayerProgress.XpKind.Combat, why); }

        // ---------------------------------------------------------------- HUD
        static TMP_Text Text(Transform parent, string name, float size, TextAlignmentOptions align, Vector2 anchor, Vector2 pos, Vector2 sz)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = pos; rt.sizeDelta = sz;
            var t = go.AddComponent<TextMeshProUGUI>(); if (TMP_Settings.defaultFontAsset) t.font = TMP_Settings.defaultFontAsset;
            t.fontSize = size; t.alignment = align; t.color = Color.white; t.outlineWidth = .22f; t.outlineColor = new Color32(16, 12, 20, 255);
            t.raycastTarget = false; return t;
        }
        static Image Box(Transform parent, string name, Color c, Vector2 anchor, Vector2 pos, Vector2 sz, Vector2? pivot = null)
        {
            var go = new GameObject(name, typeof(RectTransform)); go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = rt.anchorMax = anchor; rt.pivot = pivot ?? anchor; rt.anchoredPosition = pos; rt.sizeDelta = sz;
            var i = go.AddComponent<Image>(); i.color = c; i.raycastTarget = false; return i;
        }
        void BuildHud()
        {
            var cgo = new GameObject("XP HUD", typeof(RectTransform)); cgo.transform.SetParent(transform, false);
            var canvas = cgo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 40;
            var sc = cgo.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
            var bottom = new Vector2(.5f, 0f);
            Box(cgo.transform, "XP bar frame", new Color(.06f, .05f, .09f, .85f), bottom, new Vector2(0, 26), new Vector2(560, 22));
            var bg = Box(cgo.transform, "XP bar back", new Color(.2f, .17f, .28f, 1f), bottom, new Vector2(0, 29), new Vector2(552, 14));
            fill = Box(bg.transform, "XP fill", new Color(.55f, .4f, 1f), new Vector2(0f, .5f), Vector2.zero, new Vector2(552, 14), new Vector2(0f, .5f));
            levelText = Text(cgo.transform, "Level", 30, TextAlignmentOptions.Right, bottom, new Vector2(-292, 22), new Vector2(160, 40));
            ((RectTransform)levelText.transform).pivot = new Vector2(1f, 0f);
            xpText = Text(cgo.transform, "XP numbers", 20, TextAlignmentOptions.Center, bottom, new Vector2(0, 50), new Vector2(560, 30));
            ((RectTransform)xpText.transform).pivot = new Vector2(.5f, 0f);
            // coin purse, beside the XP bar
            coinText = Text(cgo.transform, "Coins", 30, TextAlignmentOptions.Left, bottom, new Vector2(330, 22), new Vector2(220, 40));
            ((RectTransform)coinText.transform).pivot = new Vector2(0f, 0f);
            var coinSprite = Resources.Load<Sprite>("ScrollerCoinIcon");
            if (coinSprite) { var ic = Box(cgo.transform, "Coin icon", Color.white, bottom, new Vector2(306, 38), new Vector2(30, 30), new Vector2(.5f, .5f)); ic.sprite = coinSprite; ic.preserveAspect = true; }
            var pr = new GameObject("XP popups", typeof(RectTransform)); pr.transform.SetParent(cgo.transform, false);
            popupRoot = (RectTransform)pr.transform; popupRoot.anchorMin = popupRoot.anchorMax = popupRoot.pivot = bottom; popupRoot.anchoredPosition = new Vector2(0, 88);
            armorText = Text(cgo.transform, "Armour and defense", 28, TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(64, -122), new Vector2(600, 40));
            ((RectTransform)armorText.transform).pivot = new Vector2(0f, 1f);
            bigText = Text(cgo.transform, "Level up banner", 54, TextAlignmentOptions.Center, new Vector2(.5f, .5f), new Vector2(0, 170), new Vector2(1200, 90));
            bigText.gameObject.SetActive(false);
        }

        void Refresh()
        {
            if (!levelText) return;
            levelText.text = "Lv " + PlayerProgress.Level;
            xpText.text = $"{PlayerProgress.Xp} / {PlayerProgress.XpToNext} XP";
            if (armorText)
            {
                string pips = "";
                for (int i = 0; i < PlayerStats.ArmorMax; i++) pips += i < PlayerStats.Armor ? "<color=#9fd4ff>\u25A0</color>" : "<color=#3a4a5a>\u25A0</color>";
                armorText.text = (PlayerStats.ArmorMax > 0 ? "Armour " + pips + "   " : "") + (PlayerStats.Defense > 0 ? "<color=#ffd27a>Defense " + PlayerStats.Defense + "</color>" : "");
            }
        }
        void OnCoins(int c) { if (coinText) coinText.text = "x " + c; }

        void OnXp(int amount, PlayerProgress.XpKind kind, string why)
        {
            var t = Text(popupRoot, "popup", 24, TextAlignmentOptions.Center, new Vector2(.5f, 0f), Vector2.zero, new Vector2(900, 34));
            t.text = $"+{amount} {KindName(kind)}  <size=80%>{why}</size>"; t.color = KindColor(kind);
            popups.Add((t, Time.unscaledTime));
            for (int i = 0; i < popups.Count; i++) ((RectTransform)popups[i].t.transform).anchoredPosition = new Vector2(0, (popups.Count - 1 - i) * 30);
        }
        void OnLevel(int lv)
        {
            var life = FindAnyObjectByType<PlayerLife2D>();
            bigText.gameObject.SetActive(true);
            bigText.text = $"LEVEL UP!  Lv {lv}\n<size=55%>Max health {(life ? life.MaxHealth : 0)}  -  fully healed</size>";
            bigText.color = new Color(1f, .9f, .45f); bigUntil = Time.unscaledTime + 3f;
            Refresh();
        }

        void Update()
        {
            if (!fill) return;
            float target = PlayerProgress.Xp / (float)PlayerProgress.XpToNext;
            if (target < shownFill - .001f) shownFill = 0f;              // wrapped round on a level up
            shownFill = Mathf.MoveTowards(shownFill, target, Time.unscaledDeltaTime * .8f);
            ((RectTransform)fill.transform).sizeDelta = new Vector2(552f * Mathf.Clamp01(shownFill), 14f);
            for (int i = popups.Count - 1; i >= 0; i--)
            {
                float age = Time.unscaledTime - popups[i].born;
                var c = popups[i].t.color; c.a = Mathf.Clamp01(3.2f - age); popups[i].t.color = c;
                if (age > 3.2f) { Destroy(popups[i].t.gameObject); popups.RemoveAt(i); }
            }
            if (bigText.gameObject.activeSelf)
            {
                float left = bigUntil - Time.unscaledTime;
                bigText.transform.localScale = Vector3.one * (1f + .08f * Mathf.Sin(Time.unscaledTime * 8f));
                if (left <= 0) bigText.gameObject.SetActive(false);
            }
        }
    }
}
