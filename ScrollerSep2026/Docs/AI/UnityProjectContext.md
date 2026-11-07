# ScrollerSep2026

Unity 6000.6.0f1, URP 2D 17.6, uGUI 2.6, Input System 1.20 with both input backends enabled. No Unity MCP package was present during inspection. Local assignment Editor tools expose only fixed authoring/testing operations for this project; they do not evaluate arbitrary code.

The gameplay sequence is the existing `Intro_Truck`, the existing cavern `Level1`, and the original `Level2_Frostworks`. MainMenu remains the entry menu. The truck stays enemy-free. Level1 requires defeating four slimes, each with two separated descending stomps, before the upper-left exit unlocks. Frostworks ends the course and returns to MainMenu.

`Player` owns movement and animation, retaining the original double jump, wall jump and coyote/buffer behaviour. `PlayerLife2D` is the sole health owner. `HealthBar` and `PlayerLifeUI` present its events. `PauseMenuUI` owns pause state. Shared UI lives in the existing `Assets/Give to Sergey/Canvas.prefab`, retaining its GUID; the supplied `download (1).png` provides the health frame/fill. Each gameplay scene binds the UI to its actual frog, not the old square placeholder.

New gameplay is under `Assets/ScrollerAssignment`. `StompEnemy2D` handles patrol/contact/stomp behaviour; `EnemyEncounter2D` owns the exit count; `ScenePortal2D` and `AssignmentTravel` handle interaction and health-preserving scene travel. `AssignmentScene2D` owns fall death and encounter reset on respawn. Frostworks uses a clamped camera and a midway checkpoint.

Existing project layers/sorting layers and Pixel Adventure assets are reused. Do not replace the first two level layouts. Original scripts, scenes and prefabs are backed up outside the project under the Codex workspace `work/ScrollerAssignment20261106/Backups`.

Validation uses live Unity compilation, actual Physics2D combat and jump checks, pause/health callback tests, scene-travel checks and rendered UI review. Reports are kept in that workspace's `Reports` folder. A prepared test is not a passed test; read the completed report before claiming success.

Controls: A/D or arrow keys move; Space jumps (existing double/wall jump retained); E or F uses an exit when nearby; Esc pauses. The cavern exit requires all four enemies. Each enemy takes two separate downward stomps. Side contact causes one point of damage with a short invulnerability window.

For future levels, reuse `Assets/ScrollerAssignment/Prefabs/FrogGameplay.prefab` (movement plus health), `Assets/Give to Sergey/Canvas.prefab` (shared HUD/pause/options/death UI), and `Assets/Give to Sergey/EventSystem.prefab` (one per scene). Add scene-specific portals and camera references. The original Player prefab and first two layouts are preserved.

Completed 2026-11-06. Editor compilation, 13 health/menu checks, 33 physics combat checks, seven queued mouse/keyboard UI-routing checks, all eight sequential Frostworks jumps, health-preserving scene travel, and saved-scene/missing-reference checks passed. Final captures and receipts are in the workspace Reports folder. No standalone release build was requested or run. Temporary request polling is disabled by the workspace COMPLETE marker after handoff.
