#if UNITY_EDITOR
using System;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScrollerAssignment.Editor
{
    public static class AssignmentUIBuilder
    {
        public const string SharedCanvasPath = "Assets/Give to Sergey/Canvas.prefab";
        public const string EventSystemPath = "Assets/Give to Sergey/EventSystem.prefab";
        private const string HealthTexturePath = "Assets/download (1).png";
        private static readonly Color Gold = new Color(.89f, .69f, .31f, 1f);
        private static readonly Color Cream = new Color(.98f, .94f, .81f, 1f);
        private static readonly Color Navy = new Color(.065f, .12f, .17f, 1f);

        public static void PrepareSharedCanvas()
        {
            RequireProject();
            var importer = AssetImporter.GetAtPath(HealthTexturePath) as TextureImporter;
            if (!importer) throw new InvalidOperationException("The supplied health-bar image is missing.");
            if (importer.filterMode != FilterMode.Point || importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            GameObject contents = PrefabUtility.LoadPrefabContents(SharedCanvasPath);
            try
            {
                Polish(contents.GetComponent<Canvas>(), null);
                PrefabUtility.SaveAsPrefabAsset(contents, SharedCanvasPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
        }

        public static Canvas EnsureCanvas(Scene scene, PlayerLife2D player)
        {
            RequireProject();
            if (!scene.IsValid() || !scene.isLoaded || !player || player.gameObject.scene != scene)
                throw new InvalidOperationException("A loaded gameplay scene and its player are required.");
            var canvases = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Canvas>(true))
                .Where(c => c.GetComponent<PlayerLifeUI>() != null).ToArray();
            if (canvases.Length > 1) throw new InvalidOperationException("More than one gameplay Canvas exists; inspect before replacing UI.");
            Canvas canvas = canvases.Length == 1 ? canvases[0] :
                ((GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(SharedCanvasPath), scene)).GetComponent<Canvas>();
            Polish(canvas, player);
            var events = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<UnityEngine.EventSystems.EventSystem>(true)).ToArray();
            if (events.Length == 0) PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(EventSystemPath), scene);
            else if (events.Length > 1) throw new InvalidOperationException("Multiple EventSystems require explicit cleanup.");
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            return canvas;
        }

        public static void Polish(Canvas canvas, PlayerLife2D player)
        {
            if (!canvas) throw new InvalidOperationException("Existing Canvas is required.");
            Transform root = canvas.transform;
            var pause = canvas.GetComponent<PauseMenuUI>();
            var lifeUI = canvas.GetComponent<PlayerLifeUI>();
            if (!pause || !lifeUI) throw new InvalidOperationException("Use the provided gameplay Canvas with its menu and life components.");
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvas.GetComponent<UnityEngine.UI.CanvasScaler>();
            if (!scaler || scaler.uiScaleMode != UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize)
                throw new InvalidOperationException("Expected the existing scale-with-screen-size Canvas.");
            // Preserve its established 1920 x 1080 scale and screen-size mode.
            var settings = canvas.GetComponents<GameSettingsUI>();
            foreach (var duplicate in settings.Skip(1)) UnityEngine.Object.DestroyImmediate(duplicate);
            var saves = canvas.GetComponents<GameSaveUI>();
            if (saves.Length == 0) throw new InvalidOperationException("Existing save/load behavior is missing.");
            var primarySave = saves[0];
            foreach (var duplicate in saves.Skip(1))
            {
                var so = new SerializedObject(duplicate);
                foreach (string field in new[] { "saveButton", "loadButton", "statusText" })
                {
                    var component = so.FindProperty(field).objectReferenceValue as Component;
                    var retained = new SerializedObject(primarySave).FindProperty(field).objectReferenceValue;
                    if (component && component != retained) component.gameObject.SetActive(false);
                }
                UnityEngine.Object.DestroyImmediate(duplicate);
            }

            var pausePanel = Require(root, "PausePanel");
            var settingsPanel = Require(root, "SettingsPanel");
            var deathPanel = Require(root, "DeathPanel");
            var hud = Require(root, "HUDPanel");
            Fullscreen(pausePanel); Fullscreen(settingsPanel); Fullscreen(deathPanel); Fullscreen(hud);
            Panel(pausePanel, new Vector2(580, 820));
            Panel(settingsPanel, new Vector2(700, 820));
            Panel(deathPanel, new Vector2(580, 360));
            var hudGraphic = hud.GetComponent<UnityEngine.UI.Image>();
            if (hudGraphic) { hudGraphic.color = Color.clear; hudGraphic.raycastTarget = false; }

            var frame = AssetDatabase.LoadAllAssetsAtPath(HealthTexturePath).OfType<Sprite>().Single(s => s.name == "download (1)_0");
            var fillSprite = AssetDatabase.LoadAllAssetsAtPath(HealthTexturePath).OfType<Sprite>().Single(s => s.name == "download (1)_1");
            var background = Require(hud, "HealthBackground");
            var raw = background.GetComponent<UnityEngine.UI.RawImage>();
            if (!raw) throw new InvalidOperationException("Expected the existing HealthBackground RawImage.");
            raw.texture = frame.texture;
            Rect rectangle = frame.rect;
            raw.uvRect = new Rect(rectangle.x / frame.texture.width, rectangle.y / frame.texture.height, rectangle.width / frame.texture.width, rectangle.height / frame.texture.height);
            raw.color = Color.white; raw.raycastTarget = false;
            Place(background, new Vector2(34, -28), new Vector2(381, 87), new Vector2(0, 1), new Vector2(0, 1));
            var fill = Require(background, "HealthFill").GetComponent<UnityEngine.UI.Image>();
            fill.sprite = fillSprite; fill.color = Color.white; fill.type = UnityEngine.UI.Image.Type.Filled;
            fill.fillMethod = UnityEngine.UI.Image.FillMethod.Horizontal; fill.fillOrigin = 0; fill.fillAmount = 1f;
            fill.raycastTarget = false; fill.preserveAspect = false;
            Place(fill.transform, new Vector2(0, -9f), new Vector2(291, 32));
            var healthText = Require(hud, "HealthText").GetComponent<TMP_Text>();
            Place(healthText.transform, new Vector2(44, -63), new Vector2(360, 34), new Vector2(0, 1), new Vector2(0, 1));
            Text(healthText, player ? $"{player.CurrentHealth} / {player.MaxHealth}" : "5 / 5", 25, Cream);

            var healthBar = canvas.GetComponent<HealthBar>();
            if (!healthBar) healthBar = canvas.gameObject.AddComponent<HealthBar>();
            SetObject(healthBar, "player", player); SetObject(healthBar, "healthFill", fill);
            SetObject(lifeUI, "player", player); SetObject(lifeUI, "healthBar", healthBar);
            SetObject(lifeUI, "healthFill", fill); SetObject(lifeUI, "healthText", healthText);
            SetObject(pause, "player", player); SetObject(primarySave, "player", player);
            SetObject(primarySave, "pauseMenu", pause);

            Text(Require(pausePanel, "PauseTItle").GetComponent<TMP_Text>(), "PAUSED", 52, Cream);
            Place(Require(pausePanel, "PauseTItle"), new Vector2(0, 322), new Vector2(480, 74));
            var pauseSO = new SerializedObject(pause); var saveSO = new SerializedObject(primarySave);
            var menuButtons = new[]
            {
                ButtonField(pauseSO, "resumeButton"), ButtonField(pauseSO, "settingsButton"),
                ButtonField(saveSO, "saveButton"), ButtonField(saveSO, "loadButton"),
                ButtonField(pauseSO, "restartButton"), ButtonField(pauseSO, "quitButton")
            };
            string[] labels = { "Resume", "Options", "Save", "Load", "Restart", "Quit" };
            for (int i = 0; i < menuButtons.Length; i++)
            {
                menuButtons[i].gameObject.SetActive(true);
                Place(menuButtons[i].transform, new Vector2(0, 216 - i * 84), new Vector2(420, 64));
                Button(menuButtons[i], labels[i]);
            }
            for (int i = 0; i < menuButtons.Length; i++)
            {
                var navigation = new UnityEngine.UI.Navigation { mode = UnityEngine.UI.Navigation.Mode.Explicit,
                    selectOnUp = menuButtons[(i + menuButtons.Length - 1) % menuButtons.Length],
                    selectOnDown = menuButtons[(i + 1) % menuButtons.Length] };
                menuButtons[i].navigation = navigation;
            }
            var status = saveSO.FindProperty("statusText").objectReferenceValue as TMP_Text;
            if (status) { Place(status.transform, new Vector2(0, -302), new Vector2(480, 44)); Text(status, "", 22, Cream); }

            Text(Require(settingsPanel, "SettingsTitle").GetComponent<TMP_Text>(), "OPTIONS", 48, Cream);
            Place(Require(settingsPanel, "SettingsTitle"), new Vector2(0, 322), new Vector2(520, 74));
            Label(settingsPanel, "VolumeLabel", "Volume", new Vector2(-210, 218));
            Place(Require(settingsPanel, "MasterVolumeSlider"), new Vector2(74, 218), new Vector2(350, 42));
            Place(Require(settingsPanel, "FullscreenToggle"), new Vector2(0, 140), new Vector2(490, 46));
            Label(settingsPanel, "QualityLabel", "Quality", new Vector2(-210, 60));
            Place(Require(settingsPanel, "QualityDropdown"), new Vector2(76, 60), new Vector2(340, 54));
            Label(settingsPanel, "ResolutionLabel", "Resolution", new Vector2(-210, -28));
            Place(Require(settingsPanel, "ResolutionDropdown"), new Vector2(76, -28), new Vector2(340, 54));
            Place(Require(settingsPanel, "VSyncToggle"), new Vector2(0, -120), new Vector2(490, 46));
            var back = ButtonField(pauseSO, "backButton");
            Place(back.transform, new Vector2(0, -270), new Vector2(420, 64)); Button(back, "Back");
            foreach (var text in settingsPanel.GetComponentsInChildren<TMP_Text>(true))
                if (text.name != "SettingsTitle") { text.color = Cream; text.fontSize = 27; text.enableAutoSizing = false; text.raycastTarget = false; }
            foreach (var text in settingsPanel.GetComponentsInChildren<UnityEngine.UI.Text>(true)) { text.color = Cream; text.fontSize = 27; text.raycastTarget = false; }
            foreach (var dropdown in settingsPanel.GetComponentsInChildren<TMP_Dropdown>(true))
            {
                var image = dropdown.GetComponent<UnityEngine.UI.Image>(); if (image) image.color = Navy;
                if (dropdown.template) { var image2 = dropdown.template.GetComponent<UnityEngine.UI.Image>(); if (image2) image2.color = Navy; }
            }
            foreach (var slider in settingsPanel.GetComponentsInChildren<UnityEngine.UI.Slider>(true))
            {
                if (slider.fillRect) { var image = slider.fillRect.GetComponent<UnityEngine.UI.Image>(); if (image) image.color = Gold; }
                if (slider.handleRect) { var image = slider.handleRect.GetComponent<UnityEngine.UI.Image>(); if (image) image.color = Cream; }
            }
            foreach (var toggle in settingsPanel.GetComponentsInChildren<UnityEngine.UI.Toggle>(true))
                if (toggle.graphic) toggle.graphic.color = Gold;

            var deathTitle = Require(deathPanel, "DeathTitle").GetComponent<TMP_Text>();
            Text(deathTitle, "TRY AGAIN", 48, Cream); Place(deathTitle.transform, new Vector2(0, 76), new Vector2(500, 70));
            var respawn = Require(deathPanel, "RespawnButton").GetComponent<UnityEngine.UI.Button>();
            Place(respawn.transform, new Vector2(0, -58), new Vector2(420, 64)); Button(respawn, "Respawn");
            SetObject(lifeUI, "deathPanel", deathPanel.gameObject); SetObject(lifeUI, "respawnButton", respawn);
            pausePanel.gameObject.SetActive(false); settingsPanel.gameObject.SetActive(false); deathPanel.gameObject.SetActive(false);
            EditorUtility.SetDirty(canvas.gameObject);
        }

        private static void RequireProject()
        {
            if (!Application.dataPath.Replace('\\', '/').Equals("C:/Users/MrDer/ScrollerSep2026/Assets", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("ScrollerSep2026 only.");
        }
        private static Transform Require(Transform parent, string name)
        {
            var child = parent.Find(name); if (!child) throw new InvalidOperationException("Missing existing UI: " + parent.name + "/" + name); return child;
        }
        private static void SetObject(UnityEngine.Object target, string property, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target); var field = serialized.FindProperty(property);
            if (field == null) throw new InvalidOperationException(target.name + " lacks " + property);
            field.objectReferenceValue = value; serialized.ApplyModifiedPropertiesWithoutUndo();
        }
        private static UnityEngine.UI.Button ButtonField(SerializedObject serialized, string field)
        {
            var button = serialized.FindProperty(field).objectReferenceValue as UnityEngine.UI.Button;
            if (!button) throw new InvalidOperationException("Unwired button: " + field); return button;
        }
        private static void Place(Transform target, Vector2 position, Vector2 size, Vector2? anchor = null, Vector2? pivot = null)
        {
            var rt = target as RectTransform; if (!rt) throw new InvalidOperationException("Expected UI RectTransform.");
            rt.anchorMin = rt.anchorMax = anchor ?? new Vector2(.5f, .5f); rt.pivot = pivot ?? new Vector2(.5f, .5f);
            rt.anchoredPosition = position; rt.sizeDelta = size; rt.localScale = Vector3.one;
        }
        private static void Fullscreen(Transform target)
        {
            var rt = (RectTransform)target; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero; rt.localScale = Vector3.one;
        }
        private static void Panel(Transform overlay, Vector2 size)
        {
            var background = overlay.GetComponent<UnityEngine.UI.Image>(); if (background) { background.color = new Color(.015f, .025f, .04f, .86f); background.raycastTarget = true; }
            var card = overlay.Find("MenuCard");
            if (!card) { card = new GameObject("MenuCard", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(ScrollerAssignment.UI.ScrollerPanelGradient)).transform; card.SetParent(overlay, false); }
            Place(card, Vector2.zero, size); card.SetAsFirstSibling();
            var cardImage = card.GetComponent<UnityEngine.UI.Image>(); cardImage.color = Color.white; cardImage.raycastTarget = false;
            var outline = card.GetComponent<UnityEngine.UI.Outline>(); if (!outline) outline = card.gameObject.AddComponent<UnityEngine.UI.Outline>(); outline.effectColor = Gold; outline.effectDistance = new Vector2(2f, -2f);
            var accent = card.Find("Accent"); if (!accent) { accent = new GameObject("Accent", typeof(RectTransform), typeof(UnityEngine.UI.Image)).transform; accent.SetParent(card, false); }
            Place(accent, new Vector2(0, -24), new Vector2(size.x - 72, 4), new Vector2(.5f, 1), new Vector2(.5f, 1));
            accent.GetComponent<UnityEngine.UI.Image>().color = Gold; accent.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
        }
        private static void Text(TMP_Text text, string content, float size, Color color)
        {
            if (!text) return; text.text = content; text.fontSize = size; text.enableAutoSizing = false;
            text.color = color; text.alignment = TextAlignmentOptions.Center; text.raycastTarget = false;
        }
        private static void Button(UnityEngine.UI.Button button, string label)
        {
            var image = button.GetComponent<UnityEngine.UI.Image>(); if (image) { image.color = Navy; image.raycastTarget = true; }
            var outline = button.GetComponent<UnityEngine.UI.Outline>(); if (!outline) outline = button.gameObject.AddComponent<UnityEngine.UI.Outline>(); outline.effectColor = new Color(.66f, .5f, .22f, .9f); outline.effectDistance = new Vector2(1.5f, -1.5f);
            var colors = button.colors; colors.normalColor = Color.white; colors.highlightedColor = new Color(1.25f, 1.45f, 1.4f, 1f); colors.selectedColor = colors.highlightedColor; colors.pressedColor = new Color(.65f, .84f, .75f, 1f); colors.disabledColor = new Color(.5f, .5f, .5f, .55f); colors.fadeDuration = .1f; button.colors = colors;
            var text = button.GetComponentInChildren<TMP_Text>(true); if (text) { Fullscreen(text.transform); Text(text, label, 30, Cream); }
        }
        private static void Label(Transform parent, string name, string text, Vector2 position)
        {
            var component = Require(parent, name).GetComponent<TMP_Text>(); Place(component.transform, position, new Vector2(180, 44)); Text(component, text, 27, Cream); component.alignment = TextAlignmentOptions.Left;
        }
    }
}
#endif

