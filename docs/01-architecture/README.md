| 🇺🇸 [en](README.md) | 🇧🇷 [pt-BR](README.pt-BR.md) | 🤖 [ai](README.ai.md) |
|---|---|---|

# 1. Architecture

The game has one big rule: **the battle does not know it is a video game**. `Core/` is plain C#
with no reference to MonoGame. It has no keys, pixels or sounds, so a test can play a whole siege
in milliseconds.

```mermaid
flowchart LR
    Input -->|SiegeCommand| Core
    Core -->|events| Scenes
    Scenes --> Rendering
    Scenes --> Audio
    Settings --> Scenes
    Localization --> Scenes
```

| Folder | Responsibility | May use |
|---|---|---|
| `Core/` | Rules, physics, enemies, campaign | Nothing else |
| `Input/` | Turns devices into commands | Core, camera |
| `Platform/` | What changes between desktop, browser and Android | MonoGame |
| `Rendering/` | Camera, shapes, text, capture | Core |
| `Scenes/`, `UI/` | Screens and menus | Everything |
| `Audio/`, `Localization/`, `Settings/` | Sounds, texts, JSON files | Little or nothing |

In a business application, `Core/` would be the domain layer and the scenes would be the user
interface. The benefit is the same: rules that change for one reason and are tested alone.

## One step of the game

1. `TrebucketSiegeGame.Update` reads the devices once (`InputState`).
2. `BattleScene` asks its controller for a `SiegeCommand`.
3. `Battle.Update(1/60 s, command)` moves everything in a fixed order.
4. The battle publishes events; the scene answers with sounds, splinters and texts.
5. `Draw` reads the battle and draws it. Drawing never changes the battle.

## Commands: everybody plays by the same rules

Keyboard, mouse, gamepad, touch, the rival gunners and the automatic engineer of the balance tests all
produce a `MachineCommand`:

```csharp
public readonly record struct MachineCommand(
    float Move = 0f, float? AimAngle = null, bool Charge = false,
    bool ToggleShield = false, bool CancelCharge = false);
```

A command is a wish. `Trebuchet.Update` applies the limits: moving at 95 units/s, turning at
55°/s, no movement while charging. The mouse asks for an angle far away and still turns at the
same speed as the keyboard, and rival trebuchets use the very same class as yours.

## One game, several platforms

`Platform/IGamePlatform.cs` lists everything that changes between systems: where the saves go,
whether the game can quit, whether it runs in a window, which controls exist.
Scenes ask it questions ("can I quit?") and never check which system they run on.

| Project | Platform class | Saves | Left out |
|---|---|---|---|
| `src/TrebucketSiege` | `DesktopPlatform` | Files | — |
| `src/TrebucketSiege.Web` | `WebPlatform` | The browser's `localStorage` | Captures, "Quit" |
| `src/TrebucketSiege.Android` | `AndroidPlatform` | Files of the app | Captures, window options |

The web and Android projects include the source files of the desktop project, instead of
referencing a library, because each one compiles against a different MonoGame package.

Touch uses the same order. `SiegeTouch` turns fingers into a `SiegeCommand` and knows nothing about battles:
a drag asks for an angle, as the mouse does, and the machine still turns at its own speed.

## Events: the battle speaks, others listen

`Battle` publishes facts such as `WallCollapsed` or `KnightRepelled` in an `EventBus`. The scene
subscribes in `Enter` and disposes the subscriptions in `Exit`. Adding a sound to an event never
touches the rules.

## Rules are data

`BattleRules` is a record with every number that changes between battles, and `BattleCatalog` is a
list. A new battle is a new entry; a difficulty is a `with` expression:

```csharp
return rules with { ArcherError = rules.ArcherError / pressure, ... };
```

## Coordinates

In `Core/`, **Y grows up**, so the formulas match a physics book. On the screen, Y grows down.
`SiegeCamera` is the only class that knows both: `screenY = 606 - worldY * 0.72`. The battlefield is
2700 units wide and the camera shows 1778 of them; the strip at the top shows the rest.

## Repeatable battles

Everything random comes from one seeded `Random`, and the wind is a pure function of time. The same
seed and the same commands replay the same battle, which a test checks. That is what makes balance
by simulation possible ([chapter 4](../04-campaign/README.md)).

## Saves

`settings.json` and `campaign.json` live in the user's application data folder
(`%APPDATA%\TrebucketSiege` on Windows, `~/.config/TrebucketSiege` on Linux). Each object fixes
impossible values after loading (`Sanitize`), so a broken file never stops the game. The campaign
is only a list of best times: its length tells how many battles were won.

If the application data folder is missing or read-only, `SaveFolder` tries the home folder and then a
temporary one, and in that last case the game shows a warning.
