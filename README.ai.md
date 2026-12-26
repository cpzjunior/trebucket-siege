# AI Index

Machine-oriented semantic index for retrieval agents.

## About the Project

Trebucket Siege: Ballistic Warfare in Motion is a single-player side-view siege action game in C# with MonoGame (DesktopGL, .NET 10). It is a didactic game built with the skill create-didactic-monogame (https://github.com/cpzjunior/skills/tree/main/game-development/create-didactic-monogame): code is fully documented and docs explain decisions. It implements the concept https://github.com/cpzjunior/project-ideas/tree/main/game-concepts/beginner/trebucket-siege-ballistic-warfare-in-motion

The player commands 1 to 3 mobile trebuchets in real time (move, aim, hold to charge, release to fire, cancel the charge, toggle shield, switch machine) and must defeat the enemy leader, who patrols the keep, and every archer and rival trebuchet before the king's deadline. Enemies: archers (arrows from walls), knights (three blows sabotage a bare machine; a raised shield repels them), rival trebuchets (mark the target while charging). Modes: ten-battle campaign over five fortresses and a customizable quick battle.

## Project Facts

* Run: `dotnet run --project src/TrebucketSiege`. Test: `dotnet test`. Solution: `TrebucketSiege.sln` (one game project, one xUnit project).
* `Directory.Build.props`: net10.0, nullable, no implicit usings, warnings as errors; the game project generates XML docs, so public members need `/// <summary>` (CS1591).
* Layer rule: `Core/` is pure C# (System.Numerics) and never references MonoGame.
* World: Y grows up, ground at 0, width 2700; machines move in X 80..1300; fortress starts at X 1650; blocks are 36x36. `Rendering/SiegeCamera.cs` converts to the 1280x720 screen (zoom 0.72, ground at screen Y 606).
* Physics: fixed 1/60 s step, stones use 4 sub-steps, exact constant-acceleration integration, gravity 600, wind as horizontal acceleration (stones only).
* Structures: grid with two rules, repeated until stable: path to the ground (0-1 BFS, `MaxOverhang` 2) and balance per row (center of mass over the feet, at most `MaxLoad` 9 blocks per foot); keep and walls are separate structures; loose blocks become `FallingBlock`s that break on landing; loose blocks never stack.
* Outcome: victory needs the leader (`Core/Units/Leader.cs`) without armor, zero archers and zero rivals; the keep falling (35% of its blocks or less) only publishes `KeepFell`; defeat by losing all machines or by deadline.
* Determinism: one seeded `Random` per `Battle`; same seed and commands give the same `BattleResult`.
* Saves in the folder chosen by `SaveFolder.Find` (application data, else home, else temporary with an on-screen warning): settings.json, campaign.json (list of best times), sanitized on load.
* Texts: `src/TrebucketSiege/Content/Lang/{en,pt-BR,es,it,de}.json`; tests enforce equal keys, enum-derived keys, equal placeholders and Latin-1.
* Debug builds: F9 wins, F10 loses. All builds: F2 screenshot, F3 video (ffmpeg on the PATH), F11 fullscreen. Touch: drag up or down aims, hold and release the stone button to fire, slide away to cancel, arrows move, shield button, tap a machine card to select it (`SiegeTouch`).
* Platforms: desktop (`src/TrebucketSiege`), browser (`src/TrebucketSiege.Web`) and Android (`src/TrebucketSiege.Android`) share the source files; differences are behind `Platform/IGamePlatform.cs`. The last two are not in the solution and need .NET workloads. With touch, menus draw a directional pad, a confirm and a back button (`Rendering/TouchLayout.cs`, `UI/Menu.cs`) and a tap only selects a row; a second tap activates it. `IGamePlatform.Quit` closes the game (Android asks first and ends its process, because MonoGame's `Exit` only sends it to the background).
* Media: in-game captures, English UI, Debug build. Images `docs/media/images/*.png` (1280x720; `video-*.png` are stills of the videos). Videos `docs/media/videos/*.mp4` (H.264, 1280x720, 60 fps, no audio track): video-20261224-234417 River Fort I, video-20261224-234533 Hill Castle I, video-20261224-234958 Windy Pass I. Shown in the README and in chapters 2 and 4.
* Release: `scripts/publish.ps1` (PowerShell 7.4+), one self-contained package per runtime (Windows `.zip`, Linux and macOS `.tar.gz`, each x64 and ARM64); tag `v<version>`. License: MIT. Contribution rules: `CONTRIBUTING.ai.md`.
* Human docs exist in en and pt-BR (`README.pt-BR.md`).

## Content Index

TS-01 slug: architecture topics: layering, pure-core, commands, controllers, event-bus, scenes, records, data-driven-rules, coordinates, camera, determinism, persistence thesis: the battle knows nothing about MonoGame; every actor issues the same commands under the same limits; scenes react to events; rules are data.
source: docs/01-architecture/README.ai.md

TS-02 slug: siege-physics topics: fixed-step, exact-integration, projectile, solve-speed, range-equation, wind, sub-steps, tunneling, structural-support, 0-1-bfs, center-of-mass, load-limit, collapse, damage thesis: constant acceleration has an exact, step-independent solution, and structures need only reachability, balance and a load limit to collapse convincingly.
source: docs/02-siege-physics/README.ai.md

TS-03 slug: how-to topics: add-screen, add-text, add-language, add-option, add-battle, add-fortress, add-material, tune-difficulty, add-sound, screenshot, video, release thesis: common changes are recipes over few files, guarded by tests.
source: docs/03-how-to/README.ai.md

TS-04 slug: campaign topics: enemy-design, fairness, progression, text-map, balance-simulation, engineer-profiles, win-rates, debug-mode thesis: each enemy asks one question, each fortress adds one idea, and simulated win rates order the difficulty.
source: docs/04-campaign/README.ai.md

TS-05 slug: audio topics: procedural-audio, oscillators, noise, envelope, pcm, d-dorian, music-as-data thesis: all audio is synthesized at startup; lower noise rates sound heavier; the menu march is original and limited by tests.
source: docs/05-audio/README.ai.md
