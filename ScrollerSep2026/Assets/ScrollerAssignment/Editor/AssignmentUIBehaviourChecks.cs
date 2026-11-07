#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ScrollerAssignment.Editor
{
    public static class AssignmentUIBehaviourChecks
    {
        [Serializable] private sealed class Check { public string name; public bool passed; public string detail; }
        [Serializable] private sealed class Result { public bool passed; public string scene; public string error; public string cleanupError; public List<Check> checks = new List<Check>(); }

        public static string RunInPlayMode()
        {
            if (!Application.isPlaying || !Mathf.Approximately(Time.timeScale, 1f))
                throw new InvalidOperationException("Fresh, unpaused Play Mode is required.");
            var player = UnityEngine.Object.FindAnyObjectByType<PlayerLife2D>();
            var lifeUI = UnityEngine.Object.FindAnyObjectByType<PlayerLifeUI>();
            var bar = UnityEngine.Object.FindAnyObjectByType<HealthBar>();
            var pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuUI>();
            if (!player || !lifeUI || !bar || !pause || player.IsDead || player.IsInvulnerable)
                throw new InvalidOperationException("Fresh player and shared UI components are required.");
            var oldHealth = player.CurrentHealth;
            var oldPosition = player.transform.position;
            var body = player.GetComponent<Rigidbody2D>();
            var oldVelocity = body ? body.linearVelocity : Vector2.zero;
            var oldRotation = player.transform.rotation;
            var oldTime = Time.timeScale;
            var result = new Result { scene = player.gameObject.scene.path };
            var menuSO = new SerializedObject(pause);
            var uiSO = new SerializedObject(lifeUI);
            var pausePanel = menuSO.FindProperty("pausePanel").objectReferenceValue as GameObject;
            var settingsPanel = menuSO.FindProperty("settingsPanel").objectReferenceValue as GameObject;
            var deathPanel = uiSO.FindProperty("deathPanel").objectReferenceValue as GameObject;
            UnityEngine.UI.Button Button(string name) => menuSO.FindProperty(name).objectReferenceValue as UnityEngine.UI.Button;
            void CheckState(string name, bool passed, string detail)
            {
                result.checks.Add(new Check { name = name, passed = passed, detail = detail });
                if (!passed) throw new InvalidOperationException(name + ": " + detail);
            }
            try
            {
                CheckState("Health source is shared", bar.Player == player && bar.FillImage != null, "The supplied health art observes the actual player.");
                CheckState("First contact damage is accepted", player.TryTakeDamage(1), "One damage unit removes one of the five health units.");
                CheckState("HUD follows player health", player.CurrentHealth == oldHealth - 1 && Mathf.Abs(bar.FillImage.fillAmount - (float)player.CurrentHealth / player.MaxHealth) < .001f, "HealthChanged updates the fill immediately.");
                int afterHit = player.CurrentHealth;
                CheckState("Repeated contact has an invulnerability window", !player.TryTakeDamage(1) && player.CurrentHealth == afterHit && player.IsInvulnerable, "One contact does not drain every heart at once.");
                player.Heal(1);
                CheckState("Healing restores the same HUD", player.CurrentHealth == oldHealth && Mathf.Abs(bar.FillImage.fillAmount - (float)oldHealth / player.MaxHealth) < .001f, "No separate HealthBar health store exists.");

                pause.PauseGame();
                CheckState("Pause freezes gameplay and opens its panel", pause.IsPaused && PauseMenuUI.IsAnyMenuOpen && Time.timeScale == 0f && pausePanel.activeSelf && !settingsPanel.activeSelf, "The shared pause owner controls time and panel state.");
                CheckState("Damage is rejected while paused", !player.TryTakeDamage(1) && player.CurrentHealth == oldHealth, "Paused contacts cannot damage the player.");
                Button("settingsButton").onClick.Invoke();
                CheckState("Options button is wired", pause.IsSettingsOpen && settingsPanel.activeSelf && !pausePanel.activeSelf && Time.timeScale == 0f, "Opening options keeps gameplay paused.");
                Button("backButton").onClick.Invoke();
                CheckState("Back button returns to pause", !pause.IsSettingsOpen && pausePanel.activeSelf && !settingsPanel.activeSelf && Time.timeScale == 0f, "Back does not resume gameplay prematurely.");
                Button("resumeButton").onClick.Invoke();
                CheckState("Resume restores time and closes menus", !pause.IsPaused && !PauseMenuUI.IsAnyMenuOpen && !pausePanel.activeSelf && !settingsPanel.activeSelf && Mathf.Approximately(Time.timeScale, oldTime), "The existing buttons use one menu controller.");

                player.Kill();
                CheckState("Death drives the shared death panel", player.IsDead && player.CurrentHealth == 0 && bar.FillImage.fillAmount == 0f && deathPanel.activeSelf && (!body || !body.simulated), "Health, display and physics agree at zero HP.");
                var respawn = uiSO.FindProperty("respawnButton").objectReferenceValue as UnityEngine.UI.Button;
                respawn.onClick.Invoke();
                CheckState("Respawn button restores health and physics", !player.IsDead && player.CurrentHealth == player.MaxHealth && bar.FillImage.fillAmount == 1f && !deathPanel.activeSelf && (!body || body.simulated), "The same player and HUD return to full health.");
                result.passed = true;
            }
            catch (Exception error) { result.error = error.ToString(); }
            finally
            {
                try
                {
                    if (pause.IsPaused) pause.ResumeGame();
                    player.RestoreFromSave(oldHealth, oldPosition);
                    player.transform.rotation = oldRotation;
                    if (body) body.linearVelocity = oldVelocity;
                    Time.timeScale = oldTime;
                    Physics2D.SyncTransforms();
                    result.checks.Add(new Check { name = "Runtime player and menu state restored", passed = !player.IsDead && !pause.IsPaused && player.CurrentHealth == oldHealth && (player.transform.position - oldPosition).sqrMagnitude < .000001f, detail = "No scenes, prefabs or preferences are saved by this check. The short post-restore invulnerability window is intentional." });
                }
                catch (Exception error) { result.cleanupError = error.ToString(); }
                result.passed &= result.cleanupError == null && result.checks.All(c => c.passed);
            }
            return JsonUtility.ToJson(result, true);
        }
    }
}
#endif
