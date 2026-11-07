#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Runs the real Player Update/Physics2D through all eight authored jumps.</summary>
[InitializeOnLoad]
public static class FrostworksTraversalChecks
{
    const string Project = "C:/Users/MrDer/ScrollerSep2026";
    const string Reports = "C:/Users/MrDer/Documents/Codex/2026-09-06/computer-plugin-computer-use-openai-bundled-6/work/ScrollerAssignment20261106/Reports";
    [Serializable] sealed class Point { public float x, y; public Point(Vector2 p) { x = p.x; y = p.y; } }
    [Serializable] sealed class Landing
    {
        public int jump;
        public string platform;
        public bool passed;
        public float flightSeconds, approachSeconds, peakFeetY, landingTop, footGap;
        public Point takeoff, landed;
        public int jumpPresses;
    }
    [Serializable] sealed class Sample
    {
        public string phase;
        public int jump, frame;
        public float seconds, feetY;
        public Point position, velocity;
        public bool supported;
        public string support;
    }
    [Serializable] sealed class Report
    {
        public string protocol = "FrostworksActualPlayerJumpRoute-v1";
        public string scene, sceneShaBefore, sceneShaAfter, startedUtc, finishedUtc, reason;
        public bool completed, passed, originalPoseRestored, originalRespawnPointRestored, healthUnchanged, sourceSceneUnchanged;
        public string method = "Eight sequential single jumps through actual Player.Update and automatic Physics2D. SetTestInput supplies direction and exactly one jump press per flight. No teleports, direct velocity jumps, Physics2D.Simulate or double-jump assistance within the route.";
        public int midRouteTeleports = 0; public int testedJumps;
        public float moveSpeed, jumpVelocity, gravityScale;
        public List<Landing> landings = new List<Landing>();
        public List<Sample> samples = new List<Sample>();
        public List<string> errors = new List<string>();
    }
    static Player player;
    static Rigidbody2D body;
    static Collider2D capsule;
    static PlayerLife2D life;
    static Collider2D[] platforms;
    static string path, scenePath;
    static Report report;
    static bool running, leftGround;
    static int jumpIndex, frame, originalHealth, jumpPresses;
    static string phase;
    static float phaseSeconds, flightSeconds, approachSeconds, sampleClock, peakFeetY, targetX, takeoffX;
    static double started;
    static Vector2 oldPosition, oldVelocity, takeoff;
    static Quaternion oldRotation;
    static Transform oldRespawn;
    static UnityEngine.Vector3 oldCameraPosition;
    static Camera oldCamera;
    static int groundMask;

    static FrostworksTraversalChecks() { EditorApplication.playModeStateChanged += OnPlayState; }
    static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static string Sha(string value)
    {
        using (var h = SHA256.Create()) using (var f = File.OpenRead(value))
            return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "").ToLowerInvariant();
    }
    public static string Begin(string revision = "01")
    {
        Need(!running, "A Frostworks traversal is already running.");
        Need(int.TryParse(revision, out int number) && number > 0 && number < 1000, "Use a fresh numeric revision.");
        Need(Application.isPlaying && !EditorApplication.isPaused && !EditorApplication.isCompiling && Mathf.Abs(Time.timeScale - 1) < .001f, "Stable normal Play Mode is required.");
        Need(Application.dataPath.Replace('\\', '/') == Project + "/Assets", "ScrollerSep2026 only.");
        var scene = SceneManager.GetActiveScene();
        Need(scene.name == "Level2_Frostworks" && scene.isLoaded && SceneManager.sceneCount == 1, "Load only the Frostworks scene for this test.");
        scenePath = Project + "/" + scene.path;
        Need(File.Exists(scenePath), "Save the constructed Frostworks scene before Play testing.");
        player = UnityEngine.Object.FindObjectsByType<Player>().Single(p => p.isActiveAndEnabled && p.gameObject.scene == scene);
        body = player.GetComponent<Rigidbody2D>(); capsule = player.GetComponent<Collider2D>(); life = player.GetComponent<PlayerLife2D>();
        Need(body && body.simulated && capsule && life && !life.IsDead && !PauseMenuUI.IsAnyMenuOpen, "Active free player and health model required.");
        var root = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Transform>()).Single(t => t.name == "Frostworks Geometry");
        platforms = root.GetComponentsInChildren<BoxCollider2D>().Where(c => c.name == "Stone support" && c.transform.parent.name.Length >= 2 && char.IsDigit(c.transform.parent.name[0]) && char.IsDigit(c.transform.parent.name[1])).OrderBy(c => c.transform.parent.name).Cast<Collider2D>().ToArray();
        Need(platforms.Length == 8 && platforms.All(p => p.enabled && !p.isTrigger), "Eight active route platform colliders required.");
        groundMask = LayerMask.GetMask("Ground"); Need(groundMask != 0, "Existing Ground layer required.");
        var serialized = new SerializedObject(player);
        float moveSpeed = serialized.FindProperty("moveSpeed").floatValue;
        float jumpVelocity = serialized.FindProperty("jumpForce").floatValue;
        Need(moveSpeed > 0 && jumpVelocity > 0 && body.gravityScale > 0, "Valid authored movement parameters required.");
        Need(Vector2.Distance(body.position, new Vector2(-18.5f, -5.10f)) < .5f, "Begin from the new level's actual spawn; do not reposition an inspecting player.");
        Directory.CreateDirectory(Reports); path = Reports + "/FrostworksTraversal_" + revision + ".json"; Need(!File.Exists(path), "Preserve the existing traversal receipt.");
        oldPosition = body.position; oldVelocity = body.linearVelocity; oldRotation = player.transform.rotation; originalHealth = life.CurrentHealth; oldRespawn = life.RespawnPoint;
        oldCamera = Camera.main; if (oldCamera) oldCameraPosition = oldCamera.transform.position;
        report = new Report { scene = scene.path, sceneShaBefore = Sha(scenePath), startedUtc = DateTime.UtcNow.ToString("o"), moveSpeed = moveSpeed, jumpVelocity = jumpVelocity, gravityScale = body.gravityScale };
        running = true; phase = "spawn_settle"; phaseSeconds = flightSeconds = approachSeconds = sampleClock = 0; jumpIndex = 0; frame = -1; jumpPresses = 0; started = EditorApplication.timeSinceStartup;
        player.SetTestInput(0, 0, false);
        EditorApplication.update += Tick; Application.logMessageReceived += OnLog; Save();
        return path;
    }
    static RaycastHit2D Support()
    {
        var b = capsule.bounds;
        return Physics2D.Raycast(new Vector2(b.center.x, b.min.y + .055f), Vector2.down, .16f, groundMask);
    }
    static bool Supported(out RaycastHit2D hit)
    {
        hit = Support(); return hit.collider && hit.normal.y > .7f && Mathf.Abs(body.linearVelocity.y) < .4f && capsule.bounds.min.y - hit.point.y >= -.035f && capsule.bounds.min.y - hit.point.y < .10f;
    }
    static void SampleNow()
    {
        bool supported = Supported(out var hit);
        report.samples.Add(new Sample { phase = phase, jump = jumpIndex + 1, frame = Time.frameCount, seconds = (float)(EditorApplication.timeSinceStartup - started), feetY = capsule.bounds.min.y, position = new Point(body.position), velocity = new Point(body.linearVelocity), supported = supported, support = hit.collider ? hit.collider.name : null });
    }
    static void BeginApproach()
    {
        phase = "approach"; phaseSeconds = approachSeconds = flightSeconds = 0; jumpPresses = 0; leftGround = false;
        takeoffX = jumpIndex == 0 ? platforms[0].bounds.min.x - 1.15f : platforms[jumpIndex - 1].bounds.max.x - .80f;
        targetX = platforms[jumpIndex].bounds.min.x + .90f;
        Need(targetX < platforms[jumpIndex].bounds.max.x - .70f, "Landing allowance does not fit the measured platform.");
        SampleNow(); Save();
    }
    static void Tick()
    {
        if (!running) return;
        try
        {
            if (!Application.isPlaying) { Finish(false, "Play Mode stopped."); return; }
            if (EditorApplication.timeSinceStartup - started > 60) { Finish(false, "60-second traversal watchdog."); return; }
            if (!player || !body || !capsule || !life || life.IsDead || Time.timeScale <= 0 || PauseMenuUI.IsAnyMenuOpen || report.errors.Count > 0) { Finish(false, "Test interrupted, player died or a runtime error occurred."); return; }
            if (SceneManager.GetActiveScene().name != "Level2_Frostworks") { Finish(false, "Scene changed during route test."); return; }
            if (Time.frameCount == frame) return; frame = Time.frameCount;
            float dt = Time.deltaTime; if (dt <= 0) return; if (dt > .25f) { Finish(false, "Frame time too large for a meaningful jump test."); return; }
            phaseSeconds += dt; sampleClock += dt; if (sampleClock >= .08f) { sampleClock = 0; SampleNow(); }
            if (capsule.bounds.min.y < -7f) { Finish(false, "Player fell beneath the safe lower gallery."); return; }
            if (phase == "spawn_settle")
            {
                player.SetTestInput(0, 0, false);
                if (phaseSeconds >= .3f && Supported(out _)) BeginApproach();
                else if (phaseSeconds > 2f) Finish(false, "Spawn did not settle on its floor.");
                return;
            }
            if (phase == "approach")
            {
                approachSeconds += dt; float dx = takeoffX - body.position.x;
                float input = Mathf.Clamp(dx / (report.moveSpeed * Mathf.Max(.04f, dt)), -1, 1);
                player.SetTestInput(input, 0, false);
                if (Mathf.Abs(dx) <= .11f && Supported(out var support))
                {
                    if (jumpIndex > 0 && support.collider != platforms[jumpIndex - 1]) { Finish(false, "Approach left the expected previous platform."); return; }
                    takeoff = body.position; peakFeetY = capsule.bounds.min.y;
                    player.SetTestInput(1, 0, true); jumpPresses = 1;
                    phase = "flight"; phaseSeconds = 0; SampleNow();
                }
                else if (phaseSeconds > 3f) Finish(false, "Could not reach a grounded takeoff point.");
                return;
            }
            if (phase == "flight")
            {
                flightSeconds += dt; peakFeetY = Mathf.Max(peakFeetY, capsule.bounds.min.y);
                if (body.linearVelocity.y > 1f) leftGround = true;
                float dx = targetX - body.position.x;
                player.SetTestInput(Mathf.Clamp(dx / (report.moveSpeed * Mathf.Max(.05f, dt)), -.25f, 1f), 0, false);
                if (leftGround && phaseSeconds > .2f && Supported(out var hit))
                {
                    if (hit.collider != platforms[jumpIndex]) { Finish(false, "Jump landed on the wrong surface."); return; }
                    phase = "landing_confirm"; phaseSeconds = 0; player.SetTestInput(0, 0, false); SampleNow();
                }
                else if (phaseSeconds > 2f) Finish(false, "Jump did not reach its intended landing.");
                return;
            }
            if (phase == "landing_confirm")
            {
                player.SetTestInput(0, 0, false);
                if (phaseSeconds < .18f) return;
                if (!Supported(out var hit) || hit.collider != platforms[jumpIndex]) { Finish(false, "Landing did not remain supported."); return; }
                float gap = capsule.bounds.min.y - platforms[jumpIndex].bounds.max.y;
                report.landings.Add(new Landing { jump = jumpIndex + 1, platform = platforms[jumpIndex].transform.parent.name, passed = true, flightSeconds = flightSeconds, approachSeconds = approachSeconds, peakFeetY = peakFeetY, landingTop = platforms[jumpIndex].bounds.max.y, footGap = gap, takeoff = new Point(takeoff), landed = new Point(body.position), jumpPresses = jumpPresses });
                report.testedJumps = report.landings.Count; SampleNow(); Save();
                if (++jumpIndex == platforms.Length) { Finish(true, "All eight sequential single jumps landed on their intended platforms."); return; }
                BeginApproach();
            }
        }
        catch (Exception error) { report.errors.Add(error.ToString()); Finish(false, "Traversal driver exception."); }
    }
    static void Finish(bool success, string reason)
    {
        if (!running) return; running = false; EditorApplication.update -= Tick; Application.logMessageReceived -= OnLog;
        report.completed = true; report.reason = reason; report.finishedUtc = DateTime.UtcNow.ToString("o");
        try
        {
            report.healthUnchanged = life && life.CurrentHealth == originalHealth;
            if (player && Application.isPlaying)
            {
                player.ClearTestInput();
                if (life && !report.healthUnchanged) life.RestoreFromSave(originalHealth, oldPosition);
                body.position = oldPosition; player.transform.rotation = oldRotation; body.linearVelocity = oldVelocity;
                if (life && oldRespawn) life.SetRespawnPoint(oldRespawn);
                else if (life)
                {
                    // The gameplay setter intentionally ignores null; this restores the exact runtime fixture state.
                    var serialized = new SerializedObject(life);
                    serialized.FindProperty("respawnPoint").objectReferenceValue = null;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                Physics2D.SyncTransforms();
                if (oldCamera) oldCamera.transform.position = oldCameraPosition;
                report.originalPoseRestored = Vector2.Distance(body.position, oldPosition) < .0001f && Quaternion.Angle(player.transform.rotation, oldRotation) < .01f;
                report.originalRespawnPointRestored = life && life.RespawnPoint == oldRespawn;
            }
            report.sceneShaAfter = Sha(scenePath); report.sourceSceneUnchanged = report.sceneShaAfter == report.sceneShaBefore;
            report.passed = success && report.testedJumps == 8 && report.landings.All(l => l.jumpPresses == 1) && report.originalPoseRestored && report.originalRespawnPointRestored && report.healthUnchanged && report.sourceSceneUnchanged && report.errors.Count == 0;
        }
        catch (Exception error) { report.errors.Add("Cleanup: " + error); report.passed = false; }
        Save();
    }
    static void Save() { File.WriteAllText(path, JsonUtility.ToJson(report, true)); }
    static void OnLog(string text, string stack, LogType type) { if (running && (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)) report.errors.Add(text); }
    static void OnPlayState(PlayModeStateChange state) { if (state == PlayModeStateChange.ExitingPlayMode && running) Finish(false, "Play Mode was stopped by the operator."); }
}
#endif

