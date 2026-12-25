| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 3. How-to recipes

Most changes touch a few known files. Run `dotnet test` at the end of every recipe.

## Add a screen

1. Create a class in `Scenes/` that derives from `Scene`.
2. Build a `Menu` in the constructor.
3. In `Update`, call `_menu.Update(Input, Services.Audio)`; in `Draw`, draw `Services.Backdrop` and
   then `_menu.Draw(renderer)`.
4. Open it with `Services.Scenes.Switch(new MyScene(Services))`.

## Add a translated text

1. Add the key to **every** file in `src/TrebucketSiege/Content/Lang/` (en, pt-BR, es, it, de).
2. Use `Text.Get("my.key")`, or `Text.Format("my.key", value)` for texts with `{0}`.
3. The tests fail on missing keys, keys built from enums, different placeholders and characters
   outside Latin-1.

Keep menu texts short: rows have a fixed width. Use `Renderer.DrawWrapped` for long ones.

## Add a language

Copy `en.json`, translate it and register the language in `Localization/LanguageCatalog.cs`.
Alphabets beyond Latin-1 also need new regions in the `.spritefont` files and a font that has them.

## Add an option

1. Add a property to `Settings/GameSettings.cs` and check it in `Sanitize`.
2. Add a method to `Scenes/GameServices.cs` that changes, applies and saves it.
3. Add a row to `Scenes/OptionsScene.cs` and translate its label.

## Add a battle

Add an entry to `Core/Campaign/BattleCatalog.cs`. The fortress is a drawing:

```csharp
new BattleDefinition(FortressId.HillCastle, 3, Terrain.Hill(120f),
    new BattleRules { Machines = 2, Knights = 5 }, new[]
    {
        ".a....SSS",
        ".sss..SSS",
        ".s.s..SSS",
    }),
```

| Symbol | Meaning |
|---|---|
| `w`, `s` | Wooden or stone block |
| `W`, `S` | The same, as part of the main tower, where the leader walks |
| `a` | Archer, standing on the block below |
| `r` | Center of a rival trebuchet (bottom line only) |
| `.` | Empty |

Then translate `briefing.HillCastle.3`. The tests check that the fortress stands by itself, that it
fits in the field and that archers have a floor. `Every_fortress_has_two_battles_in_order` expects
two battles per fortress: update it, and `BattleText.Name`, if you add a third.

## Add a fortress

1. Add a value to `FortressId` and its battles to `BattleCatalog`.
2. Give it colors in `Rendering/FortressPalette.cs`.
3. Give its leader clothes and a hat in `BattleArt.DrawLeader` and `DrawHeadgear`.
4. Translate `fortress.{Name}`, `fortress.{Name}.help`, `leader.{Name}` and its briefings.

## Add a material

1. Add a value to `Material` and its numbers in `MaterialSpec.Of` (`Core/Fortress.cs`).
2. Give it a letter in `FortressLayout.Parse`.
3. Draw it in `BattleArt.DrawBlock` and choose its sound in `BattleScene.OnBlockBroken`.

## Change the difficulty

Change the numbers of the battle in `BattleCatalog` or the defaults in `BattleRules`, then run the
tests: `BalanceTests` simulates hundreds of battles and complains if the first fortress stops
being easy or the last one becomes impossible. `Simulation.WinRate` gives you the numbers.

## Add a sound

1. Add a value to `SoundCue` and its recipe in the constructor of `AudioService`.
2. Play it from a scene, usually in the handler of an event.

## Take screenshots and record videos

- **F2** saves a 1280x720 PNG in `Pictures/Trebucket Siege/`.
- **F3** starts and stops an MP4 in `Videos/Trebucket Siege/`. It needs
  [ffmpeg](https://ffmpeg.org) on the `PATH` (`winget install Gyan.FFmpeg` on Windows; reopen the
  terminal and the IDE afterwards).

Messages and the red recording dot are drawn outside the captured image. Stop with F3 or by
closing the window: killing the process, as the debugger's Stop button does, can leave a broken
file. Videos have no sound, because MonoGame does not expose the mixed audio; for a trailer with
sound use [OBS Studio](https://obsproject.com). The code is in `Rendering/FrameCapture.cs`.

## Publish a release

`scripts/publish.ps1` builds the packages players download. It runs on PowerShell 7.4+
(Windows, Linux or macOS):

1. Change the version in **two** places: `<Version>` in `TrebucketSiege.csproj` and
   `GameInfo.Version` (shown on the menu). The script stops if they disagree.
2. Run `./scripts/publish.ps1` from the repository root. It runs the tests, publishes a
   self-contained Release build per system (players do not need .NET) and packs each one into
   `artifacts/release/<version>/`.
3. Create the `v<version>` tag (for example `v1.1.0`) on GitHub and attach the packages to the release.

The default is every desktop system MonoGame supports: Windows, Linux and macOS, each for x64
and ARM64. Choose fewer with `-Runtimes win-x64, linux-x64`. Release builds do not include the
debug keys (F9/F10). Windows packages are `.zip`; Linux and macOS ones are `.tar.gz`, which
keeps the permission to run the game. The macOS build is not notarized by Apple, so on the
first launch the player has to allow it in the system's privacy and security settings.

The script comes from the skill and finds the project, the name and the version by itself. Its
`-Web` and `-Android` switches need a project for that platform, which this game does not have
yet.
