#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ScrollerAssignment.Editor
{
    public static class ScrollerCombatChecks
    {
        public static string Begin(string reportPath, bool restoreEncounter = true)
        {
            if (!EditorApplication.isPlaying || EditorApplication.isPaused)
                throw new InvalidOperationException("Use fresh, unpaused Level1 Play Mode.");
            if (SceneManager.GetActiveScene().name != "Level1")
                throw new InvalidOperationException("Combat checks are bound to the existing second scene, Level1.");
            if (UnityEngine.Object.FindAnyObjectByType<ScrollerCombatCheckDriver>() != null)
                throw new InvalidOperationException("Combat check already running.");
            string root = "C:/Users/MrDer/Documents/Codex/2026-09-06/computer-plugin-computer-use-openai-bundled-6/work/ScrollerAssignment20261106";
            string full = Path.GetFullPath(reportPath);
            if (!full.StartsWith(Path.GetFullPath(root) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) || File.Exists(full))
                throw new InvalidOperationException("A fresh workspace report path is required.");
            var go = new GameObject("Scroller combat checks (temporary)") { hideFlags = HideFlags.DontSave };
            var driver = go.AddComponent<ScrollerCombatCheckDriver>();
            driver.reportPath = full;
            driver.restoreEncounter = restoreEncounter;
            return "Actual-physics combat test started. Read its completed report before stopping Play Mode.";
        }
    }

    [Serializable] public sealed class ScrollerCombatCheckRow
    {
        public string name;
        public bool passed;
        public string evidence;
    }

    [Serializable] public sealed class ScrollerCombatCheckReport
    {
        public bool completed, passed, cleanupPassed;
        public bool encounterRestoreRequested = true, encounterNotRestoredIntentional;
        public int remainingEnemiesAfterCleanup = -1;
        public string phase, error, startedUtc, finishedUtc;
        public bool actualPhysicsContacts = true;
        public bool projectAssetsModified = false;
        public List<ScrollerCombatCheckRow> checks = new List<ScrollerCombatCheckRow>();
    }

    public sealed class ScrollerCollisionWitness : MonoBehaviour
    {
        public int contacts;
        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (collision.collider.GetComponentInParent<StompEnemy2D>() != null) contacts++;
        }
        private void OnCollisionStay2D(Collision2D collision)
        {
            if (collision.collider.GetComponentInParent<StompEnemy2D>() != null) contacts++;
        }
    }

    public sealed class ScrollerCombatCheckDriver : MonoBehaviour
    {
        public string reportPath;
        public bool restoreEncounter = true;
        private readonly ScrollerCombatCheckReport report = new ScrollerCombatCheckReport();
        private Player controller;
        private PlayerLife2D life;
        private Rigidbody2D playerBody;
        private Collider2D playerCollider;
        private EnemyEncounter2D encounter;
        private StompEnemy2D[] enemies;
        private PauseMenuUI pause;
        private ScrollerCollisionWitness witness;
        private float[] speeds;
        private Vector3 oldPosition;
        private Quaternion oldRotation;
        private int oldHealth;
        private float oldScale;
        private float beganAt, phaseAt;
        private int enemyIndex, targetHits, originalHealthBeforeDrop, damageContactsBefore;
        private int clearedEvents;
        private bool finished, initialized;
        private Vector2 pausedPlayer, pausedEnemy;

        private void Start()
        {
            try
            {
                if (Application.dataPath.Replace('\\', '/') != "C:/Users/MrDer/ScrollerSep2026/Assets")
                    throw new InvalidOperationException("Wrong project.");
                controller = UnityEngine.Object.FindAnyObjectByType<Player>();
                life = controller != null ? controller.GetComponent<PlayerLife2D>() : null;
                playerBody = controller != null ? controller.GetComponent<Rigidbody2D>() : null;
                playerCollider = controller != null ? controller.GetComponent<Collider2D>() : null;
                encounter = UnityEngine.Object.FindAnyObjectByType<EnemyEncounter2D>();
                pause = UnityEngine.Object.FindAnyObjectByType<PauseMenuUI>();
                enemies = UnityEngine.Object.FindObjectsByType<StompEnemy2D>().OrderBy(e => e.transform.position.y).ThenBy(e => e.transform.position.x).ToArray();
                Require(controller != null && life != null && playerBody != null && playerCollider != null && encounter != null && pause != null, "Complete player/encounter/pause setup required.");
                Require(enemies.Length == 4 && encounter.TotalCount == 4 && encounter.RemainingCount == 4 && enemies.All(e => e.RemainingHits == 2), "Fresh four-enemy scene required.");
                Require(!life.IsDead && !PauseMenuUI.IsAnyMenuOpen && Math.Abs(Time.timeScale - 1f) < .001f, "Fresh living, unpaused player required.");
                oldPosition = controller.transform.position; oldRotation = controller.transform.rotation; oldHealth = life.CurrentHealth; oldScale = Time.timeScale;
                speeds = enemies.Select(e => e.speed).ToArray();
                foreach (StompEnemy2D enemy in enemies) enemy.speed = 0f;
                controller.SetTestInput(0f, 0f, false);
                witness = controller.gameObject.AddComponent<ScrollerCollisionWitness>();
                encounter.Cleared += CountCleared;
                initialized = true;
                beganAt = Time.realtimeSinceStartup;
                report.startedUtc = DateTime.UtcNow.ToString("o");
                report.encounterRestoreRequested = restoreEncounter;
                report.encounterNotRestoredIntentional = !restoreEncounter;
                Check("Four enemies initially lock the exit", !encounter.IsCleared && encounter.RemainingCount == 4, "Four assigned live enemies.");
                enemyIndex = 0;
                PrepareDrop(1);
            }
            catch (Exception e) { Finish(false, e.ToString()); }
        }

        private void Require(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
        private void Check(string name, bool passed, string evidence)
        {
            report.checks.Add(new ScrollerCombatCheckRow { name = name, passed = passed, evidence = evidence });
            Require(passed, name + ": " + evidence);
        }
        private void Write()
        {
            if (string.IsNullOrEmpty(reportPath)) return;
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            File.WriteAllText(reportPath, JsonUtility.ToJson(report, true));
        }
        private void Phase(string phase) { report.phase = phase; phaseAt = Time.realtimeSinceStartup; Write(); }
        private void CountCleared() => clearedEvents++;

        private void PlaceFeet(float centerX, float feetY, Vector2 velocity)
        {
            Vector2 centerOffset = (Vector2)playerCollider.bounds.center - playerBody.position;
            float bottomOffset = playerCollider.bounds.min.y - playerBody.position.y;
            playerBody.position = new Vector2(centerX - centerOffset.x, feetY - bottomOffset);
            playerBody.linearVelocity = velocity;
            Physics2D.SyncTransforms();
        }

        private void PrepareDrop(int expectedHits)
        {
            StompEnemy2D enemy = enemies[enemyIndex];
            Bounds b = enemy.GetComponent<BoxCollider2D>().bounds;
            controller.SetTestInput(0f, 0f, false);
            targetHits = expectedHits;
            originalHealthBeforeDrop = life.CurrentHealth;
            PlaceFeet(b.center.x, b.max.y + .38f, new Vector2(0f, -6f));
            // This is a controlled test setup, not a claimed playable route to the enemy.
            Phase("drop");
        }

        private void PrepareSideContact(bool secondContact)
        {
            StompEnemy2D enemy = enemies[1];
            Bounds b = enemy.GetComponent<BoxCollider2D>().bounds;
            float halfWidth = playerCollider.bounds.extents.x;
            damageContactsBefore = witness.contacts;
            controller.SetTestInput(secondContact ? 0f : 1f, 0f, false);
            PlaceFeet(b.min.x - halfWidth - .11f, b.min.y + .025f, new Vector2(8f, 0f));
            Phase(secondContact ? "invulnerability_contact" : "side_contact");
        }

        private void Update()
        {
            if (finished || !initialized) return;
            try
            {
                if (Time.realtimeSinceStartup - beganAt > 25f) throw new TimeoutException("25-second combat test limit.");
                float elapsed = Time.realtimeSinceStartup - phaseAt;
                StompEnemy2D enemy = enemies[enemyIndex];
                switch (report.phase)
                {
                    case "drop":
                        if (enemy.RemainingHits == targetHits)
                        {
                            Check("Descending stomp reduces one hit: " + enemy.name, true, "Remaining hits=" + targetHits + "; actual collision callbacks=" + witness.contacts);
                            Check("Stomp bounces and does not hurt player: " + enemy.name, playerBody.linearVelocity.y > 1f && life.CurrentHealth == originalHealthBeforeDrop, "Vertical velocity=" + playerBody.linearVelocity.y + "; health=" + life.CurrentHealth);
                            if (targetHits == 1) Phase("first_hit_separation");
                            else
                            {
                                Check("Exactly two stomps defeat: " + enemy.name, enemy.IsDefeated && !enemy.GetComponent<BoxCollider2D>().enabled, "Health zero; damaging collider disabled.");
                                if (enemyIndex == 0)
                                {
                                    Check("One defeated enemy keeps exit locked", encounter.RemainingCount == 3 && !encounter.IsCleared, "Remaining=" + encounter.RemainingCount);
                                    originalHealthBeforeDrop = life.CurrentHealth;
                                    PrepareSideContact(false);
                                }
                                else if (++enemyIndex < enemies.Length) PrepareDrop(1);
                                else
                                {
                                    Check("All four unlock exit once", encounter.RemainingCount == 0 && encounter.IsCleared && clearedEvents == 1, "Remaining=" + encounter.RemainingCount + "; clear events=" + clearedEvents);
                                    Check("Defeated enemy cannot count twice", !enemies[0].TryStomp(life) && encounter.RemainingCount == 0 && clearedEvents == 1, "Repeated callback rejected.");
                                    Finish(true, null);
                                }
                            }
                        }
                        else if (elapsed > 1.2f) throw new TimeoutException("Stomp did not land on " + enemy.name + "; position=" + controller.transform.position + "; hits=" + enemy.RemainingHits);
                        break;
                    case "first_hit_separation":
                        CheckOnce("Same descent cannot deal two hits: " + enemy.name, enemy.RemainingHits == 1, "Bounce/separation window.");
                        if (elapsed > .27f) PrepareDrop(0);
                        break;
                    case "side_contact":
                        if (life.CurrentHealth < originalHealthBeforeDrop)
                        {
                            Check("Side contact damages player once", life.CurrentHealth == originalHealthBeforeDrop - 1 && witness.contacts > damageContactsBefore && enemies[1].RemainingHits == 2, "Health=" + life.CurrentHealth + "; real contacts=" + witness.contacts);
                            Check("Side contact knocks player away", controller.IsKnockedBack && playerBody.linearVelocity.x < 0f, "Velocity=" + playerBody.linearVelocity);
                            PrepareSideContact(true);
                        }
                        else if (elapsed > 1.2f) throw new TimeoutException("No side-contact damage.");
                        break;
                    case "invulnerability_contact":
                        if (elapsed > .12f)
                        {
                            Check("Invulnerability rejects repeated physical contact", witness.contacts > damageContactsBefore && life.CurrentHealth == originalHealthBeforeDrop - 1 && life.IsInvulnerable, "Health=" + life.CurrentHealth + "; extra contacts=" + (witness.contacts - damageContactsBefore));
                            controller.SetTestInput(0f, 0f, false);
                            pause.PauseGame();
                            pausedPlayer = playerBody.position; pausedEnemy = enemies[1].GetComponent<Rigidbody2D>().position;
                            Phase("paused");
                        }
                        break;
                    case "paused":
                        if (elapsed > .15f)
                        {
                            Check("Pause freezes combat physics", Time.timeScale == 0f && PauseMenuUI.IsAnyMenuOpen && playerBody.position == pausedPlayer && enemies[1].GetComponent<Rigidbody2D>().position == pausedEnemy, "Player and enemy positions held.");
                            pause.ResumeGame();
                            Check("Resume restores time", Math.Abs(Time.timeScale - 1f) < .001f && !PauseMenuUI.IsAnyMenuOpen, "Normal gameplay resumed.");
                            enemyIndex = 1;
                            PrepareDrop(1);
                        }
                        break;
                }
            }
            catch (Exception e) { Finish(false, e.ToString()); }
        }

        private void CheckOnce(string name, bool passed, string evidence)
        {
            Require(passed, name);
            if (!report.checks.Any(r => r.name == name)) Check(name, true, evidence);
        }

        private void Finish(bool success, string error)
        {
            if (finished) return;
            finished = true;
            bool cleanup = false;
            try
            {
                if (initialized)
                {
                    if (pause != null) pause.ResumeGame();
                    Time.timeScale = oldScale;
                    encounter.Cleared -= CountCleared;
                    if (restoreEncounter) encounter.ResetEncounter();
                    for (int i = 0; i < enemies.Length; i++) enemies[i].speed = speeds[i];
                    if (restoreEncounter) life.RestoreFromSave(oldHealth, oldPosition);
                    else
                    {
                        // RestoreFromSave emits Respawned, which the scene uses to reset enemies.
                        // Keep the real defeats for a course-transition check only when requested.
                        Require(!life.IsDead && life.CurrentHealth <= oldHealth, "Course cleanup requires a living player with restorable health.");
                        life.Heal(oldHealth - life.CurrentHealth);
                        playerBody.position = new Vector2(oldPosition.x, oldPosition.y);
                        controller.transform.position = oldPosition;
                        playerBody.linearVelocity = Vector2.zero;
                        playerBody.angularVelocity = 0f;
                    }
                    controller.transform.rotation = oldRotation;
                    controller.ClearTestInput();
                    Physics2D.SyncTransforms();
                    if (witness != null) Destroy(witness);
                    report.remainingEnemiesAfterCleanup = encounter.RemainingCount;
                    cleanup = life.CurrentHealth == oldHealth && !life.IsDead && encounter.RemainingCount == (restoreEncounter ? 4 : 0) && (controller.transform.position - oldPosition).sqrMagnitude < .000001f;
                }
            }
            catch (Exception e) { error = (error ?? "") + " Cleanup: " + e; }
            report.completed = true; report.passed = success && cleanup; report.cleanupPassed = cleanup; report.error = error; report.finishedUtc = DateTime.UtcNow.ToString("o");
            Write();
            Destroy(gameObject);
        }
    }
}
#endif

