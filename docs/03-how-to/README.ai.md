# TS-03 How-to

* Screen: class deriving from `Scene` + `Menu`; open with `Services.Scenes.Switch`.
* Text: key in all five `Content/Lang/*.json`; `Text.Get` / `Text.Format`; Latin-1 only.
* Language: JSON + `LanguageCatalog`; other scripts need `.spritefont` regions and font.
* Option: `GameSettings` property + `Sanitize`, `GameServices` setter, `OptionsScene` row.
* Battle: entry in `BattleCatalog.All` with a text map (w/s blocks, W/S keep, a archer, r rival on the bottom line, . empty) + `briefing.{Fortress}.{Number}`; `BattleText.Name` and one test assume two battles per fortress.
* Fortress: `FortressId`, `FortressPalette.Of`, texts `fortress.{Id}`, `.help` and `leader.{Id}`, leader look in `BattleArt.DrawLeader` / `DrawHeadgear`.
* Material: `Material`, `MaterialSpec.Of`, `FortressLayout.Parse`, `BattleArt.DrawBlock`, `BattleScene.OnBlockBroken`.
* Difficulty: numbers in `BattleCatalog` / `BattleRules`; verify with `BalanceTests` and `Simulation.WinRate`.
* Sound: `SoundCue` + recipe in `AudioService`; play from an event handler in a scene.
* Capture: F2 PNG to Pictures/Trebucket Siege, F3 silent MP4 to Videos/Trebucket Siege through ffmpeg; code in `Rendering/FrameCapture.cs`; feedback is drawn outside the frame.
* Release: equal `<Version>` and `GameInfo.Version`, then `scripts/publish.ps1` (PowerShell 7.4+, copied unchanged from the skill); packages in `artifacts/release/<version>/`; tag `v<version>`.
