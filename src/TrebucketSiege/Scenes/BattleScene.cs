using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using TrebucketSiege.Audio;
using TrebucketSiege.Core;
using TrebucketSiege.Core.Campaign;
using TrebucketSiege.Core.Controllers;
using TrebucketSiege.Core.Events;
using TrebucketSiege.Core.Units;
using TrebucketSiege.Input;
using TrebucketSiege.Rendering;
using TrebucketSiege.Settings;
using TrebucketSiege.UI;
using NVector2 = System.Numerics.Vector2;

namespace TrebucketSiege.Scenes;

/// <summary>What a battle needs to start, and what happens afterwards.</summary>
/// <param name="Battle">Fortress and ground.</param>
/// <param name="Rules">Rules to use.</param>
/// <param name="Seed">Seed of everything random.</param>
/// <param name="OnFinished">Creates the scene shown after the battle.</param>
public sealed record BattleSetup(
    BattleDefinition Battle,
    BattleRules Rules,
    int Seed,
    Func<BattleResult, IScene> OnFinished);

/// <summary>
/// Hosts one <see cref="Battle"/>: feeds it commands, listens to its events for sound and visual
/// feedback, and draws it. The rules live in Core, not here.
/// </summary>
public sealed class BattleScene : Scene
{
    private const float MaxDeltaSeconds = 1f / 30f;
    private const float OverSeconds = 3f;
    private const float HelpSeconds = 12f;
    private const float WatchImpactSeconds = 0.9f;

    private readonly BattleSetup _setup;
    private readonly EventBus _events = new();
    private readonly Battle _battle;
    private readonly FortressPalette _palette;
    private readonly SiegeCamera _camera = new();
    private readonly BattleHud _hud;
    private readonly Menu _pauseMenu;
    private readonly List<IDisposable> _subscriptions = new();
    private readonly BattleEffects _effects = new();

    private ISiegeController _controller = null!;
    private bool _paused;
    private float _time;
    private float _overElapsed;
    private float _watchImpact;
    private bool _shieldWasUp;
    private bool _wasCharging;
    private int _lastSelected;

    /// <summary>Creates the battle described by the setup.</summary>
    /// <param name="services">Shared game services.</param>
    /// <param name="setup">Battle, rules and what happens afterwards.</param>
    public BattleScene(GameServices services, BattleSetup setup)
        : base(services)
    {
        _setup = setup;
        _battle = new Battle(setup.Battle, setup.Rules, setup.Seed, _events);
        _palette = FortressPalette.Of(setup.Battle.Fortress);
        _hud = new BattleHud(services.Localizer, setup.Battle.Fortress);
        _pauseMenu = new Menu { Top = 320f, OnBack = Resume }
            .Add(new ButtonItem(() => Text.Get("pause.resume"), Resume))
            .Add(new ButtonItem(() => Text.Get("pause.options"), () => Services.Scenes.Switch(new OptionsScene(Services, this))))
            .Add(new ButtonItem(() => Text.Get("pause.quit"), () => Services.Scenes.Switch(new MainMenuScene(Services))));
    }

    /// <inheritdoc />
    public override bool PlaysMenuMusic => _paused;

    /// <inheritdoc />
    public override void Enter()
    {
        // Re-read on every entry: the player may have changed them in pause → options.
        _controller = SiegeControllerFactory.Create(Services.Settings.Control, Input, _camera);
        _effects.Enabled = Services.Settings.VisualEffects;

        On<BattleStarted>(_ => Play(SoundCue.Horn));
        On<StoneFired>(shot => Play(SoundCue.Launch, volume: shot.FromPlayer ? 1f : 0.7f));
        On<StoneLanded>(OnStoneLanded);
        On<BlockBroken>(OnBlockBroken);
        On<WallCollapsed>(OnWallCollapsed);
        On<ArrowShot>(_ => Play(SoundCue.Arrow));
        On<RivalAiming>(_ => Play(SoundCue.Warning));
        On<KnightSentOut>(_ => Play(SoundCue.KnightHorn));
        On<MachineHit>(OnMachineHit);
        On<MachineSabotaged>(OnMachineSabotaged);
        On<KnightRepelled>(repelled =>
        {
            Play(SoundCue.Repelled);
            _effects.AddText(repelled.Position + new NVector2(0f, 70f), Text.Get("battle.repelled"), Services.Renderer.Theme.Good);
        });
        On<MachineLost>(OnMachineLost);
        On<EnemyDefeated>(OnEnemyDefeated);
        On<KeepFell>(_ => OnKeepFell());
        On<LeaderHit>(OnLeaderHit);
        On<BattleEnded>(ended => Play(ended.Result.IsVictory ? SoundCue.Victory : SoundCue.Defeat));
    }

    /// <inheritdoc />
    public override void Exit()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }

        _subscriptions.Clear();
    }

    /// <inheritdoc />
    public override void Update(float deltaSeconds)
    {
        var dt = MathF.Min(deltaSeconds, MaxDeltaSeconds);
        if (_paused)
        {
            _pauseMenu.Update(Input, Services.Audio);
            return;
        }

        if ((Input.Pause || PauseButtonTapped()) && _battle.Phase != BattlePhase.Over)
        {
            Pause();
            return;
        }

        if (GameInfo.IsDebugBuild && _battle.Phase != BattlePhase.Over && (Input.DebugForceWin || Input.DebugForceLoss))
        {
            _battle.ForceEnd(Input.DebugForceWin);
        }

        if (!Input.WindowIsActive)
        {
            // In the background every button counts as released, and releasing the charge fires.
            _battle.Selected.CancelCharge();
        }

        _battle.Update(dt, _controller.GetCommand(_battle, dt));
        PlaySelectionSounds();

        _time += dt;
        _effects.Update(dt);
        _hud.Update(dt);
        UpdateCamera(dt);
        SmokeFromDamagedMachines();

        if (_battle.Result is { } result)
        {
            _overElapsed += dt;
            if (_overElapsed >= OverSeconds)
            {
                Services.Scenes.Switch(_setup.OnFinished(result));
            }
        }
    }

    /// <inheritdoc />
    public override void Draw(Renderer renderer)
    {
        _camera.Shake = _effects.ShakeOffset;

        BattleArt.DrawSky(renderer, _palette, _camera.Left, _time, _battle.WindNow);
        foreach (var rival in _battle.Rivals)
        {
            DrawMachine(renderer, rival, MachineArt.EnemyBanner);
        }

        BattleArt.DrawFortress(renderer, _palette, _camera, _battle.Fortress);
        BattleArt.DrawGround(renderer, _palette, _camera, _battle.Terrain, _setup.Battle.Fortress, _time);
        _effects.DrawRubble(renderer, _camera);

        foreach (var archer in _battle.Archers)
        {
            BattleArt.DrawArcher(renderer, _camera.ToScreen(archer.Position), archer.ReloadRemaining < 0.6f);
        }

        DrawLeader(renderer);
        DrawRivalMarks(renderer);
        for (var i = 0; i < _battle.Machines.Count; i++)
        {
            DrawMachine(renderer, _battle.Machines[i], MachineArt.PlayerBanner);
            DrawMachineLabel(renderer, i);
        }

        foreach (var knight in _battle.Knights)
        {
            BattleArt.DrawKnight(renderer, _camera.ToScreen(knight.X, _battle.Terrain.HeightAt(knight.X)), knight, _time);
        }

        DrawAimGuide(renderer);
        foreach (var arrow in _battle.Arrows)
        {
            BattleArt.DrawArrow(renderer, _camera.ToScreen(arrow.Position), arrow.Velocity);
        }

        foreach (var stone in _battle.Stones)
        {
            DrawStone(renderer, stone);
        }

        _effects.DrawParticles(renderer, _camera);
        _effects.DrawTexts(renderer, _camera);
        _hud.Draw(renderer, _battle, _camera);
        DrawMessages(renderer);
        DrawTouchControls(renderer);

        if (_paused)
        {
            ScreenDrawing.Dim(renderer);
            ScreenDrawing.DrawTitle(renderer, Text.Get("pause.title"), 180f);
            _pauseMenu.Draw(renderer);
        }
    }

    /// <summary>Opens the pause menu, unless the battle is over or already paused.</summary>
    public void Pause()
    {
        if (_paused || _battle.Phase == BattlePhase.Over)
        {
            return;
        }

        _paused = true;

        // Releasing the button inside the menu would otherwise fire on the way back.
        _battle.Selected.CancelCharge();
        _pauseMenu.Select(0);
        Play(SoundCue.MenuBack);
    }

    /// <summary>True on the frame a finger taps the pause button.</summary>
    private bool PauseButtonTapped() => Input.Touches.Any(touch => touch.Started && TouchLayout.IsOnPause(touch.Position));

    /// <summary>The buttons below the field, and the pause button.</summary>
    private void DrawTouchControls(Renderer renderer)
    {
        var theme = renderer.Theme;
        if (Services.Settings.Control == ControlScheme.Touch || Input.UsingTouch)
        {
            renderer.FillCircle(TouchLayout.Pause, TouchLayout.PauseRadius, theme.Panel * 0.8f);
            renderer.FillRect(TouchLayout.Pause.X - 10f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
            renderer.FillRect(TouchLayout.Pause.X + 3f, TouchLayout.Pause.Y - 11f, 7f, 22f, theme.Text);
        }

        if (_controller is not TouchSiegeController { Touch: { } touch } || _battle.Phase == BattlePhase.Over)
        {
            return;
        }

        var machine = _battle.Selected;
        DrawMoveButton(renderer, TouchLayout.MoveLeft, -1f, touch.Move < 0f);
        DrawMoveButton(renderer, TouchLayout.MoveRight, 1f, touch.Move > 0f);

        DrawDisc(renderer, TouchLayout.Shield, TouchLayout.ShieldRadius, machine.ShieldUp);
        var wood = machine.Shield < Trebuchet.MinShieldToRaise && !machine.ShieldUp ? theme.TextDim * 0.4f : new Color(206, 160, 96);
        var top = TouchLayout.Shield - new Vector2(0f, 22f);
        renderer.FillRect(top.X - 18f, top.Y, 36f, 24f, wood);
        for (var i = 0; i < 20; i++)
        {
            renderer.FillRect(top.X - 18f + i * 0.9f, top.Y + 24f + i, 36f - i * 1.8f, 1.5f, wood);
        }

        DrawDisc(renderer, TouchLayout.Fire, TouchLayout.FireRadius, touch.IsFireHeld);
        renderer.FillCircle(TouchLayout.Fire, 26f, machine.IsReady ? new Color(214, 208, 196) : theme.TextDim * 0.4f);
    }

    private static void DrawMoveButton(Renderer renderer, Vector2 center, float side, bool isHeld)
    {
        DrawDisc(renderer, center, TouchLayout.MoveRadius, isHeld);
        for (var i = 0; i < 24; i++)
        {
            renderer.FillRect(center.X + side * (14f - i) - 1f, center.Y - i * 0.85f, 1.5f, i * 1.7f, renderer.Theme.Text);
        }
    }

    /// <summary>The body of a button; a light edge says that a finger holds it.</summary>
    private static void DrawDisc(Renderer renderer, Vector2 center, float radius, bool isHeld)
    {
        renderer.FillCircle(center, radius, isHeld ? renderer.Theme.Accent : renderer.Theme.Text * 0.55f);
        renderer.FillCircle(center, radius - 3f, renderer.Theme.Panel);
    }

    /// <summary>One line over the power bar; with touch it shrinks to stay between the buttons.</summary>
    private void DrawHelpLine(Renderer renderer, string text, Color color)
    {
        var scale = Services.Settings.Control == ControlScheme.Touch
            ? MathF.Min(0.6f, 700f / renderer.UiFont.MeasureString(text).X)
            : 0.6f;
        renderer.DrawText(renderer.UiFont, text, new Vector2(640f, 628f + (0.6f - scale) * renderer.UiFont.LineSpacing / 2f), color, TextAlign.Center, scale);
    }

    /// <summary>Subscribes until the scene is left.</summary>
    private void On<TEvent>(Action<TEvent> handler) => _subscriptions.Add(_events.Subscribe(handler));

    /// <summary>Plays an effect with a slightly different pitch each time, so repeated hits do not sound mechanical.</summary>
    private void Play(SoundCue cue, float volume = 1f) =>
        Services.Audio.Play(cue, pitch: 0.12f - 0.24f * (float)Random.Shared.NextDouble(), volume: volume);

    /// <summary>
    /// Shows the selected machine with most of the field ahead of it, follows the player's stones
    /// and stays a moment where they land: seeing the miss is what teaches the next shot.
    /// </summary>
    private void UpdateCamera(float dt)
    {
        var selected = _battle.Selected.X - 100f;
        if (_battle.Phase == BattlePhase.Ready)
        {
            // Starts on the fortress and lets the player look at it before gliding back.
            if (_time > 0.7f)
            {
                _camera.Glide(selected, dt, 2.2f);
            }

            return;
        }

        var stone = _battle.Stones.LastOrDefault(s => s.FromPlayer);
        if (stone is not null)
        {
            _watchImpact = WatchImpactSeconds;
            _camera.Glide(MathF.Max(selected, stone.Position.X - SiegeCamera.ViewWidth * 0.62f), dt, 5f);
            return;
        }

        _watchImpact -= dt;
        if (_watchImpact <= 0f && _battle.Phase != BattlePhase.Over)
        {
            _camera.Glide(selected, dt, 3f);
        }
    }

    /// <summary>The battle has no events for the player's own choices, so the scene compares states.</summary>
    private void PlaySelectionSounds()
    {
        if (_battle.SelectedIndex != _lastSelected)
        {
            _lastSelected = _battle.SelectedIndex;
            _shieldWasUp = _battle.Selected.ShieldUp;
            _wasCharging = false;
            Services.Audio.Play(SoundCue.SelectMachine);
        }

        // A charge that ended without a shot or a shield was canceled by the player.
        var machine = _battle.Selected;
        if (_wasCharging && !machine.IsCharging && machine.ReloadRemaining <= 0f && machine.ShieldUp == _shieldWasUp && !machine.IsSabotaged)
        {
            Services.Audio.Play(SoundCue.MenuBack);
        }

        _wasCharging = machine.IsCharging;

        if (_battle.Selected.ShieldUp != _shieldWasUp)
        {
            _shieldWasUp = _battle.Selected.ShieldUp;
            Services.Audio.Play(SoundCue.ShieldMove);
        }
    }

    /// <summary>Smoke says which machine is in trouble without looking at the bars.</summary>
    private void SmokeFromDamagedMachines()
    {
        foreach (var machine in _battle.Machines.Concat(_battle.Rivals))
        {
            var chance = !machine.IsAlive ? 0.1f : machine.IsSabotaged ? 0.2f : machine.Health < machine.MaxHealth * 0.35f ? 0.05f : 0f;
            if (chance > 0f && Random.Shared.NextDouble() < chance)
            {
                _effects.Dust(new NVector2(machine.X, _battle.Terrain.HeightAt(machine.X) + 50f), new Color(60, 58, 60), 1);
            }
        }
    }

    /// <summary>Dust, and a shake that depends on what was hit.</summary>
    private void OnStoneLanded(StoneLanded landed)
    {
        Play(SoundCue.Impact, landed.HitSomething ? 1f : 0.6f);
        _effects.Dust(landed.Position, _palette.Soil, 7);
        _effects.Shake(landed.HitSomething ? 6f : 2f);
    }

    /// <summary>Splinters of the right material, and rubble on the ground.</summary>
    private void OnBlockBroken(BlockBroken broken)
    {
        var color = broken.Material == Material.Wood ? _palette.Wood : _palette.Stone;
        Play(broken.Material == Material.Wood ? SoundCue.WoodBreak : SoundCue.StoneBreak, 0.7f);
        _effects.Debris(broken.Position, color, 9);
        _effects.Dust(broken.Position, color, 2);
        _effects.Rubble(broken.Position.X, _battle.Terrain, color);
    }

    /// <summary>A deep rumble and a cheer for the big ones.</summary>
    private void OnWallCollapsed(WallCollapsed collapse)
    {
        if (collapse.Count < 3)
        {
            return;
        }

        Play(SoundCue.Collapse);
        _effects.Shake(MathF.Min(12f, 3f + collapse.Count));
        _effects.AddText(collapse.Position + new NVector2(0f, 40f), Text.Format("battle.collapse", collapse.Count), Services.Renderer.Theme.Accent, 0.7f);
    }

    /// <summary>Different sounds and numbers for the shield and for the machine.</summary>
    private void OnMachineHit(MachineHit hit)
    {
        if (hit.Absorbed > 0f)
        {
            Play(SoundCue.ShieldHit);
        }

        if (hit.Damage >= 0.5f)
        {
            Play(SoundCue.MachineHit, hit.Damage > 10f ? 1f : 0.55f);
            _effects.AddText(hit.Position, $"-{hit.Damage:0}", Services.Renderer.Theme.Bad, hit.Damage > 10f ? 0.8f : 0.55f);
            _effects.Debris(hit.Position, new Color(120, 80, 46), hit.Damage > 10f ? 12 : 3);
        }

        if (hit.Damage > 10f)
        {
            _effects.Shake(9f);
        }
    }

    /// <summary>Tells which machine is out of action.</summary>
    private void OnMachineSabotaged(MachineSabotaged sabotage)
    {
        Play(SoundCue.Sabotage);
        _effects.AddText(sabotage.Position + new NVector2(0f, 70f), Text.Get("battle.sabotaged"), Services.Renderer.Theme.Bad, 0.75f);
    }

    /// <summary>The end of a machine: a big cloud of splinters.</summary>
    private void OnMachineLost(MachineLost lost)
    {
        Play(SoundCue.Collapse);
        _effects.Shake(14f);
        _effects.Debris(lost.Position, new Color(120, 80, 46), 40);
        _effects.Dust(lost.Position, new Color(80, 70, 66), 12);
        _effects.AddText(lost.Position + new NVector2(0f, 60f), Text.Get("battle.machineLost"), Services.Renderer.Theme.Bad, 0.8f);
    }

    /// <summary>The name of the enemy, so the player learns what was hit.</summary>
    private void OnEnemyDefeated(EnemyDefeated defeated)
    {
        Play(SoundCue.EnemyDefeated);
        _effects.AddText(defeated.Position + new NVector2(0f, 20f), Text.Get($"enemy.{defeated.Kind}"), Services.Renderer.Theme.Good);
        if (defeated.Kind == EnemyKind.Rival)
        {
            _effects.Debris(defeated.Position, new Color(120, 80, 46), 30);
        }
    }

    /// <summary>Tells how much armor the leader has left; his defeat has its own message.</summary>
    private void OnLeaderHit(LeaderHit hit)
    {
        Play(SoundCue.ShieldHit);
        _effects.Dust(hit.Position, new Color(200, 190, 170), 5);
        if (hit.ArmorLeft > 0)
        {
            var text = Text.Format("battle.leaderHit", hit.ArmorLeft, _battle.Leader.MaxArmor);
            _effects.AddText(hit.Position + new NVector2(0f, 45f), text, Services.Renderer.Theme.Accent, 0.75f);
        }
    }

    /// <summary>The loudest moment of a battle, even if the leader gets up again.</summary>
    private void OnKeepFell()
    {
        Play(SoundCue.KeepFell);
        _effects.Shake(18f);
    }

    /// <summary>The leader, with a mark over his head while he must still be defeated.</summary>
    private void DrawLeader(Renderer renderer)
    {
        var leader = _battle.Leader;
        var feet = _camera.ToScreen(leader.Position);
        BattleArt.DrawLeader(renderer, feet, leader, _setup.Battle.Fortress, _time);
        if (!leader.IsAlive || _battle.Phase == BattlePhase.Over)
        {
            return;
        }

        var bounce = MathF.Sin(_time * 4f) * 3f;
        for (var i = 0; i < 8; i++)
        {
            renderer.FillRect(feet.X - 8f + i, feet.Y - 68f + bounce + i, 16f - i * 2f, 1.5f, MachineArt.EnemyBanner);
        }
    }

    /// <summary>A working machine, or its wreck.</summary>
    private void DrawMachine(Renderer renderer, Trebuchet machine, Color banner)
    {
        var ground = _camera.ToScreen(machine.X, _battle.Terrain.HeightAt(machine.X));
        if (machine.IsAlive)
        {
            MachineArt.Draw(renderer, ground, SiegeCamera.Zoom, MachineArt.PoseOf(machine, banner));
            return;
        }

        var wood = new Color(70, 48, 32);
        renderer.FillRotatedRect(ground + new Vector2(-10f, -8f), 58f, 7f, wood, 0.25f);
        renderer.FillRotatedRect(ground + new Vector2(12f, -7f), 50f, 7f, wood, -0.35f);
        renderer.FillRotatedRect(ground + new Vector2(2f, -14f), 34f, 6f, wood, 1.1f);
        renderer.FillCircle(ground + new Vector2(-24f, -6f), 9f, wood);
    }

    /// <summary>Number and health over a machine; an arrow marks the selected one.</summary>
    private void DrawMachineLabel(Renderer renderer, int index)
    {
        var machine = _battle.Machines[index];
        if (!machine.IsAlive)
        {
            return;
        }

        var theme = renderer.Theme;
        var top = _camera.ToScreen(machine.X, _battle.Terrain.HeightAt(machine.X) + 176f);
        var selected = index == _battle.SelectedIndex;
        if (_battle.Machines.Count > 1)
        {
            renderer.DrawText(renderer.UiFont, $"{index + 1}", top - new Vector2(0f, 24f), selected ? theme.Accent : theme.Text * 0.8f, TextAlign.Center, 0.7f);
        }

        var health = machine.Health / machine.MaxHealth;
        renderer.FillRect(top.X - 26f, top.Y, 52f, 5f, Color.Black * 0.5f);
        renderer.FillRect(top.X - 26f, top.Y, 52f * health, 5f, health > 0.35f ? theme.Good : theme.Bad);
        if (selected)
        {
            for (var i = 0; i < 6; i++)
            {
                renderer.FillRect(top.X - 6f + i, top.Y + 9f + i, 12f - i * 2f, 1.5f, theme.Accent);
            }
        }

        if (machine.IsSabotaged)
        {
            var left = machine.SabotageRemaining / _battle.Rules.SabotageSeconds;
            renderer.FillRect(top.X - 26f, top.Y + 7f, 52f * left, 4f, new Color(255, 170, 90));
        }
    }

    /// <summary>Where a rival aims: a ring that closes on the ground. Standing on it is a bad idea.</summary>
    private void DrawRivalMarks(Renderer renderer)
    {
        foreach (var target in _battle.RivalTargets)
        {
            var center = _camera.ToScreen(target);
            var pulse = 0.5f + 0.5f * MathF.Sin(_time * 10f);
            renderer.FillEllipse(center, 74f + pulse * 10f, 11f, MachineArt.EnemyBanner * 0.35f);
            renderer.FillEllipse(center, 44f, 7f, MachineArt.EnemyBanner * 0.6f);
            renderer.DrawText(renderer.UiFont, "!", center - new Vector2(0f, 176f), MachineArt.EnemyBanner * (0.5f + 0.5f * pulse), TextAlign.Center, 1.4f);
        }
    }

    /// <summary>
    /// The first part of the trajectory, found by running the real physics ahead of time. Before
    /// charging, only a short line shows the angle.
    /// </summary>
    private void DrawAimGuide(Renderer renderer)
    {
        var machine = _battle.Selected;
        if (!machine.IsAlive || machine.ShieldUp || machine.IsSabotaged || _battle.Phase != BattlePhase.Fighting)
        {
            return;
        }

        var position = machine.ReleasePoint(_battle.Terrain);
        var color = renderer.Theme.Accent;
        if (!machine.IsCharging)
        {
            var direction = Ballistics.Launch(1f, machine.Angle, machine.Direction);
            renderer.DrawLine(_camera.ToScreen(position), _camera.ToScreen(position + direction * 80f), color * 0.7f, 3f);
            return;
        }

        const float step = 0.07f;
        var velocity = Ballistics.Launch(Trebuchet.SpeedOf(machine.Charge), machine.Angle, machine.Direction);
        var wind = _battle.WindNow;
        for (var t = 0f; t < _battle.Rules.AimGuideSeconds; t += step)
        {
            Ballistics.Step(ref position, ref velocity, wind, step);
            var fade = 1f - t / _battle.Rules.AimGuideSeconds;
            renderer.FillCircle(_camera.ToScreen(position), 2f + 3f * fade, color * (0.25f + 0.75f * fade));
        }
    }

    /// <summary>A stone, or an arrow at the top of the screen when it flies above it.</summary>
    private void DrawStone(Renderer renderer, Stone stone)
    {
        var center = _camera.ToScreen(stone.Position);
        if (center.Y > 100f)
        {
            BattleArt.DrawStone(renderer, center, stone.FromPlayer);
            return;
        }

        var color = stone.FromPlayer ? renderer.Theme.Accent : MachineArt.EnemyBanner;
        for (var i = 0; i < 8; i++)
        {
            renderer.FillRect(center.X - i, 102f + i, i * 2f + 1f, 1.5f, color);
        }
    }

    /// <summary>The goal at the start, the news in the middle and the outcome at the end.</summary>
    private void DrawMessages(Renderer renderer)
    {
        var theme = renderer.Theme;
        if (_battle.Phase == BattlePhase.Ready)
        {
            ScreenDrawing.DrawShadowedText(renderer, renderer.TitleFont, BattleText.Name(Text, _setup.Battle), new Vector2(640f, 180f), theme.Text, 0.8f);
            ScreenDrawing.DrawShadowedText(renderer, renderer.UiFont, Text.Get("battle.goal"), new Vector2(640f, 250f), theme.Accent, 0.9f);
        }
        else if (_battle.Result is { } result)
        {
            ScreenDrawing.DrawShadowedText(renderer, renderer.TitleFont, Text.Get($"outcome.{result.Outcome}"), new Vector2(640f, 200f), result.IsVictory ? theme.Good : theme.Bad, 1f);
        }
        else if (_battle.Leader.IsAlive && _battle.Fortress.KeepHasFallen)
        {
            ScreenDrawing.DrawShadowedText(renderer, renderer.UiFont, Text.Get("battle.leaderLeft"), new Vector2(640f, 112f), theme.Accent, 0.8f);
        }
        else if (!_battle.Leader.IsAlive)
        {
            ScreenDrawing.DrawShadowedText(renderer, renderer.UiFont, Text.Get("battle.finishGarrison"), new Vector2(640f, 112f), theme.Accent, 0.8f);
        }

        if (_battle.Phase == BattlePhase.Fighting && _battle.Selected.IsCharging)
        {
            // Shown exactly when it is useful, right above the power bar.
            renderer.FillRect(280f, 626f, 720f, 24f, theme.Panel * 0.8f);
            DrawHelpLine(renderer, Text.Get(CancelHelpKey(Services.Settings.Control)), theme.Accent);
        }
        else if (_battle.Phase == BattlePhase.Fighting && _battle.Time < HelpSeconds)
        {
            renderer.FillRect(0f, 626f, renderer.Width, 24f, theme.Panel * 0.7f);
            DrawHelpLine(renderer, Text.Get(ControlHelpKey(Services.Settings.Control)), theme.Text);
        }

        if (GameInfo.IsDebugBuild)
        {
            renderer.DrawText(renderer.UiFont, Text.Get("debug.hint"), new Vector2(1270f, 700f), theme.Accent * 0.7f, TextAlign.Right, 0.45f);
        }
    }

    /// <summary>Translation key of the help for a control scheme.</summary>
    /// <param name="scheme">The device in use.</param>
    internal static string ControlHelpKey(ControlScheme scheme) => $"control.help.{scheme.ToString().ToLowerInvariant()}";

    /// <summary>Translation key that tells how to cancel a charge with a control scheme.</summary>
    /// <param name="scheme">The device in use.</param>
    internal static string CancelHelpKey(ControlScheme scheme) => $"control.cancel.{scheme.ToString().ToLowerInvariant()}";

    /// <summary>Leaves the pause menu.</summary>
    private void Resume() => _paused = false;
}
