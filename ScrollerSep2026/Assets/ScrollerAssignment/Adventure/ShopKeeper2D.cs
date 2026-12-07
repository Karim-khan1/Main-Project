using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrollerAssignment
{
    /// <summary>
    /// The shopkeeper. Press E to talk: a few lines of dialogue (E / Space / click to continue), then the shop opens.
    /// Buy with the number keys, W/S + E, or the mouse. Esc closes. Coins come from the coin purse.
    /// </summary>
    public sealed class ShopKeeper2D : Interactable2D
    {
        public string npcName = "Shellby";
        [TextArea] public string[] greeting;
        [TextArea] public string[] returning;
        public Sprite portrait;
        public SpriteRenderer body; public Sprite[] idleFrames;

        enum Mode { Closed, Talking, Shopping }
        Mode mode; int line; float typed; string[] lines; int sel; float msgUntil; string msg;
        GameObject ui; TMP_Text nameText, bodyText, hintText, coinText, statsText; Image portraitImg; readonly List<(Image bg, TMP_Text t)> rows = new List<(Image, TMP_Text)>();
        static bool metBefore;
        float savedScale = 1f;

        struct Item { public string name, desc; public System.Func<int> price; public System.Func<bool> can; public System.Action buy; }
        Item[] items;

        protected override string PromptText => "E  Talk to " + npcName;
        protected override bool CanUse => mode == Mode.Closed;

        protected override void Awake()
        {
            base.Awake();
            items = new[] {
                new Item { name = "Defense point", desc = "Every hit stronger than 1 does 1 less damage.",
                    price = () => 40 + 40 * PlayerStats.Defense, can = () => PlayerStats.Defense < PlayerStats.MaxDefense, buy = PlayerStats.AddDefense },
                new Item { name = "Armour plate", desc = "A shield point that soaks up a hit. Refills each stage and at checkpoints.",
                    price = () => 30 + 15 * PlayerStats.ArmorMax, can = () => PlayerStats.ArmorMax < PlayerStats.MaxArmorCap, buy = PlayerStats.AddArmorSlot },
                new Item { name = "Level up", desc = "A whole level: +1 heart of max health, fully healed.",
                    price = () => 50 + 25 * PlayerProgress.Level, can = () => true, buy = () => PlayerProgress.Gain(PlayerProgress.XpToNext - PlayerProgress.Xp, PlayerProgress.XpKind.Treasure, "Bought from " + npcName) },
                new Item { name = "Hearty stew", desc = "Fills your health right up.",
                    price = () => 8, can = () => { var l = FindAnyObjectByType<PlayerLife2D>(); return l && l.CurrentHealth < l.MaxHealth; }, buy = () => { var l = FindAnyObjectByType<PlayerLife2D>(); if (l) l.Heal(l.MaxHealth); } },
                new Item { name = "Polish armour", desc = "Refills your armour plates now.",
                    price = () => 5, can = () => PlayerStats.Armor < PlayerStats.ArmorMax, buy = PlayerStats.RefillArmor },
            };
        }

        public override void Use(PlayerLife2D player)
        {
            if (mode != Mode.Closed) return;
            lines = metBefore && returning != null && returning.Length > 0 ? returning : greeting;
            metBefore = true; line = 0; typed = 0; mode = Mode.Talking;
            savedScale = Time.timeScale; Time.timeScale = 0f;
            BuildUi(); ui.SetActive(true); Refresh();
        }

        void Close() { mode = Mode.Closed; if (ui) ui.SetActive(false); Time.timeScale = savedScale <= 0 ? 1 : savedScale; }

        protected override void Update()
        {
            if (mode == Mode.Closed) { base.Update(); if (body && idleFrames != null && idleFrames.Length > 0) body.sprite = idleFrames[Mathf.FloorToInt(Time.time * 4f) % idleFrames.Length]; return; }
            if (prompt) prompt.gameObject.SetActive(false);
            bool next = Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return);
            if (Input.GetKeyDown(KeyCode.Escape)) { Close(); return; }
            if (mode == Mode.Talking)
            {
                typed += Time.unscaledDeltaTime * 45f;
                if (next || Input.GetMouseButtonDown(0))
                {
                    if (typed < lines[line].Length) typed = lines[line].Length;
                    else if (++line >= lines.Length) { mode = Mode.Shopping; sel = 0; }
                    else typed = 0;
                }
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.W) || Input.GetKeyDown(KeyCode.UpArrow)) sel = (sel + items.Length) % (items.Length + 1);
                if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow)) sel = (sel + 1) % (items.Length + 1);
                for (int i = 0; i < items.Length; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { sel = i; Buy(i); }
                if (next) { if (sel == items.Length) { Say(); return; } Buy(sel); }
            }
            Refresh();
        }

        void Say() { mode = Mode.Closed; Close(); }

        void Buy(int i)
        {
            if (i < 0 || i >= items.Length) return;
            var it = items[i];
            if (!it.can()) { Flash("You can't use any more of that right now."); return; }
            int cost = it.price();
            if (!CoinBank.TrySpend(cost)) { Flash($"Not enough coins, friend. That one's {cost}."); return; }
            it.buy();
            string[] cheers = { "Ribbiting choice!", "That'll keep you safe out there!", "Wear it well, little hero!", "Pleasure doing business!", "Go show those knights what a frog can do!" };
            Flash(cheers[Random.Range(0, cheers.Length)]);
        }
        void Flash(string s) { msg = s; msgUntil = Time.unscaledTime + 2.2f; }

        void Refresh()
        {
            if (!ui) return;
            coinText.text = "Coins  " + CoinBank.Coins;
            statsText.text = $"Lv {PlayerProgress.Level}    Defense {PlayerStats.Defense}/{PlayerStats.MaxDefense}    Armour {PlayerStats.Armor}/{PlayerStats.ArmorMax}";
            nameText.text = npcName;
            if (mode == Mode.Talking)
            {
                string l = lines[line]; bodyText.text = l.Substring(0, Mathf.Min(l.Length, Mathf.FloorToInt(typed)));
                hintText.text = "E / Space  continue      Esc  leave";
                foreach (var r in rows) r.bg.gameObject.SetActive(false);
            }
            else
            {
                bodyText.text = Time.unscaledTime < msgUntil ? msg : (sel < items.Length ? items[sel].desc : "Come back any time. Mind the ice up north!");
                hintText.text = "1-5 or W/S + E  buy      Esc  leave";
                for (int i = 0; i < rows.Count; i++)
                {
                    rows[i].bg.gameObject.SetActive(true);
                    bool on = i == sel;
                    rows[i].bg.color = on ? new Color(.95f, .75f, .3f, .9f) : new Color(.18f, .12f, .1f, .85f);
                    if (i < items.Length) { var it = items[i]; bool can = it.can(); rows[i].t.text = $"{i + 1}.  {it.name}   <color=#{(CoinBank.Coins >= it.price() && can ? "ffe680" : "b08070")}>{(can ? it.price() + " coins" : "maxed")}</color>"; }
                    else rows[i].t.text = "Leave the shop";
                    rows[i].t.color = on ? new Color(.12f, .08f, .05f) : Color.white;
                }
            }
        }

        // -------------------------------------------------------- UI made in code
        static TMP_Text T(Transform p, string n, float size, Vector2 min, Vector2 max, TextAlignmentOptions al)
        {
            var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var t = go.AddComponent<TextMeshProUGUI>(); if (TMP_Settings.defaultFontAsset) t.font = TMP_Settings.defaultFontAsset;
            t.fontSize = size; t.alignment = al; t.color = Color.white; t.raycastTarget = false; return t;
        }
        static Image Panel(Transform p, string n, Color c, Vector2 min, Vector2 max)
        {
            var go = new GameObject(n, typeof(RectTransform)); go.transform.SetParent(p, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var i = go.AddComponent<Image>(); i.color = c; return i;
        }
        void BuildUi()
        {
            if (ui) return;
            ui = new GameObject("Shop UI", typeof(RectTransform));
            var cv = ui.AddComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 60;
            var sc = ui.AddComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.matchWidthOrHeight = .5f;
            ui.AddComponent<GraphicRaycaster>();
            if (!FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>()) { var es = new GameObject("EventSystem"); es.AddComponent<UnityEngine.EventSystems.EventSystem>(); es.AddComponent<UnityEngine.EventSystems.StandaloneInputModule>(); es.transform.SetParent(ui.transform); }
            Panel(ui.transform, "Dim", new Color(0, 0, 0, .35f), Vector2.zero, Vector2.one).raycastTarget = false;
            var box = Panel(ui.transform, "Dialogue box", new Color(.1f, .07f, .06f, .93f), new Vector2(.08f, .04f), new Vector2(.92f, .34f));
            Panel(box.transform, "Trim", new Color(.85f, .6f, .25f, 1f), new Vector2(0, .97f), new Vector2(1, 1f));
            var pf = Panel(box.transform, "Portrait frame", new Color(.3f, .2f, .14f, 1f), new Vector2(.015f, .1f), new Vector2(.15f, .9f));
            portraitImg = Panel(pf.transform, "Portrait", Color.white, new Vector2(.06f, .06f), new Vector2(.94f, .94f)); portraitImg.sprite = portrait; portraitImg.preserveAspect = true;
            nameText = T(box.transform, "Name", 38, new Vector2(.17f, .72f), new Vector2(.6f, .94f), TextAlignmentOptions.TopLeft); nameText.color = new Color(1f, .82f, .4f);
            bodyText = T(box.transform, "Line", 32, new Vector2(.17f, .2f), new Vector2(.97f, .74f), TextAlignmentOptions.TopLeft);
            hintText = T(box.transform, "Hint", 22, new Vector2(.17f, .03f), new Vector2(.97f, .18f), TextAlignmentOptions.BottomRight); hintText.color = new Color(1, 1, 1, .6f);
            var shop = Panel(ui.transform, "Shop list", new Color(.1f, .07f, .06f, .9f), new Vector2(.55f, .38f), new Vector2(.92f, .92f));
            coinText = T(shop.transform, "Coins", 34, new Vector2(.05f, .88f), new Vector2(.95f, .98f), TextAlignmentOptions.Left); coinText.color = new Color(1f, .85f, .35f);
            statsText = T(shop.transform, "Stats", 22, new Vector2(.05f, .8f), new Vector2(.95f, .88f), TextAlignmentOptions.Left);
            for (int i = 0; i <= items.Length; i++)
            {
                float top = .78f - i * .128f;
                var bg = Panel(shop.transform, "Row " + i, Color.clear, new Vector2(.04f, top - .11f), new Vector2(.96f, top));
                var t = T(bg.transform, "Text", 28, new Vector2(.03f, 0), new Vector2(.97f, 1), TextAlignmentOptions.Left);
                int idx = i; var btn = bg.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => { sel = idx; if (mode == Mode.Shopping) { if (idx == items.Length) Say(); else Buy(idx); } });
                rows.Add((bg, t));
            }
            ui.SetActive(false);
        }
        void OnDestroy() { if (mode != Mode.Closed) Time.timeScale = 1f; }
    }
}
