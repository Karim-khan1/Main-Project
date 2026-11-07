#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.UI;

namespace ScrollerAssignment.Editor
{
    public static class AssignmentUIInputChecks
    {
        [Serializable] private sealed class Check { public string name, detail; public bool passed; }
        [Serializable] private sealed class Report
        {
            public bool completed, passed, devicesRemoved, playerRestored, originalMenuRestored;
            public string error, cleanupError, scene, method;
            public bool initialApplicationFocused, initialEventSystemFocused, initialBackground;
            public bool pointActionEnabled, clickActionEnabled, submitActionEnabled;
            public int initialScreenWidth, initialScreenHeight, dynamicUpdates, pointEvents, clickEvents, submitEvents, lastStage;
            public bool moduleIsCurrent;
            public Vector2 lastActionPoint;
            public string[] pointControls, clickControls, submitControls;
            public List<Check> checks = new List<Check>();
        }
        private static bool running;

        public static void Begin(string reportPath)
        {
            if (running || !Application.isPlaying || EditorApplication.isPaused || File.Exists(reportPath))
                throw new InvalidOperationException("Fresh live Play Mode and a new report path are required.");
            if (!Path.GetFullPath(reportPath).StartsWith("C:/Users/MrDer/Documents/Codex/2026-09-06/computer-plugin-computer-use-openai-bundled-6/work/ScrollerAssignment20261106/Reports/", StringComparison.OrdinalIgnoreCase)
                && !Path.GetFullPath(reportPath).Replace('\\','/').StartsWith("C:/Users/MrDer/Documents/Codex/2026-09-06/computer-plugin-computer-use-openai-bundled-6/work/ScrollerAssignment20261106/Reports/", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Use the assignment Reports directory.");
            var menu = UnityEngine.Object.FindAnyObjectByType<PauseMenuUI>();
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerLife2D>();
            var system = EventSystem.current;
            var module = system ? system.GetComponent<InputSystemUIInputModule>() : null;
            if (!menu || !player || player.IsDead || !system || !module || !module.isActiveAndEnabled || !menu.IsSettingsOpen || !menu.IsPaused)
                throw new InvalidOperationException("Open Options in the current gameplay scene before running this check.");
            var serialized = new SerializedObject(menu);
            var back = serialized.FindProperty("backButton").objectReferenceValue as UnityEngine.UI.Button;
            var resume = serialized.FindProperty("resumeButton").objectReferenceValue as UnityEngine.UI.Button;
            if (!back || !resume || module.point == null || module.leftClick == null || module.submit == null)
                throw new InvalidOperationException("Expected Back/Resume controls and input actions.");
            var pointAction = module.point.action;
            var clickAction = module.leftClick.action;
            var submitAction = module.submit.action;
            if (pointAction == null || clickAction == null || submitAction == null)
                throw new InvalidOperationException("An assigned InputActionReference cannot resolve its action.");

            var report = new Report
            {
                scene = player.gameObject.scene.path,
                method = "Queued virtual Mouse and Keyboard state events in normal InputSystem Dynamic updates; production InputSystemUIInputModule, GraphicRaycaster and Button handlers. No direct click/submit callbacks invoked during assertions.",
                initialApplicationFocused = Application.isFocused,
                initialEventSystemFocused = system.isFocused,
                initialBackground = Application.runInBackground,
                pointActionEnabled = module.point.action.enabled,
                clickActionEnabled = module.leftClick.action.enabled,
                submitActionEnabled = module.submit.action.enabled,
                initialScreenWidth = Screen.width, initialScreenHeight = Screen.height,
                pointControls = module.point.action.controls.Select(c => c.path).ToArray(),
                clickControls = module.leftClick.action.controls.Select(c => c.path).ToArray(),
                submitControls = module.submit.action.controls.Select(c => c.path).ToArray()
            };
            void Save() => File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
            var oldMouse = Mouse.current; var oldKeyboard = Keyboard.current;
            var oldSelected = system.currentSelectedGameObject;
            var oldCursor = Cursor.lockState; bool oldVisible = Cursor.visible;
            float oldTime = Time.timeScale;
            var body = player.GetComponent<Rigidbody2D>();
            bool oldSimulated = body && body.simulated;
            Vector3 oldPosition = player.transform.position;
            Quaternion oldRotation = player.transform.rotation;
            Vector2 oldVelocity = body ? body.linearVelocity : Vector2.zero;
            float oldAngular = body ? body.angularVelocity : 0f;
            Mouse mouse = null; Keyboard keyboard = null;
            Vector2 desiredPosition = Vector2.zero;
            bool desiredPress = false;
            Key? desiredKey = null;
            int updates = 0, stage = 0, nextUpdate = 3;
            double started = EditorApplication.timeSinceStartup;
            Action beforeInput = null;
            EditorApplication.CallbackFunction tick = null;
            Action<PlayModeStateChange> playChanged = null;
            Action<InputAction.CallbackContext> pointEvent = context => report.pointEvents++;
            Action<InputAction.CallbackContext> clickEvent = context => report.clickEvents++;
            Action<InputAction.CallbackContext> submitEvent = context => report.submitEvents++;

            void Check(string name, bool yes, string detail)
            {
                report.checks.Add(new Check { name = name, passed = yes, detail = detail });
                Save();
                if (!yes) throw new InvalidOperationException(name + ": " + detail);
            }
            Vector2 Target(UnityEngine.UI.Button button)
            {
                Canvas.ForceUpdateCanvases();
                var rect = (RectTransform)button.transform;
                var canvas = button.GetComponentInParent<Canvas>();
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera, rect.TransformPoint(rect.rect.center));
                var hits = new List<RaycastResult>();
                system.RaycastAll(new PointerEventData(system) { position = screen }, hits);
                var first = hits.FirstOrDefault();
                bool correct = first.gameObject && first.gameObject.GetComponentInParent<UnityEngine.UI.Button>() == button;
                Check(button.name + " is top GraphicRaycaster target", correct,
                    "screen=" + screen.ToString("F2") + "; first=" + (first.gameObject ? first.gameObject.name : "none") + "; active=" + button.gameObject.activeInHierarchy);
                return screen;
            }
            void Finish(bool success, string error = null)
            {
                if (!running) return;
                running = false;
                EditorApplication.update -= tick;
                EditorApplication.playModeStateChanged -= playChanged;
                InputSystem.onBeforeUpdate -= beforeInput;
                pointAction.performed -= pointEvent;
                clickAction.performed -= clickEvent;
                submitAction.performed -= submitEvent;
                report.error = error;
                try
                {
                    if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
                    if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
                    if (oldMouse != null && oldMouse.added) oldMouse.MakeCurrent();
                    if (oldKeyboard != null && oldKeyboard.added) oldKeyboard.MakeCurrent();
                    report.devicesRemoved = (mouse == null || !mouse.added) && (keyboard == null || !keyboard.added);
                    if (player)
                    {
                        player.transform.SetPositionAndRotation(oldPosition, oldRotation);
                        if (body) { body.position = oldPosition; body.rotation = oldRotation.eulerAngles.z; body.linearVelocity = oldVelocity; body.angularVelocity = oldAngular; body.simulated = oldSimulated; }
                        Physics2D.SyncTransforms();
                        report.playerRestored = (player.transform.position - oldPosition).sqrMagnitude < .000001f;
                    }
                    // Direct menu methods are used only to restore the user's original Options view.
                    if (menu && Application.isPlaying)
                    {
                        if (menu.IsPaused) menu.ResumeGame();
                        Time.timeScale = 1f;
                        menu.PauseGame(); menu.OpenSettings();
                        report.originalMenuRestored = menu.IsPaused && menu.IsSettingsOpen;
                        if (oldSelected && oldSelected.activeInHierarchy) system.SetSelectedGameObject(oldSelected);
                    }
                    Time.timeScale = oldTime;
                    Application.runInBackground = report.initialBackground;
                    Cursor.lockState = oldCursor; Cursor.visible = oldVisible;
                }
                catch (Exception exception) { report.cleanupError = exception.ToString(); }
                report.completed = true;
                report.dynamicUpdates = updates;
                report.passed = success && report.checks.All(c => c.passed) && report.devicesRemoved && report.playerRestored && report.originalMenuRestored && report.cleanupError == null;
                Save();
            }

            beforeInput = () =>
            {
                if (!running || InputState.currentUpdateType != InputUpdateType.Dynamic) return;
                updates++;
                mouse.MakeCurrent(); keyboard.MakeCurrent();
                InputSystem.QueueStateEvent(mouse, new MouseState { position = desiredPosition }.WithButton(MouseButton.Left, desiredPress));
                InputSystem.QueueStateEvent(keyboard, desiredKey.HasValue ? new KeyboardState(desiredKey.Value) : new KeyboardState());
            };
            playChanged = change => { if (change == PlayModeStateChange.ExitingPlayMode) Finish(false, "Play Mode exited during UI input check."); };
            tick = () =>
            {
                if (!running) return;
                try
                {
                    if (EditorApplication.timeSinceStartup - started > 15) throw new TimeoutException("15-second UI input deadline. Dynamic input updates=" + updates + "; stage=" + stage);
                    if (!Application.isPlaying || !menu || !system || !module) throw new InvalidOperationException("UI or Play Mode changed during check.");
                    report.lastStage = stage;
                    report.moduleIsCurrent = system.currentInputModule == module;
                    report.lastActionPoint = module.point.action.ReadValue<Vector2>();
                    if (updates < nextUpdate) return;
                    switch (stage)
                    {
                        case 0: desiredPosition = Target(back); break;
                        case 1: desiredPress = true; break;
                        case 2: desiredPress = false; break;
                        case 3: Check("Mouse Back click returns Options to Pause", menu.IsPaused && !menu.IsSettingsOpen && Time.timeScale == 0f, "Actual UI input pipeline state after release."); desiredPosition = Target(resume); break;
                        case 4: desiredPress = true; break;
                        case 5: desiredPress = false; break;
                        case 6: Check("Mouse Resume click unpauses", !menu.IsPaused && !PauseMenuUI.IsAnyMenuOpen && Time.timeScale == 1f, "Actual UI input pipeline state after release."); desiredKey = Key.Escape; break;
                        case 7: desiredKey = null; break;
                        case 8: Check("Keyboard Escape opens Pause", menu.IsPaused && !menu.IsSettingsOpen && Time.timeScale == 0f, "PauseMenuUI received Keyboard.current Escape from normal Dynamic input update."); Check("Resume is selected for navigation", system.currentSelectedGameObject == resume.gameObject, "Pause menu's default selection is the Resume button."); desiredKey = Key.Enter; break;
                        case 9: desiredKey = null; break;
                        case 10: Check("Keyboard Enter submits Resume", !menu.IsPaused && !PauseMenuUI.IsAnyMenuOpen && Time.timeScale == 1f, "InputSystemUIInputModule submit action reached the selected Resume button."); Finish(true); return;
                    }
                    stage++; nextUpdate = updates + 3;
                }
                catch (Exception error) { Finish(false, error.ToString()); }
            };
            try
            {
                running = true;
                mouse = InputSystem.AddDevice<Mouse>("Scroller UI test mouse");
                keyboard = InputSystem.AddDevice<Keyboard>("Scroller UI test keyboard");
                Application.runInBackground = true;
                Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
                if (body) body.simulated = false;
                module.point.action.performed += pointEvent;
                module.leftClick.action.performed += clickEvent;
                module.submit.action.performed += submitEvent;
                InputSystem.onBeforeUpdate += beforeInput;
                EditorApplication.update += tick;
                EditorApplication.playModeStateChanged += playChanged;
                Save();
            }
            catch (Exception error) { Finish(false, error.ToString()); throw; }
        }
    }
}
#endif

