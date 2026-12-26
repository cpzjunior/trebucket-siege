# TS-01 Architecture

Rule: `Core/` has no MonoGame reference; dependencies point only into Core. `Input` maps devices to `SiegeCommand`; `Scenes` host the battle and react to events; `Rendering` draws read-only state; `Audio`, `Localization`, `Settings` are services wired by hand in `TrebucketSiegeGame.LoadContent` and passed as `GameServices`.

Frame: `InputState.Update` → `BattleScene.Update` → `ISiegeController.GetCommand(IBattleView)` → `Battle.Update(dt, command)` → events → `Draw`. Order inside `Battle.Update`: selection, player machines, rivals (`RivalGunner`), knights, archers, falling archers, stones, arrows, falling blocks, end check.

Commands: `SiegeCommand(MachineCommand Machine, int? Select, bool SelectNext)`; `MachineCommand(Move, AimAngle, Charge, ToggleShield, CancelCharge)`. Releasing `Charge` fires. Unselected machines receive `CancelCharge`, so switching never fires. `Trebuchet.Update` enforces limits for players, rivals and `AutoEngineer`.

Events (`Core/Events/BattleEvents.cs`): BattleStarted, StoneFired, StoneLanded, BlockBroken, WallCollapsed, ArrowShot, RivalAiming, KnightSentOut, MachineHit, MachineSabotaged, KnightRepelled, MachineLost, EnemyDefeated, KeepFell, LeaderHit, BattleEnded. Scenes subscribe in `Enter`, dispose in `Exit`. Shield and selection sounds come from state comparison in `BattleScene`.

Data: `BattleRules` (record), `BattleCatalog.All` (ten `BattleDefinition`s), `Difficulties.Apply` (`with`). Quick battles use the second battle of each fortress.

Coordinates: Core Y up; `SiegeCamera` is the only converter. Determinism: seeded `Random`, `Wind.At(time)` pure. Persistence: `JsonFileStore<T>` with `Sanitize`; missing or broken files give defaults; `SaveFolder.Find` picks the first writable folder (application data, home, temporary with the `saves.temporary` warning).

Platforms: `Platform/IGamePlatform.cs` abstracts what differs between systems (saves through `ISaveStorage`, capture through `IFrameCapture?`, screen setup, quit, window, control schemes, pause in background); `DesktopPlatform`, `WebPlatform` (`src/TrebucketSiege.Web`) and `AndroidPlatform` (`src/TrebucketSiege.Android`) implement it. Touch: `TouchSiegeController` feeds `SiegeTouch` (relative vertical drag asks for an angle, 0.2 degrees per pixel; fire button held charges, released fires, slid away cancels; arrows, shield, machine cards). `ControlScheme.Touch` is the default on phones. Button areas are in `Rendering/TouchLayout.cs`, shared by drawing and input. Texts that name keys have a `.touch` version (`GameServices.Hint`).
